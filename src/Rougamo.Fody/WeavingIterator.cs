using Fody;
using Fody.Simulations;
using Fody.Simulations.Operations;
using Fody.Simulations.PlainValues;
using Fody.Simulations.Types;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Rougamo.Context;
using Rougamo.Fody.Contexts;
using Rougamo.Fody.Simulations.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using static Mono.Cecil.Cil.Instruction;

namespace Rougamo.Fody
{
    partial class ModuleWeaver
    {
        private void WeavingIteratorMethod(RouMethod rouMethod)
        {
            var methodName = $"$Rougamo_{rouMethod.MethodDef.Name}";
            var typeName = $"<{methodName}>d__{rouMethod.MethodDef.DeclaringType.Methods.Count}";
            var stateMachineTypeDef = rouMethod.MethodDef.ResolveStateMachine(Constants.TYPE_IteratorStateMachineAttribute);
            var actualStateMachineTypeDef = StateMachineClone(stateMachineTypeDef, typeName);
            if (actualStateMachineTypeDef == null) return;

            IteratorRemoveFinallyMethods(stateMachineTypeDef);

            var actualMethodDef = StateMachineSetupMethodClone(rouMethod.MethodDef, stateMachineTypeDef, actualStateMachineTypeDef, methodName, Constants.TYPE_IteratorStateMachineAttribute);
            rouMethod.MethodDef.DeclaringType.Methods.Add(actualMethodDef);

            var actualMoveNextDef = actualStateMachineTypeDef.Methods.Single(m => m.Name == Constants.METHOD_MoveNext);
            actualMoveNextDef.DebugInformation.StateMachineKickOffMethod = actualMethodDef;

            var isEnumerator = actualMethodDef.ReturnType.Is(Constants.TYPE_IEnumerator) || actualMethodDef.ReturnType.IsGeneric(Constants.TYPE_IEnumerator_1, 1);
            var fields = IteratorResolveFields(rouMethod, stateMachineTypeDef, isEnumerator);
            IteratorSetAbsentFields(rouMethod, stateMachineTypeDef, fields, Constants.GenericPrefix(Constants.TYPE_IEnumerable), Constants.GenericSuffix(Constants.METHOD_GetEnumerator));
            StateMachineFieldCleanup(stateMachineTypeDef, fields);

            var tStateMachine = stateMachineTypeDef.MakeReference().Simulate<TsIteratorStateMachine>(this).SetFields(fields);
            var pooledItems = new List<IParameterSimulation> { tStateMachine.F_MethodContext };
            if (isEnumerator)
            {
                var mActualMethod = StateMachineResolveActualMethod<TsEnumerator>(tStateMachine, actualMethodDef);
                IteratorBuildMoveNext(rouMethod, tStateMachine, mActualMethod, pooledItems, stateMachineTypeDef);
            }
            else
            {
                var mActualMethod = StateMachineResolveActualMethod<TsEnumerable>(tStateMachine, actualMethodDef);
                IteratorBuildMoveNext(rouMethod, tStateMachine, mActualMethod, pooledItems, stateMachineTypeDef);
            }
            IteratorBuildDispose(rouMethod, tStateMachine, pooledItems);
        }

        private void IteratorBuildMoveNext<TIterator>(RouMethod rouMethod, TsIteratorStateMachine tStateMachine, MethodSimulation<TIterator> mActualMethod, List<IParameterSimulation> pooledItems, TypeDefinition stateMachineTypeDef) where TIterator : TypeSimulation
        {
            var mMoveNext = tStateMachine.M_MoveNext;
            mMoveNext.Def.Clear();

            IteratorBuildMoveNextInternal(rouMethod, tStateMachine, mActualMethod, pooledItems, stateMachineTypeDef);

            StackTraceHidden(mMoveNext.Def);
            DebuggerStepThrough(mMoveNext.Def);
            mMoveNext.Def.Body.InitLocals = true;
            mMoveNext.Def.Body.OptimizePlus();
        }

        private void IteratorBuildMoveNextInternal<TIterator>(RouMethod rouMethod, TsIteratorStateMachine tStateMachine, MethodSimulation<TIterator> mActualMethod, List<IParameterSimulation> pooledItems, TypeDefinition stateMachineTypeDef) where TIterator : TypeSimulation
        {
            var mMoveNext = tStateMachine.M_MoveNext;
            var instructions = mMoveNext.Def.Body.Instructions;

            var context = new IteratorContext();

            var vState = mMoveNext.CreateVariable(_tInt32Ref);
            var vHasNext = mMoveNext.CreateVariable(_tBooleanRef);
            var vException = rouMethod.Features.HasIntersection(Feature.OnException | Feature.OnExit) ? mMoveNext.CreateVariable(_tExceptionRef) : null;

            Instruction? tryStart = null, catchStart = null, catchEnd = Create(OpCodes.Nop);
            Instruction? faultTryStart = null, faultStart = null, faultEnd = Create(OpCodes.Nop);

            // .try
            {
                // .var state = _state;
                faultTryStart = instructions.AddGetFirst(vState.Assign(tStateMachine.F_State));
                // .if (state == 0)
                instructions.Add(vState.IsEqual(0).If(anchor => [
                    // ._items = new List<T>();
                    .. IteratorInitItems(rouMethod, tStateMachine),
                    // ._mo = new Mo1Attribute(..);
                    .. StateMachineInitMos(rouMethod, tStateMachine, pooledItems),
                    // ._context = new MethodContext(..);
                    .. StateMachineInitMethodContext(rouMethod, tStateMachine, stateMachineTypeDef),
                    // ._mo.OnEntry(_context);
                    .. StateMachineSyncMosNo(rouMethod, tStateMachine, Feature.OnEntry, mo => mo.M_OnEntry),
                    // .if (_context.RewriteArguments) { .. }
                    .. StateMachineIfRewriteArguments(rouMethod, tStateMachine),
                    // ._iterator = ActualMethod(x, y, z).GetEnumerator();
                    .. tStateMachine.F_Iterator.Assign(target => [
                        .. mActualMethod.Call(tStateMachine.M_MoveNext, tStateMachine.F_Parameters),
                        .. mActualMethod.Result is TsEnumerable result ? result.M_GetEnumerator.Call(tStateMachine.M_MoveNext) : []
                    ]),
                    Create(OpCodes.Br, context.AnchorState1)
                ]));
                // .else if (state != 1)
                instructions.Add(vState.IsEqual(1).IfNot(anchor => [
                    // return false;
                    .. vHasNext.Assign(0),
                    Create(OpCodes.Leave, faultEnd)
                ]));
                instructions.Add(context.AnchorState1);
                // ._state = -1;
                instructions.Add(tStateMachine.F_State.Assign(-1));
                // .try
                {
                    // .hasNext = _iterator.MoveNext();
                    tryStart = instructions.AddGetFirst(vHasNext.Assign(target => tStateMachine.F_Iterator.Value.M_MoveNext.Call(tStateMachine.M_MoveNext)));
                    if (vException != null) instructions.Add(Create(OpCodes.Leave, catchEnd));
                }
                // .catch (Exception ex)
                if (vException != null)
                {
                    catchStart = instructions.AddGetFirst(vException.Assign(target => []));
                    // ._context.Exception = ex;
                    instructions.Add(tStateMachine.F_MethodContext.Value.P_Exception.Assign(vException));
                    // ._state = -1;
                    instructions.Add(tStateMachine.F_State.Assign(-1));
                    // ._mo.OnException(_context);
                    instructions.Add(StateMachineSyncMosNo(rouMethod, tStateMachine, Feature.OnException, mo => mo.M_OnException));
                    // ._mo.OnExit(_context);
                    instructions.Add(StateMachineSyncMosNo(rouMethod, tStateMachine, Feature.OnExit, mo => mo.M_OnExit));
                    // throw;
                    instructions.Add(Create(OpCodes.Rethrow));

                    instructions.Add(catchEnd);
                }
                // .if (hasNext)
                instructions.Add(vHasNext.If(anchor => [
                    // ._current = _iterator.Current;
                    .. tStateMachine.F_Current.Assign(tStateMachine.F_Iterator.Value.P_Current),
                    // ._items.Add(_current);
                    .. IteratorSaveItem(rouMethod, tStateMachine),
                    // ._state = 1;
                    .. tStateMachine.F_State.Assign(1),
                    // .return true;
                    .. vHasNext.Assign(1),
                    Create(OpCodes.Leave, faultEnd)
                ]));
                // ._state = -1;
                instructions.Add(tStateMachine.F_State.Assign(-1));
                // ._context.ReturnValue = _items.ToArray();
                instructions.Add(IteratorSaveReturnValue(rouMethod, tStateMachine, mMoveNext));
                // ._mo.OnSuccess(_context);
                instructions.Add(StateMachineSyncMosNo(rouMethod, tStateMachine, Feature.OnSuccess, mo => mo.M_OnSuccess));
                // ._mo.OnExit(_context);
                instructions.Add(StateMachineSyncMosNo(rouMethod, tStateMachine, Feature.OnExit, mo => mo.M_OnExit));
                // .this.Dispose();
                instructions.Add(tStateMachine.M_Dispose.Call(mMoveNext));
                // .return false;
                instructions.Add(vHasNext.Assign(0));
                instructions.Add(Create(OpCodes.Leave, faultEnd));
            }
            // .fault
            {
                // .this.Dispose();
                faultStart = instructions.AddGetFirst(tStateMachine.M_Dispose.Call(mMoveNext));

                instructions.Add(Create(OpCodes.Endfinally));
            }
            instructions.Add(faultEnd);

            // .return hasNext;
            instructions.Add(vHasNext.Load());
            instructions.Add(Create(OpCodes.Ret));

            SetTryCatch(mMoveNext.Def, tryStart, catchStart, catchEnd);
            SetTryFault(mMoveNext.Def, faultTryStart, faultStart, faultEnd);
        }

        private void IteratorBuildDispose(RouMethod rouMethod, TsIteratorStateMachine tStateMachine, List<IParameterSimulation> pooledItems)
        {
            var mDispose = tStateMachine.M_Dispose;
            mDispose.Def.Clear();

            var instructions = mDispose.Def.Body.Instructions;

            var vState = mDispose.CreateVariable(_tInt32Ref);
            var vException = rouMethod.Features.HasIntersection(Feature.OnException | Feature.OnExit) ? mDispose.CreateVariable(_tExceptionRef) : null;

            var tDisposable = new TsDisposable(_tIDisposableRef, new EmptyHost(this), this);
            IList<Instruction> DisposeInnerIterator() => tStateMachine.F_Iterator.IsNull().IfNot(_ => [
                .. tStateMachine.F_Iterator.Load(),
                .. tStateMachine.F_Iterator.Cast(tDisposable),
                .. tDisposable.M_Dispose.Call(mDispose)
            ]);

            Instruction? tryStart = null, catchStart = null, catchEnd = Create(OpCodes.Nop);
            Instruction poolTryStart = Create(OpCodes.Nop), poolFinallyStart = Create(OpCodes.Nop), poolFinallyEnd = Create(OpCodes.Nop);

            // .var state = _state;
            instructions.Add(vState.Assign(tStateMachine.F_State));
            // .if (state == -3) return;
            instructions.Add(vState.IsEqual(-3).If(_ => [Create(OpCodes.Ret)]));
            // ._state = -3;
            instructions.Add(tStateMachine.F_State.Assign(-3));

            instructions.Add(poolTryStart);
            // .try
            {
                // .if (state == 1)
                instructions.Add(vState.IsEqual(1).If((a1, a2) =>
                {
                    var body = new List<Instruction>();

                    // .try
                    {
                        tryStart = Create(OpCodes.Nop);
                        body.Add(tryStart);
                        // .if (_iterator != null) ((IDisposable)_iterator).Dispose();
                        body.AddRange(DisposeInnerIterator());
                        if (vException != null) body.Add(Create(OpCodes.Leave, catchEnd));
                    }
                    // .catch (Exception ex)
                    if (vException != null)
                    {
                        var assignEx = vException.Assign(_ => []);
                        catchStart = assignEx.First();
                        body.AddRange(assignEx);
                        // ._context.Exception = ex;
                        body.AddRange(tStateMachine.F_MethodContext.Value.P_Exception.Assign(vException));
                        // ._mo.OnException(_context);
                        body.AddRange(SyncMosOn(rouMethod, mDispose, tStateMachine.F_MethodContext, tStateMachine.F_Mos.Select(x => x.Value).ToArray(), Feature.OnException, mo => mo.M_OnException));
                        // ._mo.OnExit(_context);
                        body.AddRange(SyncMosOn(rouMethod, mDispose, tStateMachine.F_MethodContext, tStateMachine.F_Mos.Select(x => x.Value).ToArray(), Feature.OnExit, mo => mo.M_OnExit));
                        // .throw;
                        body.Add(Create(OpCodes.Rethrow));

                        body.Add(catchEnd);
                    }

                    // ._context.ReturnValue = _items.ToArray();
                    body.AddRange(IteratorSaveReturnValue(rouMethod, tStateMachine, mDispose));
                    // ._mo.OnSuccess(_context);
                    body.AddRange(SyncMosOn(rouMethod, mDispose, tStateMachine.F_MethodContext, tStateMachine.F_Mos.Select(x => x.Value).ToArray(), Feature.OnSuccess, mo => mo.M_OnSuccess));
                    // ._mo.OnExit(_context);
                    body.AddRange(SyncMosOn(rouMethod, mDispose, tStateMachine.F_MethodContext, tStateMachine.F_Mos.Select(x => x.Value).ToArray(), Feature.OnExit, mo => mo.M_OnExit));

                    return body;
                }, (a1, a2) => DisposeInnerIterator()));

                instructions.Add(Create(OpCodes.Leave, poolFinallyEnd));
            }
            // .finally
            {
                instructions.Add(poolFinallyStart);

                foreach (var pooledItem in pooledItems)
                {
                    // .if (pooledItem != null)
                    instructions.Add(pooledItem.IsNull().IfNot(_ => [
                        // .RougamoPool<..>.Return(..);
                        .. ReturnToPool(pooledItem, mDispose),
                        // .pooledItem = null;
                        .. ((FieldSimulation)pooledItem).AssignDefault()
                    ]));
                }

                if (tStateMachine.F_Items != null)
                {
                    // ._items = null;
                    instructions.Add(tStateMachine.F_Items.AssignDefault());
                }
                // ._iterator = null;
                instructions.Add(tStateMachine.F_Iterator.AssignDefault());

                instructions.Add(Create(OpCodes.Endfinally));
                instructions.Add(poolFinallyEnd);
            }

            // .return
            instructions.Add(Create(OpCodes.Ret));

            SetTryCatch(mDispose.Def, tryStart, catchStart, catchEnd);
            SetTryFinally(mDispose.Def, poolTryStart, poolFinallyStart, poolFinallyEnd);

            StackTraceHidden(mDispose.Def);
            DebuggerStepThrough(mDispose.Def);
            mDispose.Def.Body.InitLocals = true;
            mDispose.Def.Body.OptimizePlus();
        }

        private IList<Instruction> IteratorInitItems(RouMethod rouMethod, IIteratorStateMachine tStateMachine)
        {
            if (tStateMachine.F_Items == null) return [];

            // ._items = new List<T>();
            return tStateMachine.F_Items.AssignNew(tStateMachine.M_MoveNext);
        }

        private IList<Instruction> IteratorSaveItem(RouMethod rouMethod, IIteratorStateMachine tStateMachine)
        {
            if (tStateMachine.F_Items == null) return [];

            // ._items.Add(_current);
            return tStateMachine.F_Items.Value.M_Add.Call(tStateMachine.M_MoveNext, tStateMachine.F_Current);
        }

        private IList<Instruction> IteratorSaveReturnValue(RouMethod rouMethod, IIteratorStateMachine tStateMachine, MethodSimulation? executingMethod = null)
        {
            if (tStateMachine.F_Items == null) return [];

            // ._context.ReturnValue = _items.ToArray();
            return tStateMachine.F_MethodContext.Value.P_ReturnValue.Assign(target => tStateMachine.F_Items.Value.M_ToArray.Call(executingMethod ?? tStateMachine.M_MoveNext));
        }

        private FieldDefinition ResolveIteratorCurrentField(TypeDefinition stateMachineTypeDef)
        {
            var exact = stateMachineTypeDef.Fields.SingleOrDefault(f => f.Name == "<>2__current" || f.Name == "$current");
            if (exact != null) return exact;

            var candidates = stateMachineTypeDef.Fields
                .Where(f => !f.Name.StartsWith("<>3__") && (f.Name.EndsWith("__current") || f.Name.EndsWith("$current")))
                .ToArray();
            if (candidates.Length == 1) return candidates[0];

            throw new FodyWeavingException($"Cannot uniquely resolve iterator current field from {stateMachineTypeDef}.");
        }

        private IteratorFields IteratorResolveFields(RouMethod rouMethod, TypeDefinition stateMachineTypeDef, bool isEnumerator)
        {
            // 当原方法返回值为 IEnumerator/IEnumerator<T> 时，状态机类型不会生成 GetEnumerator 方法
            var getEnumeratorMethodDef = isEnumerator ? null : stateMachineTypeDef.Methods.Single(x => x.Name.StartsWith(Constants.GenericPrefix(Constants.TYPE_IEnumerable)) && x.Name.EndsWith(Constants.GenericSuffix(Constants.METHOD_GetEnumerator)));

            var mos = new FieldDefinition[rouMethod.Mos.Length];
            for (int i = 0; i < rouMethod.Mos.Length; i++)
            {
                mos[i] = new FieldDefinition(Constants.FIELD_RougamoMo_Prefix + i, FieldAttributes.Public, this.Import(rouMethod.Mos[i].MoTypeRef));
                stateMachineTypeDef.AddUniqueField(mos[i]);
            }
            var methodContext = new FieldDefinition(Constants.FIELD_RougamoContext, FieldAttributes.Public, _tMethodContextRef);
            var state = stateMachineTypeDef.Fields.Single(x => x.Name == Constants.FIELD_State);
            var current = ResolveIteratorCurrentField(stateMachineTypeDef);
            var initialThreadId = stateMachineTypeDef.Fields.SingleOrDefault(x => x.Name == Constants.FIELD_InitialThreadId);
            FieldDefinition? recordedReturn = null;
            var transitParameters = StateMachineParameterFields(rouMethod);
            var parameters = isEnumerator ? transitParameters : IteratorGetPrivateParameterFields(getEnumeratorMethodDef!, transitParameters);
            var declaringThis = ResolveDeclaringThisField(rouMethod, stateMachineTypeDef, transitParameters, parameters);
            var transitDeclaringThis = stateMachineTypeDef.Fields.SingleOrDefault(x => x.Name == $"<>3__{Constants.FIELD_This}");
            if (Configuration.RecordingIteratorReturns && rouMethod.Features.HasIntersection(Feature.OnSuccess | Feature.OnExit) && !rouMethod.MethodContextOmits.Contains(Omit.ReturnValue))
            {
                var listReturnsRef = new GenericInstanceType(_tListRef);
                listReturnsRef.GenericArguments.Add(current.FieldType);
                recordedReturn = new FieldDefinition(Constants.FIELD_IteratorReturnList, FieldAttributes.Public, listReturnsRef);
                stateMachineTypeDef.AddUniqueField(recordedReturn);
            }

            TypeReference enumeratorTypeRef;

            if (isEnumerator)
            {
                enumeratorTypeRef = rouMethod.MethodDef.ReturnType;
                enumeratorTypeRef = stateMachineTypeDef.Import(enumeratorTypeRef);
            }
            else
            {
                var enumerableTypeRef = rouMethod.MethodDef.ReturnType;
                enumeratorTypeRef = enumerableTypeRef.GetMethod(Constants.METHOD_GetEnumerator, false).ReturnType;
                enumeratorTypeRef = stateMachineTypeDef.Import(enumerableTypeRef, enumeratorTypeRef);
            }
            var iterator = new FieldDefinition(Constants.FIELD_Iterator, FieldAttributes.Private, this.Import(enumeratorTypeRef));

            stateMachineTypeDef.AddUniqueField(methodContext);
            stateMachineTypeDef.AddUniqueField(iterator);

            return new(mos, methodContext, state, current, initialThreadId, recordedReturn, declaringThis, transitDeclaringThis, iterator, transitParameters, parameters);
        }

        private FieldDefinition?[] IteratorGetPrivateParameterFields(MethodDefinition getEnumeratorMethodDef, FieldDefinition?[] transitParameterFieldDefs)
        {
            if (transitParameterFieldDefs.Length == 0) return [];

            var parameters = new FieldDefinition?[transitParameterFieldDefs.Length];
            var map = new Dictionary<FieldDefinition, int>();
            for (var i = 0; i < transitParameterFieldDefs.Length; i++)
            {
                var parameterFieldDef = transitParameterFieldDefs[i];
                if (parameterFieldDef == null) continue;

                map.Add(parameterFieldDef, i);
            }

            foreach (var instruction in getEnumeratorMethodDef.Body.Instructions)
            {
                if (instruction.OpCode.Code == Code.Ldfld && map.TryGetValue(((FieldReference)instruction.Operand).Resolve(), out var index))
                {
                    parameters[index] = ((FieldReference)instruction.Next.Operand).Resolve();
                }
            }

            return parameters;
        }

        private void IteratorSetAbsentFields(RouMethod rouMethod, TypeDefinition stateMachineTypeDef, IIteratorFields fields, string mGetEnumeratorPrefix, string mGetEnumeratorSuffix)
        {
            var instructions = rouMethod.MethodDef.Body.Instructions;
            var vStateMachine = rouMethod.MethodDef.Body.Variables.SingleOrDefault(x => x.VariableType.Resolve() == stateMachineTypeDef);
            var loadStateMachine = vStateMachine == null ? Create(OpCodes.Dup) : vStateMachine.LdlocAny();
            var stateMachineTypeRef = vStateMachine == null ? IteratorResolveStateMachineType(stateMachineTypeDef, rouMethod.MethodDef) : vStateMachine.VariableType;
            var ret = instructions.Last();
            var genericMap = stateMachineTypeDef.GenericParameters.ToDictionary(x => x.Name, x => (TypeReference)x);

            var getEnumeratorMethodDef = stateMachineTypeDef.Methods.SingleOrDefault(x => x.Name.StartsWith(mGetEnumeratorPrefix) && x.Name.EndsWith(mGetEnumeratorSuffix));

            stateMachineTypeDef.AddFields(StateMachineSetAbsentFieldThis(rouMethod, fields, stateMachineTypeRef, loadStateMachine, ret, genericMap));

            stateMachineTypeDef.AddFields(StateMachineSetAbsentFieldParameters(rouMethod, fields, stateMachineTypeRef, loadStateMachine, ret, genericMap));

            if (getEnumeratorMethodDef != null)
            {
                IteratorSetAbsentFieldThis(stateMachineTypeDef, getEnumeratorMethodDef, fields);

                stateMachineTypeDef.AddFields(IteratorSetAbsentFieldParameters(getEnumeratorMethodDef, fields));
            }
        }

        private TypeReference IteratorResolveStateMachineType(TypeDefinition stateMachineTypeDef, MethodDefinition methodDef)
        {
            foreach (var instruction in methodDef.Body.Instructions)
            {
                if (instruction.OpCode.Code == Code.Newobj)
                {
                    if (instruction.Operand is MethodReference mr && mr.Resolve().IsConstructor && mr.DeclaringType.Resolve() == stateMachineTypeDef) return mr.DeclaringType;
                }
                else if (instruction.OpCode.Code == Code.Initobj)
                {
                    if (instruction.Operand is TypeReference tr && tr.Resolve() == stateMachineTypeDef) return tr;
                }
            }

            throw new FodyWeavingException($"Cannot find {stateMachineTypeDef} init instruction from {methodDef}");
        }

        private void IteratorSetAbsentFieldThis(TypeDefinition stateMachineTypeDef, MethodDefinition getEnumeratorMethodDef, IIteratorFields fields)
        {
            if (fields.DeclaringThis == null) return;

            var instructions = getEnumeratorMethodDef.Body.Instructions;

            Instruction? stloc = null;
            foreach (var instruction in instructions)
            {
                if (instruction.OpCode.Code == Code.Newobj && instruction.Operand is MethodReference mr && mr.Resolve().IsConstructor && mr.DeclaringType.Resolve() == stateMachineTypeDef)
                {
                    stloc = instruction.Next;
                }
                else if (instruction.OpCode.Code == Code.Ldfld && instruction.Operand is FieldReference fr && fr.Resolve() == fields.DeclaringThis.Resolve())
                {
                    return;
                }
            }

            if (stloc == null) throw new FodyWeavingException($"Cannot find new operation of {stateMachineTypeDef} in method {getEnumeratorMethodDef}");

            if (!stloc.TryResolveVariable(getEnumeratorMethodDef, out var vStateMachine)) throw new FodyWeavingException($"Unable resolve the StateMachine variable");

            var thisFieldRef = new FieldReference(fields.DeclaringThis.Name, fields.DeclaringThis.FieldType, vStateMachine!.VariableType);
            instructions.InsertAfter(stloc, [
                Create(OpCodes.Ldloc, vStateMachine),
                Create(OpCodes.Ldarg_0),
                Create(OpCodes.Ldfld, thisFieldRef),
                Create(OpCodes.Stfld, thisFieldRef)
            ]);
        }

        private IEnumerable<FieldDefinition> IteratorSetAbsentFieldParameters(MethodDefinition getEnumeratorMethodDef, IIteratorFields fields)
        {
            if (fields.TransitParameters.All(x => x != null)) yield break;

            var instructions = getEnumeratorMethodDef.Body.Instructions;

            var ldloc = instructions.Last().Previous;

            if (!ldloc.TryResolveVariable(getEnumeratorMethodDef, out var vStateMachine)) throw new FodyWeavingException($"Unable resolve the StateMachine variable");

            for (var i = fields.TransitParameters.Length - 1; i >= 0; i--)
            {
                if (fields.TransitParameters[i] != null) continue;

                fields.TransitParameters[i] = fields.Parameters[i];

                var transitParameterFieldDef = fields.TransitParameters[i]!;
                var transitParameterFieldRef = new FieldReference(transitParameterFieldDef.Name, transitParameterFieldDef.FieldType, vStateMachine!.VariableType);
                var parameterFieldDef = new FieldDefinition($">_<{transitParameterFieldDef.Name}", FieldAttributes.Private, transitParameterFieldDef.FieldType);
                var parameterFieldRef = new FieldReference(parameterFieldDef.Name, parameterFieldDef.FieldType, vStateMachine!.VariableType);

                fields.SetParameter(i, parameterFieldDef);

                instructions.InsertAfter(ldloc, [
                    Create(OpCodes.Ldarg_0),
                    Create(OpCodes.Ldfld, transitParameterFieldRef),
                    Create(OpCodes.Stfld, parameterFieldRef),
                    Create(OpCodes.Ldloc, vStateMachine)
                ]);

                yield return parameterFieldDef;
            }
        }

        private void IteratorRemoveFinallyMethods(TypeDefinition stateMachineTypeDef)
        {
            var mdFinallys = stateMachineTypeDef.Methods.Where(x => x.Name.Contains("Finally")).ToArray();
            foreach (var mdFinally in mdFinallys)
            {
                stateMachineTypeDef.Methods.Remove(mdFinally);
            }
        }
    }
}
