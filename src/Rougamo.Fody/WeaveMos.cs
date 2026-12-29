using Fody;
using Fody.Simulations;
using Fody.Simulations.PlainValues;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using Rougamo.Context;
using Rougamo.Fody.Models;
using Rougamo.Fody.Simulations.Types;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Rougamo.Fody
{
    partial class ModuleWeaver
    {
        private void WeaveMos()
        {
            CheckRefStruct();

            foreach (var rouType in _rouTypes)
            {
                foreach (var rouMethod in rouType.Methods)
                {
                    try
                    {
                        if (rouMethod.IsIterator)
                        {
                            WeavingIteratorMethod(rouMethod);
                        }
                        else if (rouMethod.IsAsyncIterator)
                        {
                            WeavingAsyncIteratorMethod(rouMethod);
                        }
                        else if (rouMethod.IsAsyncTaskOrValueTask)
                        {
                            if (rouMethod.IsRuntimeAsync && rouMethod.IsStandardAsyncTaskOrValueTask || CanUpgradeToRuntimeAsync(rouMethod))
                            {
                                WeavingRuntimeAsyncMethod(rouMethod);
                            }
                            else if (HasGetAwaiter(rouMethod.MethodDef.ReturnType))
                            {
                                WeavingAsyncTaskMethod(rouMethod);
                            }
                            else
                            {
                                WeavingSyncMethod(rouMethod);
                            }
                        }
                        else if (!rouMethod.MethodDef.IsConstructor)
                        {
                            WeavingSyncMethod(rouMethod);
                        }
                        else
                        {
                            WeavingConstructor(rouMethod);
                        }
                    }
                    catch (FodyWeavingException ex)
                    {
                        ex.MethodDef ??= rouMethod.MethodDef;
                        throw;
                    }
                    catch (Exception ex)
                    {
                        throw new FodyWeavingException(ex.ToString(), rouMethod.MethodDef);
                    }
                }
            }
        }


        private static bool HasGenericContext(MethodDefinition methodDef) =>
            methodDef.HasGenericParameters || methodDef.DeclaringType.HasGenericParameters;

        private IList<Instruction> LoadClosedMethodBase(MethodDefinition methodDef, TypeDefinition? stateMachineTypeDef)
        {
            var declaringTypeDef = methodDef.DeclaringType;
            TypeReference declaringTypeRef;

            if (declaringTypeDef.HasGenericParameters)
            {
                var git = new GenericInstanceType(declaringTypeDef);
                if (stateMachineTypeDef != null)
                {
                    if (stateMachineTypeDef.GenericParameters.Count < declaringTypeDef.GenericParameters.Count)
                    {
                        throw new FodyWeavingException(
                            $"Cannot construct closed declaring type token for {methodDef} in state machine {stateMachineTypeDef}: " +
                            $"the state machine type does not have enough generic parameters.", methodDef);
                    }
                    for (var i = 0; i < declaringTypeDef.GenericParameters.Count; i++)
                    {
                        git.GenericArguments.Add(stateMachineTypeDef.GenericParameters[i]);
                    }
                }
                else
                {
                    foreach (var gp in declaringTypeDef.GenericParameters)
                    {
                        git.GenericArguments.Add(gp);
                    }
                }
                declaringTypeRef = git;
            }
            else
            {
                declaringTypeRef = declaringTypeDef;
            }

            MethodReference methodRef = declaringTypeDef.HasGenericParameters
                ? methodDef.WithGenericDeclaringType(declaringTypeRef)
                : methodDef;

            if (methodDef.HasGenericParameters)
            {
                var gim = new GenericInstanceMethod(methodRef);
                if (stateMachineTypeDef != null)
                {
                    var declaringCount = declaringTypeDef.GenericParameters.Count;
                    if (stateMachineTypeDef.GenericParameters.Count < declaringCount + methodDef.GenericParameters.Count)
                    {
                        throw new FodyWeavingException(
                            $"Cannot construct closed method token for {methodDef} in state machine {stateMachineTypeDef}: " +
                            $"the state machine type does not have enough generic parameters.", methodDef);
                    }
                    var methodScopeGenerics = stateMachineTypeDef.GenericParameters.Skip(declaringCount).ToArray();
                    foreach (var methodGp in methodDef.GenericParameters)
                    {
                        var matched = methodScopeGenerics.SingleOrDefault(x => x.Name == methodGp.Name)
                            ?? methodScopeGenerics[methodGp.Position];
                        gim.GenericArguments.Add(matched);
                    }
                }
                else
                {
                    foreach (var gp in methodDef.GenericParameters)
                    {
                        gim.GenericArguments.Add(gp);
                    }
                }
                methodRef = gim;
            }

            return [
                Instruction.Create(OpCodes.Ldtoken, methodRef),
                Instruction.Create(OpCodes.Ldtoken, declaringTypeRef),
                Instruction.Create(OpCodes.Call, _mGetMethodFromHandleRef)
            ];
        }

        private bool CanUpgradeToRuntimeAsync(RouMethod rouMethod)
        {
            if (!HasRuntimeAsyncSupport || !rouMethod.IsStandardAsyncTaskOrValueTask) return false;

            var methodDef = rouMethod.MethodDef;
            if (!methodDef.HasBody) return false;
            if ((methodDef.ImplAttributes & MethodImplAttributes.CodeTypeMask) != MethodImplAttributes.IL) return false;
            if (methodDef.IsInternalCall || methodDef.IsForwardRef || methodDef.IsSynchronized) return false;
            if (methodDef.CallingConvention == MethodCallingConvention.VarArg) return false;
            if (methodDef.CustomAttributes.Any(x => x.Is(Constants.TYPE_AsyncStateMachineAttribute))) return false;
            if (methodDef.CustomAttributes.Any(x => x.Is(Constants.TYPE_AsyncMethodBuilderAttribute))) return false;
            if (methodDef.DeclaringType.IsByRefLike()) return false;
            if (methodDef.Parameters.Any(p => p.ParameterType.IsByReference || p.ParameterType.IsByRefLike())) return false;

            return true;
        }

        private bool HasGetAwaiter(TypeReference returnType)
        {
            try
            {
                return TryResolveParameterlessPublicInstanceMethod(returnType, Constants.METHOD_GetAwaiter, out _);
            }
            catch (Exception ex)
            {
                WriteWarning($"Unable to resolve {returnType} when checking GetAwaiter, treat as not having GetAwaiter: {ex.Message}");
                return false;
            }
        }

        private static bool IsParameterlessPublicInstanceMethod(MethodDefinition methodDef, string methodName)
        {
            return methodDef.Name == methodName &&
                   methodDef.IsPublic &&
                   !methodDef.IsStatic &&
                   !methodDef.HasGenericParameters &&
                   methodDef.Parameters.Count == 0;
        }

        private static bool TryResolveParameterlessPublicInstanceMethod(TypeReference typeRef, string methodName, out MethodDefinition? methodDef)
        {
            methodDef = null;
            var typeDef = typeRef.Resolve();
            if (typeDef == null) return false;

            if (typeDef.IsInterface)
            {
                var visited = new HashSet<TypeDefinition>();
                var queue = new Queue<TypeDefinition>();
                queue.Enqueue(typeDef);
                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    if (!visited.Add(current)) continue;

                    var found = current.Methods.FirstOrDefault(m => IsParameterlessPublicInstanceMethod(m, methodName));
                    if (found != null)
                    {
                        methodDef = found;
                        return true;
                    }

                    foreach (var itf in current.Interfaces)
                    {
                        var itfDef = itf.InterfaceType.Resolve();
                        if (itfDef != null) queue.Enqueue(itfDef);
                    }
                }
                return false;
            }

            while (typeDef != null && typeDef.FullName != typeof(object).FullName)
            {
                var found = typeDef.Methods.FirstOrDefault(m => IsParameterlessPublicInstanceMethod(m, methodName));
                if (found != null)
                {
                    methodDef = found;
                    return true;
                }
                typeDef = typeDef.BaseType?.Resolve();
            }

            return false;
        }

        private static bool TryResolvePublicInstanceProperty(TypeReference typeRef, string propertyName, out PropertyDefinition? propertyDef)
        {
            propertyDef = null;
            var typeDef = typeRef.Resolve();
            while (typeDef != null && typeDef.FullName != typeof(object).FullName)
            {
                var found = typeDef.Properties.FirstOrDefault(p => p.Name == propertyName && p.GetMethod != null && p.GetMethod.IsPublic && !p.GetMethod.IsStatic);
                if (found != null)
                {
                    propertyDef = found;
                    return true;
                }
                typeDef = typeDef.BaseType?.Resolve();
            }
            return false;
        }

        private FieldDefinition? ResolveDeclaringThisField(RouMethod rouMethod, TypeDefinition stateMachineTypeDef, params IEnumerable<FieldDefinition?>[] parameterFieldGroups)
        {
            if (rouMethod.MethodDef.IsStatic) return null;

            var parameterFieldSet = new HashSet<FieldDefinition>(parameterFieldGroups.SelectMany(g => g).Where(x => x != null)!);

            // Unity 的 IL 编译器会为状态机生成多个类型与外部类相同的字段（例如一个 this 字段和一个名为 xxxwrap 的包装字段），
            // 同时方法本身也可能包含与宿主类同类型的参数或局部变量字段。
            // 这里排除参数字段与 wrap 字段，优先精确匹配标准编译器生成的 this 字段，再回退到含 __this / $this 的编译器字段。
            var candidates = stateMachineTypeDef.Fields
                .Where(fieldDef =>
                {
                    if (parameterFieldSet.Contains(fieldDef)) return false;
                    if (fieldDef.Name.StartsWith("<>3__")) return false;

                    try
                    {
                        var matched = fieldDef.FieldType.Resolve() == stateMachineTypeDef.DeclaringType;
                        if (!matched) return false;

                        return fieldDef.Name.IndexOf("wrap", StringComparison.OrdinalIgnoreCase) < 0;
                    }
                    catch (Exception ex)
                    {
                        WriteWarning($"Unable to resolve field {fieldDef} when resolving declaring this: {ex.Message}");
                        return false;
                    }
                })
                .ToArray();

            var exact = candidates.FirstOrDefault(c => c.Name == Constants.FIELD_This || c.Name == "$this");
            if (exact != null) return exact;

            var compilerGenerated = candidates
                .Where(c => c.Name.Contains("__this") || c.Name.StartsWith("$this"))
                .ToArray();

            if (compilerGenerated.Length > 1)
            {
                WriteWarning($"State machine {stateMachineTypeDef} has multiple declaring-this candidates: {string.Join(", ", compilerGenerated.Select(c => c.Name))}, use the first one.");
            }

            return compilerGenerated.FirstOrDefault();
        }

        private IList<Instruction> NewMo(RouMethod rouMethod, Mo mo, TsMo tMo, MethodSimulation executingMethod, List<IParameterSimulation> pooledItems)
        {
            switch (mo.Lifetime)
            {
                case Lifetime.Transient:
                    return [
                        .. tMo.New(executingMethod, mo),
                        .. SetMoProperties(mo, tMo, executingMethod)
                    ];
                case Lifetime.Singleton:
                    if (mo.HasProperties) throw new FodyWeavingException($"{mo.MoTypeDef} is applied to {rouMethod.MethodDef} with properties, but {mo.MoTypeDef} has a singleton lifetime that cannot has any property and constructor argument.");

                    return tMo.M_Singleton.Call(executingMethod);
                case Lifetime.Pooled:
                    pooledItems.Add(tMo.Host);
                    var tPool = _tPoolRef.MakeGenericInstanceType(tMo.Type).Simulate(this);
                    var mGet = _mPoolGetRef.Simulate(tPool);
                    return [
                        .. mGet.Call(executingMethod),
                        .. SetMoProperties(mo, tMo, executingMethod)
                    ];
                default:
                    throw new FodyWeavingException($"Unknow lifetime {mo.Lifetime} of {mo.MoTypeDef}");
            }
        }

        private IList<Instruction> SetMoProperties(Mo mo, TsMo tMo, MethodSimulation executingMethod)
        {
            if (mo is not CustomAttributeMo caMo || !caMo.HasProperties) return [];

            var instructions = new List<Instruction>();

            foreach (var property in caMo.Attribute.Properties)
            {
                var propSimulation = tMo.OptionalPropertySimulate(property.Name, true);
                if (propSimulation?.Setter != null)
                {
                    var propValue = new ObjectValue(property.Argument.Value, property.Argument.Type, tMo.ModuleWeaver);
                    instructions.Add(propSimulation.Setter.DupCall(executingMethod, propValue));
                }
            }

            return instructions;
        }

        private IList<Instruction> AssignByPool(VariableSimulation variable)
        {
            return AssignByPool(variable, variable.DeclaringMethod);
        }

        private IList<Instruction> AssignByPool(IAssignable assignable, MethodSimulation executingMethod)
        {
            return assignable.Assign(target => GetFromPool(assignable, executingMethod));
        }

        private IList<Instruction> GetFromPool(IAnalysable analysable, MethodSimulation executingMethod)
        {
            var tPool = _tPoolRef.MakeGenericInstanceType(analysable.Type).Simulate(this);
            var mGet = _mPoolGetRef.Simulate(tPool);
            return mGet.Call(executingMethod);
        }

        private IList<Instruction> ReturnToPool(IParameterSimulation poolItem, MethodSimulation executingMethod)
        {
            var tPool = _tPoolRef.MakeGenericInstanceType(poolItem.Type).Simulate(this);
            var mReturn = _mPoolReturnRef.Simulate(tPool);
            return mReturn.Call(executingMethod, poolItem);
        }

        private void SetTryCatch(MethodDefinition methodDef, Instruction? tryStart, Instruction? catchStart, Instruction? catchEnd, TypeReference? catchType = null)
        {
            if (tryStart == null || catchStart == null || catchEnd == null) return;

            catchType ??= _tExceptionRef;

            methodDef.Body.ExceptionHandlers.Add(new(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart,
                TryEnd = catchStart,
                HandlerStart = catchStart,
                HandlerEnd = catchEnd,
                CatchType = catchType
            });
        }

        private void SetTryFinally(MethodDefinition methodDef, Instruction? tryStart, Instruction? finallyStart, Instruction? finallyEnd)
        {
            if (tryStart == null || finallyStart == null || finallyEnd == null) return;

            methodDef.Body.ExceptionHandlers.Add(new(ExceptionHandlerType.Finally)
            {
                TryStart = tryStart,
                TryEnd = finallyStart,
                HandlerStart = finallyStart,
                HandlerEnd = finallyEnd
            });
        }

        private void SetTryFault(MethodDefinition methodDef, Instruction? tryStart, Instruction? faultStart, Instruction? faultEnd)
        {
            if (tryStart == null || faultStart == null || faultEnd == null) return;

            methodDef.Body.ExceptionHandlers.Add(new(ExceptionHandlerType.Fault)
            {
                TryStart = tryStart,
                TryEnd = faultStart,
                HandlerStart = faultStart,
                HandlerEnd = faultEnd
            });
        }

        private void CheckRefStruct()
        {
            var exceptions = new List<FodyWeavingException>();
            foreach (var rouType in _rouTypes)
            {
                foreach (var rouMethod in rouType.Methods)
                {
                    CheckRefStruct(rouMethod, exceptions);
                }
            }

            if (exceptions.Count == 0) return;
            if (exceptions.Count == 1) throw exceptions[0];
            throw new FodyAggregateWeavingException(exceptions);
        }

        private void CheckRefStruct(RouMethod rouMethod, List<FodyWeavingException> exceptions)
        {
            TypeDefinition typeDef;
            if (!rouMethod.SkipRefStruct && !rouMethod.MethodContextOmits.Contains(Omit.ReturnValue) && (typeDef = rouMethod.MethodDef.ReturnType.Resolve()) != null && typeDef.CustomAttributes.Any(x => x.Is(Constants.TYPE_IsByRefLikeAttribute)))
            {
                var builder = new StringBuilder("Cannot save a ref struct value as an object. Change the return value type or apply SkipRefStructAttribute to the method/class/assembly : [");
                foreach (var mo in rouMethod.Mos)
                {
                    if ((rouMethod.MethodContextOmits & Omit.ReturnValue) == 0)
                    {
                        builder.Append(mo.MoTypeDef.FullName);
                        builder.Append(", ");
                    }
                }
                builder.Length -= 2;
                builder.Append("]. For more information: https://github.com/inversionhourglass/Rougamo/issues/61 , https://github.com/inversionhourglass/Rougamo/releases/tag/v5.0.0#SkipRefStructAttribute");

                exceptions.Add(new FodyWeavingException(builder.ToString(), rouMethod.MethodDef));
            }

            if (!rouMethod.SkipRefStruct && !rouMethod.MethodContextOmits.Contains(Omit.Arguments) && rouMethod.MethodDef.Parameters.Any(x => (typeDef = x.ParameterType.Resolve()) != null && typeDef.CustomAttributes.Any(y => y.Is(Constants.TYPE_IsByRefLikeAttribute))))
            {
                var builder = new StringBuilder("Cannot save a ref struct value as an object. Change the parameter type or set the apply SkipRefStructAttribute to the method/class/assembly: [");
                foreach (var mo in rouMethod.Mos)
                {
                    if ((rouMethod.MethodContextOmits & Omit.Arguments) == 0)
                    {
                        builder.Append(mo.MoTypeDef.FullName);
                        builder.Append(", ");
                    }
                }
                builder.Length -= 2;
                builder.Append("]. For more information: https://github.com/inversionhourglass/Rougamo/issues/61 , https://github.com/inversionhourglass/Rougamo/releases/tag/v5.0.0#SkipRefStructAttribute");

                exceptions.Add(new FodyWeavingException(builder.ToString(), rouMethod.MethodDef));
            }
        }

        private void DebuggerStepThrough(MethodDefinition methodDef)
        {
            if (methodDef.CustomAttributes.Any(x => x.Is(typeof(DebuggerStepThroughAttribute).FullName))) return;

            methodDef.CustomAttributes.Add(new CustomAttribute(_ctorDebuggerStepThroughRef));
        }

    }
}
