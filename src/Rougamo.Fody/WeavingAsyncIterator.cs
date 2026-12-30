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
        private void WeavingAsyncIteratorMethod(RouMethod rouMethod)
        {
            var methodName = $"$Rougamo_{rouMethod.MethodDef.Name}";
            var typeName = $"<{methodName}>d__{rouMethod.MethodDef.DeclaringType.Methods.Count}";
            var stateMachineTypeDef = rouMethod.MethodDef.ResolveStateMachine(Constants.TYPE_AsyncIteratorStateMachineAttribute);
            var actualStateMachineTypeDef = StateMachineClone(stateMachineTypeDef, typeName);
            if (actualStateMachineTypeDef == null) return;

            var actualMethodDef = StateMachineSetupMethodClone(rouMethod.MethodDef, stateMachineTypeDef, actualStateMachineTypeDef, methodName, Constants.TYPE_AsyncIteratorStateMachineAttribute);
            rouMethod.MethodDef.DeclaringType.Methods.Add(actualMethodDef);

            var actualMoveNextDef = actualStateMachineTypeDef.Methods.Single(m => m.Name == Constants.METHOD_MoveNext);
            actualMoveNextDef.DebugInformation.StateMachineKickOffMethod = actualMethodDef;

            var isEnumerator = actualMethodDef.ReturnType.Is(Constants.TYPE_IAsyncEnumerator) || actualMethodDef.ReturnType.IsGeneric(Constants.TYPE_IAsyncEnumerator, 1);
            var fields = AiteratorResolveFields(rouMethod, stateMachineTypeDef, isEnumerator);
            IteratorSetAbsentFields(rouMethod, stateMachineTypeDef, fields, Constants.GenericPrefix(Constants.TYPE_IAsyncEnumerable), Constants.GenericSuffix(Constants.METHOD_GetAsyncEnumerator));
            StateMachineFieldCleanup(stateMachineTypeDef, fields);

            var tStateMachine = stateMachineTypeDef.MakeReference().Simulate<TsAsyncIteratorStateMachine>(this).SetFields(fields);
            if (isEnumerator)
            {
                var mActualMethod = StateMachineResolveActualMethod<TsAsyncEnumerator>(tStateMachine, actualMethodDef);
                AiteratorBuildMoveNext(rouMethod, tStateMachine, mActualMethod, stateMachineTypeDef);
            }
            else
            {
                var mActualMethod = StateMachineResolveActualMethod<TsAsyncEnumerable>(tStateMachine, actualMethodDef);
                AiteratorBuildMoveNext(rouMethod, tStateMachine, mActualMethod, stateMachineTypeDef);
            }
        }

        private void AiteratorBuildMoveNext<TAiterator>(RouMethod rouMethod, TsAsyncIteratorStateMachine tStateMachine, MethodSimulation<TAiterator> mActualMethod, TypeDefinition stateMachineTypeDef) where TAiterator : TypeSimulation
        {
            var mMoveNext = tStateMachine.M_MoveNext;
            mMoveNext.Def.Clear();

            AiteratorBuildMosMoveNext(rouMethod, tStateMachine, mActualMethod, stateMachineTypeDef);
            StackTraceHidden(mMoveNext.Def);
            DebuggerStepThrough(mMoveNext.Def);
            mMoveNext.Def.Body.InitLocals = true;
            mMoveNext.Def.Body.OptimizePlus();
        }

        private void AiteratorBuildMosMoveNext<TAiterator>(RouMethod rouMethod, TsAsyncIteratorStateMachine tStateMachine, MethodSimulation<TAiterator> mActualMethod, TypeDefinition stateMachineTypeDef) where TAiterator : TypeSimulation
        {
            var mMoveNext = tStateMachine.M_MoveNext;
            var instructions = mMoveNext.Def.Body.Instructions;

            var context = new AiteratorContext(rouMethod);

            var vState = mMoveNext.CreateVariable(_tInt32Ref);
            var vHasNext = mMoveNext.CreateVariable(_tBooleanRef);
            var vToken = mMoveNext.CreateVariable(_tCancellationTokenRef);
            var vMoValueTask = mMoveNext.CreateVariable<TsAwaitable>(_tValueTaskRef);
            var vAwaiter = mMoveNext.CreateVariable<TsAwaiter>(tStateMachine.F_Awaiter.Value);
            var vMoAwaiter = tStateMachine.F_MoAwaiter == tStateMachine.F_Awaiter ? vAwaiter : mMoveNext.CreateVariable<TsAwaiter>(tStateMachine.F_MoAwaiter.Value);
            var vException = mMoveNext.CreateVariable(_tExceptionRef);
            var vInnerException = rouMethod.Features.HasIntersection(Feature.OnException | Feature.OnExit) ? mMoveNext.CreateVariable(_tExceptionRef) : null;
            var fInnerException = tStateMachine.F_InnerException;

            Instruction? outerTryStart = null, outerCatchStart = null, outerCatchEnd = null, innerTryStart = null, innerCatchStart = null, innerCatchEnd = Create(OpCodes.Nop);
            Instruction? earlyDisposeTryStart = null, earlyDisposeCatchStart = null, earlyDisposeCatchEnd = Create(OpCodes.Nop);
            Instruction? poolTryStart = null, poolFinallyStart = Create(OpCodes.Nop), poolFinallyEnd = Create(OpCodes.Nop), poolingEnd = Create(OpCodes.Nop);
            var anchorDisposeEarly = Create(OpCodes.Nop);
            var anchorDisposeEarlyTryEntry = Create(OpCodes.Nop);
            var switches = Create(OpCodes.Switch, []);

            var pooledItems = new List<IParameterSimulation> { tStateMachine.F_MethodContext };

            // .var state = _state;
            instructions.Add(vState.Assign(tStateMachine.F_State));
            // .try
            {
                // .try
                {
                    // .if (state < 0 && _disposed) goto DISPOSE_EARLY;
                    outerTryStart = instructions.AddGetFirst(vState.Lt(0).If(_ => tStateMachine.F_Disposed.If(_ => [Create(OpCodes.Br, anchorDisposeEarly)])));
                    poolTryStart = outerTryStart;
                    // .switch (state + 4)
                    instructions.Add(vState.Load());
                    instructions.Add(Create(OpCodes.Ldc_I4_4));
                    instructions.Add(Create(OpCodes.Add));
                    instructions.Add(switches);
                    {
                        /*
                        // goto case default;
                        instructions.Add(Create(OpCodes.Br, context.AnchorSwitchDefault));
                        // .case 0: (state == -4)
                        {
                            // .goto case MOVE_NEXT;
                            instructions.Add(context.AnchorSwitches.AddGet(context.AnchorSwitchM4.Set(OpCodes.Br, context.AnchorSwitchMoveNext)));
                        }
                        */
                        // *if (state == -4) goto case MOVE_NEXT;
                        context.AnchorSwitches.Add(context.AnchorSwitchMoveNext);
                        // *if (state in [-3, -2, -1]) goto case default;
                        context.AnchorSwitches.Add([context.AnchorSwitchDefault, context.AnchorSwitchDefault, context.AnchorSwitchDefault]);
                        // .default:
                        {
                            instructions.Add(context.AnchorSwitchDefault);
                            if (fInnerException != null)
                            {
                                // ._innerException = null;
                                instructions.Add(fInnerException.AssignDefault());
                            }
                            // ._state = -1;
                            // ._items = new List<T>();
                            instructions.Add(IteratorInitItems(rouMethod, tStateMachine));
                            // ._mo = new Mo1Attribute(..);
                            instructions.Add(StateMachineInitMos(rouMethod, tStateMachine, pooledItems));
                            // ._context = new MethodContext(..);
                            instructions.Add(StateMachineInitMethodContext(rouMethod, tStateMachine, stateMachineTypeDef));
                            // ._mo.OnEntryAsync(context).GetAwaiater(); ...
                            instructions.Add(AsyncMosOn(rouMethod, tStateMachine, vMoValueTask, vMoAwaiter, vState, context, Feature.OnEntry, ForceSync.OnEntry, fMo => fMo.Value.M_OnEntry, fMo => fMo.Value.M_OnEntryAsync));
                            // .if (_context.RewriteArguments) { ... }
                            instructions.Add(StateMachineIfRewriteArguments(rouMethod, tStateMachine));
                            // .token = new CancellationToken();
                            instructions.Add(vToken.AssignDefault());
                            // ._iterator = ActualMethod(..).GetAsyncEnumerator();
                            instructions.Add(tStateMachine.F_Iterator.Assign(target => [
                                .. mActualMethod.Call(tStateMachine.M_MoveNext, tStateMachine.F_Parameters),
                                .. mActualMethod.Result is TsAsyncEnumerable result ? result.M_GetAsyncEnumerator.Call(tStateMachine.M_MoveNext, vToken) : []
                            ]));
                        }
                        // .case MOVE_NEXT:
                        instructions.Add(context.AnchorSwitches.AddGet(context.AnchorSwitchMoveNext));
                        {
                            // .try
                            {
                                // .if (state == MOVE_NEXT)
                                innerTryStart = instructions.AddGetFirst(vState.IsEqual(context.State).If((a1, a2) =>
                                {
                                    return [
                                        // .awaiter = _awaiter;
                                        .. vAwaiter.Assign(tStateMachine.F_Awaiter),
                                        // .state = -1;
                                        .. vState.Assign(-1)
                                    ];
                                }, (a1, a2) =>
                                {
                                    var vHasNextTask = tStateMachine.M_MoveNext.CreateVariable<TsAwaitable>(tStateMachine.F_Iterator.Value.M_MoveNextAsync.Result);
                                    return [
                                        // .awaiter = _iterator.MoveNextAsync().GetAwaiter();
                                        .. vHasNextTask.Assign(target => tStateMachine.F_Iterator.Value.M_MoveNextAsync.Call(tStateMachine.M_MoveNext)),
                                        .. vAwaiter.Assign(target => vHasNextTask.Value.M_GetAwaiter.Call(tStateMachine.M_MoveNext)),
                                        // .if (!awaiter.IsCompleted) { ... }
                                        .. AsyncIsAwaiterCompleted(tStateMachine, tStateMachine.F_Awaiter, vAwaiter, vState, context)
                                    ];
                                }));
                                // ._hasNext = awaiter.GetResult();
                                instructions.Add(vHasNext.Assign(target => vAwaiter.Value.M_GetResult.Call(tStateMachine.M_MoveNext)));
                                if (vInnerException != null)
                                {
                                    instructions.Add(Create(OpCodes.Leave, innerCatchEnd));
                                }
                            }
                            // .catch (Exception innerException)
                            if (vInnerException != null)
                            {
                                innerCatchStart = instructions.AddGetFirst(vInnerException.Assign(target => []));
                                if (fInnerException != null)
                                {
                                    // ._innerException = innerException;
                                    instructions.Add(fInnerException.Assign(vInnerException));
                                    instructions.Add(Create(OpCodes.Leave, innerCatchEnd));
                                }

                                instructions.Add(innerCatchEnd);
                            }

                            // ._iterator.DisposeAsync();...
                            instructions.Add(AiteratorDisposeAsync(rouMethod, tStateMachine, vHasNext, fInnerException, vMoAwaiter, vState, context));

                            if (fInnerException != null)
                            {
                                // .if (_innerException != null)
                                instructions.Add(fInnerException.IsNull().IfNot(anchor =>
                                {
                                    return [
                                        // ._context.Exception = _innerException;
                                        .. tStateMachine.F_MethodContext.Value.P_Exception.Assign(fInnerException),
                                        // .goto ON_EXCEPTION;
                                        Create(OpCodes.Br, context.AnchorOnExceptionAsync)
                                    ];
                                }));
                            }
                            // .if (hasNext)
                            instructions.Add(vHasNext.If(anchor => [
                                // ._current = _iterator.Current;
                                .. tStateMachine.F_Current.Assign(tStateMachine.F_Iterator.Value.P_Current),
                                // ._items.Add(_current);
                                .. IteratorSaveItem(rouMethod, tStateMachine),
                                // .state = -4;
                                .. vState.Assign(-4),
                                // ._state = -4;
                                .. tStateMachine.F_State.Assign(-4),
                                // goto YIELD;
                                Create(OpCodes.Leave, context.AnchorYield)
                            ]));
                            // .ON_SUCCESS
                            instructions.Add(context.AnchorOnSuccessAsync);
                            // ._context.ReturnValue = _items.ToArray();
                            instructions.Add(IteratorSaveReturnValue(rouMethod, tStateMachine));
                            // ._mo.OnSuccessAsync(_context).GetAwaiter(); ...
                            instructions.Add(AsyncMosOn(rouMethod, tStateMachine, vMoValueTask, vMoAwaiter, vState, context, Feature.OnSuccess, ForceSync.OnSuccess, fMo => fMo.Value.M_OnSuccess, fMo => fMo.Value.M_OnSuccessAsync));
                            // .ON_EXIT
                            instructions.Add(context.AnchorOnExitAsync);
                            // ._mo.OnExitAsync(_context).GetAwaiter(); ...
                            instructions.Add(AsyncMosOn(rouMethod, tStateMachine, vMoValueTask, vMoAwaiter, vState, context, Feature.OnExit, ForceSync.OnExit, fMo => fMo.Value.M_OnExit, fMo => fMo.Value.M_OnExitAsync));

                            if (fInnerException != null)
                            {
                                // .if (_innerException != null) ExceptionDispatchInfo.Capture(_innerException).Throw();
                                instructions.Add(AiteratorThrowPersistentException(fInnerException));
                            }
                            // goto END;
                            instructions.Add(Create(OpCodes.Leave, context.AnchorEnd));

                            if (fInnerException != null)
                            {
                                // .ON_EXCEPTION
                                instructions.Add(context.AnchorOnExceptionAsync);
                                // ._mo.OnExceptionAsync(_context).GetAwaiter(); ...
                                instructions.Add(AsyncMosOn(rouMethod, tStateMachine, vMoValueTask, vMoAwaiter, vState, context, Feature.OnException, ForceSync.OnException, fMo => fMo.Value.M_OnException, fMo => fMo.Value.M_OnExceptionAsync));
                                // .goto ON_EXIT;
                                instructions.Add(Create(OpCodes.Br, context.AnchorOnExitAsync));
                            }
                        }
                        // .DISPOSE_EARLY:
                        instructions.Add(anchorDisposeEarly);
                        // .if (_iterator == null) goto END;
                        instructions.Add(tStateMachine.F_Iterator.IsNull().If(_ => [Create(OpCodes.Leave, context.AnchorEnd)]));
                        // .state = -1;
                        instructions.Add(vState.Assign(-1));
                        // .case EARLY_DISPOSE:
                        instructions.Add(context.AnchorSwitches.AddGet(anchorDisposeEarlyTryEntry));
                        {
                            var vDisposeTask = tStateMachine.M_MoveNext.CreateVariable<TsAwaitable>(tStateMachine.F_Iterator.Value.M_DisposeAsync.Result);
                            // .try
                            {
                                // .if (state == EARLY_DISPOSE)
                                earlyDisposeTryStart = instructions.AddGetFirst(vState.IsEqual(context.State).If((a1, a2) =>
                                [
                                    // .moAwaiter = _moAwaiter;
                                    .. vMoAwaiter.Assign(tStateMachine.F_MoAwaiter),
                                    // .state = -1;
                                    .. vState.Assign(-1)
                                ], (a1, a2) =>
                                [
                                    // .moAwaiter = _iterator.DisposeAsync().GetAwaiter();
                                    .. vDisposeTask.Assign(_ => tStateMachine.F_Iterator.Value.M_DisposeAsync.Call(tStateMachine.M_MoveNext)),
                                    .. vMoAwaiter.Assign(_ => vDisposeTask.Value.M_GetAwaiter.Call(tStateMachine.M_MoveNext)),
                                    // .if (!moAwaiter.IsCompleted) { ... }
                                    .. AsyncIsAwaiterCompleted(tStateMachine, tStateMachine.F_MoAwaiter, vMoAwaiter, vState, context)
                                ]));
                                // .moAwaiter.GetResult();
                                instructions.Add(vMoAwaiter.Value.M_GetResult.Call(tStateMachine.M_MoveNext));
                                if (vInnerException != null)
                                {
                                    instructions.Add(Create(OpCodes.Leave, earlyDisposeCatchEnd));
                                }
                            }
                            // .catch (Exception innerException)
                            if (vInnerException != null)
                            {
                                earlyDisposeCatchStart = instructions.AddGetFirst(vInnerException.Assign(_ => []));
                                if (fInnerException != null)
                                {
                                    // ._innerException = innerException;
                                    instructions.Add(fInnerException.Assign(vInnerException));
                                    instructions.Add(Create(OpCodes.Leave, earlyDisposeCatchEnd));
                                }

                                instructions.Add(earlyDisposeCatchEnd);
                            }

                            if (fInnerException != null)
                            {
                                // .if (_innerException != null)
                                instructions.Add(fInnerException.IsNull().IfNot(_ => [
                                    // ._context.Exception = _innerException;
                                    .. tStateMachine.F_MethodContext.Value.P_Exception.Assign(fInnerException),
                                    // .goto ON_EXCEPTION;
                                    Create(OpCodes.Br, context.AnchorOnExceptionAsync)
                                ]));
                            }
                            // .goto ON_SUCCESS;
                            instructions.Add(Create(OpCodes.Br, context.AnchorOnSuccessAsync));
                        }
                    }
                }
                // .finally
                {
                    instructions.Add(poolFinallyStart);

                    // .if (state >= 0) goto POOLING_END;
                    instructions.Add(vState.Lt(0).IfNot(_ => [Create(OpCodes.Br, poolingEnd)]));
                    // .if (state == -4)
                    instructions.Add(vState.IsEqual(-4).If(_ =>
                    {
                        // .if (hasNext) goto POOLING_END;
                        return vHasNext.If(_ => [Create(OpCodes.Br, poolingEnd)]);
                    }));

                    foreach (var pooledItem in pooledItems)
                    {
                        // .if (pooledItem != null)
                        instructions.Add(pooledItem.IsNull().IfNot(_ => [
                            // .RougamoPool<..>.Return(..);
                            .. ReturnToPool(pooledItem, mMoveNext),
                            // .pooledItem = null;
                            .. ((FieldSimulation)pooledItem).AssignDefault()
                        ]));
                    }

                    if (fInnerException != null)
                    {
                        // ._innerException = null;
                        instructions.Add(fInnerException.AssignDefault());
                    }
                    if (tStateMachine.F_Items != null)
                    {
                        // ._items = null;
                        instructions.Add(tStateMachine.F_Items.AssignDefault());
                    }
                    // ._iterator = null;
                    instructions.Add(tStateMachine.F_Iterator.AssignDefault());

                    instructions.Add(poolingEnd);
                    instructions.Add(Create(OpCodes.Endfinally));
                    instructions.Add(poolFinallyEnd);
                }
                instructions.Add(Create(OpCodes.Leave, context.AnchorEnd));
            }
            // .catch (Exception e)
            {
                outerCatchStart = instructions.AddGetFirst(vException.Assign(target => []));
                // ._state = -2;
                instructions.Add(tStateMachine.F_State.Assign(-2));
                // ._builder.Complete();
                instructions.Add(tStateMachine.F_Builder.Value.M_Complete.Call(tStateMachine.M_MoveNext));
                // ._promise.SetException(e);
                instructions.Add(tStateMachine.F_Promise.Value.M_SetException.Call(tStateMachine.M_MoveNext, vException));
                // .return;
                instructions.Add(Create(OpCodes.Leave, context.Ret));
            }
            // .END:
            instructions.Add(context.AnchorEnd);
            outerCatchEnd = context.AnchorEnd;
            // ._state = -2;
            instructions.Add(tStateMachine.F_State.Assign(-2));
            // ._builder.Complete();
            instructions.Add(tStateMachine.F_Builder.Value.M_Complete.Call(tStateMachine.M_MoveNext));
            // ._promise.SetResult(false);
            instructions.Add(tStateMachine.F_Promise.Value.M_SetResult.Call(tStateMachine.M_MoveNext, new Bool(false, this)));
            instructions.Add(Create(OpCodes.Ret));
            // .YIELD:
            instructions.Add(context.AnchorYield);
            // ._promise.SetResult(true);
            instructions.Add(tStateMachine.F_Promise.Value.M_SetResult.Call(tStateMachine.M_MoveNext, new Bool(true, this)));
            instructions.Add(context.Ret);

            switches.Operand = context.AnchorSwitches.ToArray();

            SetTryCatch(mMoveNext.Def, innerTryStart, innerCatchStart, innerCatchEnd);
            SetTryCatch(mMoveNext.Def, earlyDisposeTryStart, earlyDisposeCatchStart, earlyDisposeCatchEnd);
            SetTryFinally(mMoveNext.Def, poolTryStart, poolFinallyStart, poolFinallyEnd);
            SetTryCatch(mMoveNext.Def, outerTryStart, outerCatchStart, outerCatchEnd);
        }

        private IList<Instruction> AiteratorThrowPersistentException(FieldSimulation fInnerException)
        {
            // .if (_innerException != null)
            return fInnerException.IsNull().IfNot(anchor => [
                // .ExceptionDispatchInfo.Capture(_innerException).Throw();
                .. fInnerException.Load(),
                Create(OpCodes.Call, _mExceptionDispatchInfoCaptureRef),
                Create(OpCodes.Callvirt, _mExceptionDispatchInfoThrowRef)
            ]);
        }

        private IList<Instruction> AiteratorDisposeAsync(RouMethod rouMethod, TsAsyncIteratorStateMachine tStateMachine, VariableSimulation vHasNext, FieldSimulation? fException, VariableSimulation<TsAwaiter> vMoAwaiter, VariableSimulation vState, IAsyncContext context)
        {
            var vDisposeTask = tStateMachine.M_MoveNext.CreateVariable<TsAwaitable>(tStateMachine.F_Iterator.Value.M_DisposeAsync.Result);
            context.AwaitFirst = true;

            Instruction[] body = [
                // .var awaiter = _iterator.DisposeAsync().GetAwaiter();
                .. vDisposeTask.Assign(_ => tStateMachine.F_Iterator.Value.M_DisposeAsync.Call(tStateMachine.M_MoveNext)),
                .. vMoAwaiter.Assign(_ => vDisposeTask.Value.M_GetAwaiter.Call(tStateMachine.M_MoveNext)),
                // .if (!awaiter.IsCompleted) { ... }
                .. AsyncIsAwaiterCompleted(tStateMachine, tStateMachine.F_MoAwaiter, vMoAwaiter, vState, context),
                Create(OpCodes.Br, context.GetNextStateReadyAnchor()),
                .. AsyncAwaitMoAwaiterIfNeed(rouMethod, tStateMachine, vMoAwaiter, vState, context)
            ];
            if (fException != null)
            {
                var anchor = Create(OpCodes.Nop);
                // .if (_innerException != null || !hasNext)
                return fException.IsNull().If(anchor, null, (a1, a2) => vHasNext.IfNot(_ => [Create(OpCodes.Br, anchor)]), (a1, a2) => body);
            }
            return vHasNext.IfNot(_ => body);
        }

        private AiteratorFields AiteratorResolveFields(RouMethod rouMethod, TypeDefinition stateMachineTypeDef, bool isEnumerator)
        {
            // 当原方法返回值为 IAsyncEnumerator<T> 时，状态机类型不会生成 GetEnumerator 方法
            var getEnumeratorMethodDef = isEnumerator ? null : stateMachineTypeDef.Methods.Single(x => x.Name.StartsWith(Constants.GenericPrefix(Constants.TYPE_IAsyncEnumerable)) && x.Name.EndsWith(Constants.GenericSuffix(Constants.METHOD_GetAsyncEnumerator)));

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
            var disposed = stateMachineTypeDef.Fields.Single(x => x.Name == Constants.FIELD_Disposed);
            var builder = stateMachineTypeDef.Fields.Single(x => x.Name == Constants.FIELD_Builder);
            var promise = stateMachineTypeDef.Fields.Single(x => x.Name == Constants.FIELD_Promise);
            FieldDefinition? recordedReturn = null;
            var transitParameters = StateMachineParameterFields(rouMethod);
            var parameters = isEnumerator ? transitParameters : IteratorGetPrivateParameterFields(getEnumeratorMethodDef!, transitParameters);
            var declaringThis = ResolveDeclaringThisField(rouMethod, stateMachineTypeDef, transitParameters, parameters);
            var transitDeclaringThis = stateMachineTypeDef.Fields.SingleOrDefault(x => x.Name == $"<>3__{Constants.FIELD_This}");
            if (Configuration.RecordingIteratorReturns && rouMethod.Features.HasIntersection(Feature.OnSuccess | Feature.OnExit) && (rouMethod.MethodContextOmits & Omit.ReturnValue) == 0)
            {
                var listReturnsRef = new GenericInstanceType(_tListRef);
                listReturnsRef.GenericArguments.Add(current.FieldType);
                recordedReturn = new FieldDefinition(Constants.FIELD_IteratorReturnList, FieldAttributes.Public, listReturnsRef);
                stateMachineTypeDef.AddUniqueField(recordedReturn);
            }

            TypeReference enumeratorTypeRef;
            TypeReference inferenceTypeRef;

            if (isEnumerator)
            {
                enumeratorTypeRef = rouMethod.MethodDef.ReturnType;
                enumeratorTypeRef = stateMachineTypeDef.Import(enumeratorTypeRef);
                inferenceTypeRef = enumeratorTypeRef;
            }
            else
            {
                var enumerableTypeRef = rouMethod.MethodDef.ReturnType;
                enumeratorTypeRef = enumerableTypeRef.GetMethod(Constants.METHOD_GetAsyncEnumerator, false).ReturnType;
                enumeratorTypeRef = stateMachineTypeDef.Import(enumerableTypeRef, enumeratorTypeRef);
                inferenceTypeRef = enumerableTypeRef;
            }
            var taskTypeRef = enumeratorTypeRef.GetMethod(Constants.METHOD_MoveNextAsync, false).ReturnType;
            var awaiterTypeRef = taskTypeRef.GetMethod(Constants.METHOD_GetAwaiter, false).ReturnType;
            awaiterTypeRef = inferenceTypeRef.Import(taskTypeRef, awaiterTypeRef);
            var iterator = new FieldDefinition(Constants.FIELD_Iterator, FieldAttributes.Private, this.Import(enumeratorTypeRef));
            var awaiter = new FieldDefinition(Constants.FIELD_Awaiter, FieldAttributes.Private, this.Import(awaiterTypeRef));
            var moAwaiter = new FieldDefinition(Constants.FIELD_MoAwaiter, FieldAttributes.Private, _tValueTaskAwaiterRef);
            var innerException = rouMethod.Features.HasIntersection(Feature.OnException | Feature.OnExit)
                ? new FieldDefinition(Constants.FIELD_RougamoException, FieldAttributes.Private, _tExceptionRef)
                : null;

            stateMachineTypeDef
                .AddUniqueField(methodContext)
                .AddUniqueField(iterator)
                .AddUniqueField(awaiter)
                .AddUniqueField(moAwaiter)
                .AddUniqueField(innerException);

            return new(mos, methodContext, state, current, initialThreadId, disposed, builder, promise, recordedReturn, declaringThis, transitDeclaringThis, iterator, awaiter, moAwaiter, innerException, transitParameters, parameters);
        }
    }
}
