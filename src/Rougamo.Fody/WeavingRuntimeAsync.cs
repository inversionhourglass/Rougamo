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
        private void WeavingRuntimeAsyncMethod(RouMethod rouMethod)
        {
            if (!HasRuntimeAsyncSupport)
            {
                throw new FodyWeavingException($"Method {rouMethod.MethodDef} is marked with MethodImplAttributes.Async, but {Constants.TYPE_AsyncHelpers}.{Constants.METHOD_Await} overloads could not be found in the referenced core library.", rouMethod.MethodDef);
            }

            var proxyMethodDef = rouMethod.MethodDef;
            var actualMethodDef = proxyMethodDef.Clone($"$Rougamo_{proxyMethodDef.Name}");
            proxyMethodDef.DeclaringType.Methods.Add(actualMethodDef);
            actualMethodDef.CustomAttributes.Clear();

            // 确保代理方法带 MethodImplAttributes.Async (0x2000)。
            // 原方法本来就是 runtime-async 时 Clone 已将 0x2000 复制到 actualMethodDef；
            // 若原方法是非 async 包装方法升级而来，actualMethodDef 保持不带 0x2000。
            proxyMethodDef.ImplAttributes |= Constants.MethodImplAttributes_Async;

            RuntimeAsyncBuildProxyMethod(rouMethod, actualMethodDef, proxyMethodDef);
        }

        private void RuntimeAsyncBuildProxyMethod(RouMethod rouMethod, MethodDefinition actualMethodDef, MethodDefinition proxyMethodDef)
        {
            StackTraceHidden(proxyMethodDef);

            proxyMethodDef.Clear();
            DebuggerStepThrough(proxyMethodDef);

            RuntimeAsyncBuildProxyMethodInternal(rouMethod, actualMethodDef, proxyMethodDef);

            proxyMethodDef.Body.InitLocals = true;
            proxyMethodDef.Body.OptimizePlus();
        }

        private void RuntimeAsyncBuildProxyMethodInternal(RouMethod rouMethod, MethodDefinition actualMethodDef, MethodDefinition proxyMethodDef)
        {
            var instructions = proxyMethodDef.Body.Instructions;
            var context = new RuntimeAsyncContext(rouMethod);

            var mProxy = proxyMethodDef.Simulate(proxyMethodDef.DeclaringType.Simulate(this));
            VariableSimulation? vThis = null;
            TsWeavingTarget tWeavingTarget;

            // ECMA-335 runtime-async 规范禁止 byref 跨越挂起点（struct 实例方法的 ldarg.0 是 byref 指针），
            // 因此必须在方法入口处将 *this 拷入局部副本，后续 context.Target 与 $Rougamo_ 调用均使用 vThis。
            if (!proxyMethodDef.IsStatic && proxyMethodDef.DeclaringType.IsValueType)
            {
                var declaringTypeRef = this.Import(proxyMethodDef.DeclaringType.MakeReference());
                var vThisDef = proxyMethodDef.Body.CreateVariable(declaringTypeRef);
                vThis = vThisDef.Simulate(mProxy);
                tWeavingTarget = new TsWeavingTarget(declaringTypeRef, vThis, this).SetMethods(actualMethodDef, proxyMethodDef);
                instructions.Add([
                    Create(OpCodes.Ldarg_0),
                    Create(OpCodes.Ldobj, declaringTypeRef),
                    vThisDef.Stloc()
                ]);
            }
            else
            {
                tWeavingTarget = proxyMethodDef.DeclaringType.Simulate<TsWeavingTarget>(this).SetMethods(actualMethodDef, proxyMethodDef);
            }

            var args = proxyMethodDef.Parameters.Select(x => x.Simulate(this)).ToArray();
            var vException = rouMethod.Features.HasIntersection(Feature.OnException | Feature.OnExit) ? mProxy.CreateVariable(_tExceptionRef) : null;
            var vPersistentException = vException == null || (context.OnExceptionAllInSync && context.OnExitAllInSync) ? null : mProxy.CreateVariable(_tExceptionRef);
            var vResult = RuntimeAsyncCreateResultVariable(mProxy);
            var vContext = mProxy.CreateVariable<TsMethodContext>(_tMethodContextRef);
            var vMos = rouMethod.Mos.Select(x => mProxy.CreateVariable<TsMo>(x.MoTypeRef)).ToArray();
            VariableSimulation? vExceptionHandled = null;

            Instruction poolTryStart = Create(OpCodes.Nop), poolFinallyStart = Create(OpCodes.Nop), poolFinallyEnd = Create(OpCodes.Nop);
            Instruction? tryStart = null, catchStart = null, innerCatchEnd = Create(OpCodes.Nop);

            var pooledItems = new List<IParameterSimulation> { vContext };

            // .var mo = new MoAttribute(...);
            instructions.Add(SyncInitMos(rouMethod, tWeavingTarget, vMos, pooledItems));
            // .var context = RougamoPool<MethodContext>.Get(); ...
            instructions.Add(RuntimeAsyncInitMethodContext(rouMethod, tWeavingTarget, vThis, args, vContext, vMos));

            instructions.Add(poolTryStart);
            // .try (外层仅做同步池回收，finally 内禁止任何挂起点)
            {
                // .mo.OnEntry / Await(mo.OnEntryAsync)
                instructions.Add(RuntimeAsyncMosOn(rouMethod, tWeavingTarget, vContext, vMos, Feature.OnEntry, ForceSync.OnEntry, mo => mo.M_OnEntry, mo => mo.M_OnEntryAsync));
                // .if (context.ReturnValueReplaced) { result = context.ReturnValue; goto ON_EXIT; }
                instructions.Add(RuntimeAsyncIfOnEntryReplacedReturn(rouMethod, vContext, vResult, context));
                // .if (context.RewriteArguments) { ... }
                instructions.Add(SyncIfRewriteArguments(rouMethod, tWeavingTarget, args, vContext));

                // .RETRY:
                instructions.Add(context.AnchorRetry);
                if (vPersistentException != null)
                {
                    instructions.Add(vPersistentException.AssignDefault());
                }

                // .try
                {
                    // .[result =] AsyncHelpers.Await($Rougamo_Method(args));
                    tryStart = instructions.AddGetFirst(RuntimeAsyncProxyCall(tWeavingTarget, args, vResult));
                    if (vException != null)
                    {
                        instructions.Add(Create(OpCodes.Leave, innerCatchEnd));
                    }
                }
                // .catch (Exception ex)
                if (vException != null)
                {
                    catchStart = instructions.AddGetFirst(vException.Assign(_ => []));
                    if (vPersistentException != null)
                    {
                        // 含异步钩子时 catch 内禁止挂起，仅保存异常并离开 handler
                        instructions.Add(vPersistentException.Assign(vException));
                        instructions.Add(Create(OpCodes.Leave, innerCatchEnd));
                    }
                    else
                    {
                        // 全同步快路径：直接同步执行 OnException / OnExit 并 rethrow
                        instructions.Add(vContext.Value.P_Exception.Assign(vException));
                        instructions.Add(SyncMosOn(rouMethod, tWeavingTarget, vContext, vMos, Feature.OnException, mo => mo.M_OnException));
                        instructions.Add(RuntimeAsyncCheckRetry(rouMethod, mProxy, vContext, context, Feature.OnException, true));
                        instructions.Add(RuntimeAsyncSaveResultIfExceptionHandled(rouMethod, mProxy, vContext, vResult, ref vExceptionHandled));
                        instructions.Add(SyncMosOn(rouMethod, tWeavingTarget, vContext, vMos, Feature.OnExit, mo => mo.M_OnExit));
                        instructions.Add(RuntimeAsyncReturnIfExceptionHandled(vExceptionHandled, context));
                        instructions.Add(Create(OpCodes.Rethrow));
                    }

                    instructions.Add(innerCatchEnd);
                }

                if (vPersistentException != null)
                {
                    // .if (persistentException != null) { context.Exception = persistentException; goto ON_EXCEPTION; }
                    instructions.Add(vPersistentException.IsNull().IfNot(_ => [
                        .. vContext.Value.P_Exception.Assign(vPersistentException),
                        Create(OpCodes.Br, context.AnchorOnException)
                    ]));
                }

                // .context.ReturnValue = result;
                instructions.Add(SyncSaveResult(rouMethod, vContext, vResult));
                // .mo.OnSuccess / Await(mo.OnSuccessAsync)
                instructions.Add(RuntimeAsyncMosOn(rouMethod, tWeavingTarget, vContext, vMos, Feature.OnSuccess, ForceSync.OnSuccess, mo => mo.M_OnSuccess, mo => mo.M_OnSuccessAsync));
                // .if (context.RetryCount > 0) goto RETRY;
                instructions.Add(RuntimeAsyncCheckRetry(rouMethod, mProxy, vContext, context, Feature.OnSuccess, false));
                // .if (context.ReturnValueReplaced) result = context.ReturnValue;
                instructions.Add(SyncSaveResultIfReturnValueReplaced(rouMethod, tWeavingTarget, vContext, vResult));

                // .ON_EXIT:
                instructions.Add(context.AnchorOnExit);
                // .mo.OnExit / Await(mo.OnExitAsync)
                instructions.Add(RuntimeAsyncMosOn(rouMethod, tWeavingTarget, vContext, vMos, Feature.OnExit, ForceSync.OnExit, mo => mo.M_OnExit, mo => mo.M_OnExitAsync));
                if (vPersistentException != null)
                {
                    instructions.Add(RuntimeAsyncThrowIfExceptionNotHandled(rouMethod, vContext, vPersistentException));
                }

                // .goto poolFinallyEnd;
                instructions.Add(context.AnchorReturnResult.Set(OpCodes.Leave, poolFinallyEnd));

                if (vPersistentException != null)
                {
                    // .ON_EXCEPTION:
                    instructions.Add(context.AnchorOnException);
                    // .mo.OnException / Await(mo.OnExceptionAsync)
                    instructions.Add(RuntimeAsyncMosOn(rouMethod, tWeavingTarget, vContext, vMos, Feature.OnException, ForceSync.OnException, mo => mo.M_OnException, mo => mo.M_OnExceptionAsync));
                    // .if (context.RetryCount > 0) goto RETRY;
                    instructions.Add(RuntimeAsyncCheckRetry(rouMethod, mProxy, vContext, context, Feature.OnException, false));
                    // .if (context.ExceptionHandled) result = context.ReturnValue;
                    instructions.Add(RuntimeAsyncSaveResultIfExceptionHandled(rouMethod, vContext, vResult));
                    // .goto ON_EXIT;
                    instructions.Add(Create(OpCodes.Br, context.AnchorOnExit));
                }
            }
            // .finally (纯同步回收)
            {
                instructions.Add(poolFinallyStart);
                foreach (var pooledItem in pooledItems)
                {
                    instructions.Add(ReturnToPool(pooledItem, mProxy));
                }
                instructions.Add(Create(OpCodes.Endfinally));
                instructions.Add(poolFinallyEnd);
            }

            if (vResult != null) instructions.Add(vResult.Load());
            instructions.Add(Create(OpCodes.Ret));

            SetTryCatch(proxyMethodDef, tryStart, catchStart, innerCatchEnd);
            SetTryFinally(proxyMethodDef, poolTryStart, poolFinallyStart, poolFinallyEnd);
        }

        private VariableSimulation? RuntimeAsyncCreateResultVariable(MethodSimulation mProxy)
        {
            var returnType = mProxy.Def.ReturnType;
            if (returnType.IsTask() || returnType.IsValueTask()) return null;

            var resultTypeRef = ((GenericInstanceType)returnType).GenericArguments[0];
            return mProxy.CreateVariable(resultTypeRef);
        }

        private MethodReference RuntimeAsyncResolveAwaitMethod(TypeReference returnType, VariableSimulation? vResult)
        {
            if (returnType.IsTask()) return _mAsyncHelpersAwaitTaskRef!;
            if (returnType.IsValueTask()) return _mAsyncHelpersAwaitValueTaskRef!;
            if (returnType.IsGenericTask()) return _mAsyncHelpersAwaitGenericTaskRef!.WithGenerics(vResult!.Type.Ref);
            if (returnType.IsGenericValueTask()) return _mAsyncHelpersAwaitGenericValueTaskRef!.WithGenerics(vResult!.Type.Ref);

            throw new FodyWeavingException($"Unsupported runtime-async return type: {returnType}");
        }

        private IList<Instruction> RuntimeAsyncInitMethodContext(RouMethod rouMethod, TsWeavingTarget tWeavingTarget, VariableSimulation? vThis, ArgumentSimulation[] args, VariableSimulation<TsMethodContext> vContext, VariableSimulation<TsMo>[] vMos)
        {
            var instructions = new List<Instruction>();

            // .var context = RougamoPool<MethodContext>.Get();
            instructions.AddRange(AssignByPool(vContext));
            // .context.Mos = new IMo[] { ... };
            if (!rouMethod.MethodContextOmits.Contains(Omit.Mos))
            {
                var tMoArray = _tIMoArrayRef.Simulate<TsArray>(this);
                instructions.AddRange(vContext.Value.P_Mos.Assign(tMoArray.NewAsPlainValue(vMos)));
            }
            // .context.Target = this; (值类型使用已拷贝的 vThis 并自动装箱)
            if (!tWeavingTarget.M_Proxy.Def.IsStatic)
            {
                ILoadable target = vThis ?? (ILoadable)new This(_simulations.Object);
                instructions.AddRange(vContext.Value.P_Target.Assign(target));
            }
            // .context.TargetType = typeof(TARGET_TYPE);
            instructions.AddRange(vContext.Value.P_TargetType.Assign(new SystemType(rouMethod.MethodDef.DeclaringType, this)));
            // .context.Method = methodof(TARGET_METHOD);
            instructions.AddRange(vContext.Value.P_Method.Assign(new SystemMethodBase(rouMethod.MethodDef, null, this)));
            // .context.ClosedMethod = methodof(CLOSED_TARGET_METHOD);
            if (HasGenericContext(rouMethod.MethodDef) && !rouMethod.MethodContextOmits.Contains(Omit.ClosedMethod))
            {
                instructions.AddRange(vContext.Value.P_ClosedMethod.Assign(new SystemMethodBase(rouMethod.MethodDef, null, this, true)));
            }
            // .context.Arguments = new object[] { ... };
            if (!rouMethod.MethodContextOmits.Contains(Omit.Arguments))
            {
                var tObjectArray = _tObjectArrayRef.Simulate<TsArray>(this);
                var exceptedRefStructArgs = args.Select(x => x.IsRefStruct() ? x.BeFake(new Null(this)) : x).ToArray();
                instructions.AddRange(vContext.Value.P_Arguments.Assign(tObjectArray.NewAsPlainValue(exceptedRefStructArgs)));
            }

            return instructions;
        }

        private IList<Instruction> RuntimeAsyncProxyCall(TsWeavingTarget tWeavingTarget, ArgumentSimulation[] args, VariableSimulation? vResult)
        {
            var awaitMethodRef = RuntimeAsyncResolveAwaitMethod(tWeavingTarget.M_Proxy.Def.ReturnType, vResult);
            var callActual = tWeavingTarget.M_Actual.Call(tWeavingTarget.M_Proxy, args);

            // 两条 call 紧邻发射，符合 ECMA-335 runtime-async 规范推荐的零额外分配快速路径
            if (vResult == null)
            {
                return [
                    .. callActual,
                    Create(OpCodes.Call, awaitMethodRef)
                ];
            }

            return [
                .. callActual,
                Create(OpCodes.Call, awaitMethodRef),
                vResult.VariableDef.Stloc()
            ];
        }

        private IList<Instruction>? RuntimeAsyncIfOnEntryReplacedReturn(RouMethod rouMethod, VariableSimulation<TsMethodContext> vContext, VariableSimulation? vResult, RuntimeAsyncContext context)
        {
            if (!rouMethod.Features.Contains(Feature.EntryReplace) || rouMethod.MethodContextOmits.Contains(Omit.ReturnValue)) return null;

            return vContext.Value.P_ReturnValueReplaced.If(_ =>
            {
                var instructions = new List<Instruction>();
                if (vResult != null)
                {
                    instructions.Add(vResult.Assign(vContext.Value.P_ReturnValue));
                }
                instructions.Add(Create(OpCodes.Br, context.AnchorOnExit));
                return instructions;
            });
        }

        private IList<Instruction> RuntimeAsyncCheckRetry(RouMethod rouMethod, MethodSimulation mProxy, VariableSimulation<TsMethodContext> vContext, RuntimeAsyncContext context, Feature action, bool insideBlock)
        {
#pragma warning disable CS0618 // Type or member is obsolete
            if (!rouMethod.Features.Contains(Feature.RetryAny | action)) return [];
#pragma warning restore CS0618 // Type or member is obsolete

            return vContext.Value.P_RetryCount.Gt(0).If(_ => [
                .. vContext.Value.M_ResetForRetry.Call(mProxy),
                Create(insideBlock ? OpCodes.Leave : OpCodes.Br, context.AnchorRetry)
            ]);
        }

        private IList<Instruction> RuntimeAsyncSaveResultIfExceptionHandled(RouMethod rouMethod, VariableSimulation<TsMethodContext> vContext, VariableSimulation? vResult)
        {
            if (vResult == null || !rouMethod.Features.Contains(Feature.ExceptionHandle) || rouMethod.MethodContextOmits.Contains(Omit.ReturnValue)) return [];

            return vContext.Value.P_ExceptionHandled.If(_ => vResult.Assign(vContext.Value.P_ReturnValue));
        }

        private IList<Instruction> RuntimeAsyncSaveResultIfExceptionHandled(RouMethod rouMethod, MethodSimulation mProxy, VariableSimulation<TsMethodContext> vContext, VariableSimulation? vResult, ref VariableSimulation? vExceptionHandled)
        {
            if (!rouMethod.Features.Contains(Feature.ExceptionHandle) || rouMethod.MethodContextOmits.Contains(Omit.ReturnValue)) return [];

            var instructions = new List<Instruction>();
            vExceptionHandled ??= mProxy.CreateVariable(_tBooleanRef);

            instructions.Add(vExceptionHandled.Assign(vContext.Value.P_ExceptionHandled));
            if (vResult != null)
            {
                instructions.Add(vExceptionHandled.If(_ => vResult.Assign(vContext.Value.P_ReturnValue)));
            }

            return instructions;
        }

        private IList<Instruction> RuntimeAsyncReturnIfExceptionHandled(VariableSimulation? vExceptionHandled, RuntimeAsyncContext context)
        {
            if (vExceptionHandled == null) return [];

            return vExceptionHandled.If(_ => [Create(OpCodes.Leave, context.AnchorReturnResult)]);
        }

        private IList<Instruction> RuntimeAsyncThrowIfExceptionNotHandled(RouMethod rouMethod, VariableSimulation<TsMethodContext> vContext, VariableSimulation vPersistentException)
        {
            IList<Instruction> throwInsts = [
                .. vPersistentException.Load(),
                Create(OpCodes.Call, _mExceptionDispatchInfoCaptureRef),
                Create(OpCodes.Callvirt, _mExceptionDispatchInfoThrowRef)
            ];

            if (rouMethod.Features.Contains(Feature.ExceptionHandle) && !rouMethod.MethodContextOmits.Contains(Omit.ReturnValue))
            {
                throwInsts = vContext.Value.P_ExceptionHandled.IfNot(_ => throwInsts);
            }

            return vPersistentException.IsNull().IfNot(_ => throwInsts);
        }

        private IList<Instruction> RuntimeAsyncMosOn(RouMethod rouMethod, TsWeavingTarget tWeavingTarget, VariableSimulation<TsMethodContext> vContext, VariableSimulation<TsMo>[] vMos, Feature feature, ForceSync forceSync, Func<TsMo, MethodSimulation> syncMethodFactory, Func<TsMo, MethodSimulation<TsAwaitable>> asyncMethodFactory)
        {
            if (!rouMethod.Features.Contains(feature)) return [];

            var instructions = new List<Instruction>();
            var reverseCall = feature != Feature.OnEntry && Configuration.ReverseCallNonEntry;

            for (var i = 0; i < rouMethod.Mos.Length; i++)
            {
                var j = reverseCall ? rouMethod.Mos.Length - i - 1 : i;
                var mo = rouMethod.Mos[j];
                if (!mo.Features.Contains(feature)) continue;

                var tMo = vMos[j].Value;
                if (mo.ForceSync.Contains(forceSync))
                {
                    instructions.Add(syncMethodFactory(tMo).Call(tWeavingTarget.M_Proxy, vContext));
                }
                else
                {
                    instructions.Add(asyncMethodFactory(tMo).Call(tWeavingTarget.M_Proxy, vContext));
                    instructions.Add(Create(OpCodes.Call, _mAsyncHelpersAwaitValueTaskRef!));
                }
            }

            return instructions;
        }
    }
}
