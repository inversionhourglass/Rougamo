using Fody;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Rougamo.Context;
using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
#if NETCOREAPP3_0_OR_GREATER
using System.Runtime.Loader;
#endif
using System.Threading.Tasks;
using Xunit;

namespace Rougamo.Fody.Tests;

public class CustomAsyncBuilderValidationTests
{
    [Fact]
    public void NonGenericTaskReturningGenericAwaiter_ThrowsClearFodyWeavingException()
    {
        var ex = AssertWeaveThrows(module =>
        {
            var builderType = CreateSimpleBuilder(module, "BadGenericAwaiterBuilder", out var builderRef);
            var taskType = CreateTaskType(module, "BadGenericAwaiterTask", builderRef, 0);
            var awaiterRef = new GenericInstanceType(module.ImportReference(typeof(TaskAwaiter<>)));
            awaiterRef.GenericArguments.Add(module.TypeSystem.Int32);
            AddGetAwaiter(taskType, awaiterRef);
            AddBuilderTaskProperty(builderType, taskType);
            return taskType;
        });

        Assert.Contains("non-generic task-like types returning a generic awaiter", ex.Message);
    }

    [Fact]
    public void CustomAwaiterMissingGetResult_ThrowsClearFodyWeavingException()
    {
        var ex = AssertWeaveThrows(module =>
        {
            var builderType = CreateSimpleBuilder(module, "NoGetResultBuilder", out var builderRef);
            var taskType = CreateTaskType(module, "NoGetResultTask", builderRef, 0);
            var awaiterType = CreateAwaiterType(module, "NoGetResultAwaiter", implementNotify: true, addIsCompleted: true, addGetResult: false);
            AddGetAwaiter(taskType, awaiterType);
            AddBuilderTaskProperty(builderType, taskType);
            return taskType;
        });

        Assert.Contains("missing public parameterless GetResult()", ex.Message);
    }

    [Fact]
    public void CustomAwaiterMissingIsCompleted_ThrowsClearFodyWeavingException()
    {
        var ex = AssertWeaveThrows(module =>
        {
            var builderType = CreateSimpleBuilder(module, "NoIsCompletedBuilder", out var builderRef);
            var taskType = CreateTaskType(module, "NoIsCompletedTask", builderRef, 0);
            var awaiterType = CreateAwaiterType(module, "NoIsCompletedAwaiter", implementNotify: true, addIsCompleted: false, addGetResult: true);
            AddGetAwaiter(taskType, awaiterType);
            AddBuilderTaskProperty(builderType, taskType);
            return taskType;
        });

        Assert.Contains("missing public bool IsCompleted", ex.Message);
    }

    [Fact]
    public void CustomAwaiterWithoutNotifyCompletion_ThrowsClearFodyWeavingException()
    {
        var ex = AssertWeaveThrows(module =>
        {
            var builderType = CreateSimpleBuilder(module, "NoNotifyBuilder", out var builderRef);
            var taskType = CreateTaskType(module, "NoNotifyTask", builderRef, 0);
            var awaiterType = CreateAwaiterType(module, "NoNotifyAwaiter", implementNotify: false, addIsCompleted: true, addGetResult: true);
            AddGetAwaiter(taskType, awaiterType);
            AddBuilderTaskProperty(builderType, taskType);
            return taskType;
        });

        Assert.Contains("AwaitUnsafeOnCompleted", ex.Message);
        Assert.Contains("AwaitOnCompleted", ex.Message);
    }

    [Fact]
    public void MultiGenericCustomTask_ThrowsClearFodyWeavingException()
    {
        var ex = AssertWeaveThrows(module =>
        {
            var builderType = CreateSimpleBuilder(module, "MultiGenBuilder`2", out var builderRef, 2);
            var taskType = CreateTaskType(module, "MultiGenTask`2", builderRef, 2);
            var awaiterType = CreateAwaiterType(module, "MultiGenAwaiter", implementNotify: true, addIsCompleted: true, addGetResult: true);
            AddGetAwaiter(taskType, awaiterType);

            var taskGit = new GenericInstanceType(taskType);
            taskGit.GenericArguments.Add(module.TypeSystem.Int32);
            taskGit.GenericArguments.Add(module.TypeSystem.String);
            AddBuilderTaskProperty(builderType, taskType);
            return taskGit;
        });

        Assert.Contains("single-generic-parameter task-like types", ex.Message);
    }

    [Fact]
    public void NonAwaitableAsyncMethod_LogsSpecificWarningInsteadOfAsyncVoid()
    {
        var outputDir = Path.GetDirectoryName(typeof(CustomAsyncBuilderValidationTests).Assembly.Location)!;
        var assemblyNameStr = $"SyntheticNoAwaiter_{Guid.NewGuid():N}";
        var assemblyPath = Path.Combine(outputDir, $"{assemblyNameStr}.dll");
        try
        {
            var assemblyName = new AssemblyNameDefinition(assemblyNameStr, new Version(1, 0, 0, 0));
            using (var assembly = AssemblyDefinition.CreateAssembly(assemblyName, assemblyNameStr, ModuleKind.Dll))
            {
                var module = assembly.MainModule;
                var moCtorRef = module.ImportReference(typeof(Issues.Attributes._111_Attribute).GetConstructor(Type.EmptyTypes));
                var noAwaiterTaskRef = module.ImportReference(typeof(Issues.Issue111.NoAwaiterTask));
                var asmAttrCtorRef = module.ImportReference(typeof(AsyncStateMachineAttribute).GetConstructor([typeof(Type)]));
                var objCtorRef = module.ImportReference(typeof(object).GetConstructor(Type.EmptyTypes));

                var sampleType = new TypeDefinition("Synthetic", "Sample", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
                module.Types.Add(sampleType);

                var dummySm = new TypeDefinition("Synthetic", "DummySm", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
                module.Types.Add(dummySm);

                var methodDef = new MethodDefinition("FireAndForget", MethodAttributes.Public | MethodAttributes.Static, noAwaiterTaskRef);
                methodDef.CustomAttributes.Add(new CustomAttribute(moCtorRef));
                var smAttr = new CustomAttribute(asmAttrCtorRef);
                smAttr.ConstructorArguments.Add(new CustomAttributeArgument(module.ImportReference(typeof(Type)), dummySm));
                methodDef.CustomAttributes.Add(smAttr);

                var vRet = new VariableDefinition(noAwaiterTaskRef);
                methodDef.Body.Variables.Add(vRet);
                methodDef.Body.InitLocals = true;
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, vRet));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, noAwaiterTaskRef));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                sampleType.Methods.Add(methodDef);

                assembly.Write(assemblyPath);
            }

            var weaver = new ModuleWeaver(true);
            var result = weaver.ExecuteTestRun(assemblyPath, false);
            var warnings = result.Warnings.Select(w => w.Text).ToArray();
            Assert.Contains(warnings, w => w.Contains("NoAwaiterTask") && w.Contains("instance GetAwaiter()") && w.Contains("extension-method"));
            Assert.DoesNotContain(warnings, w => w.Contains("The async void method"));
        }
        finally
        {
            Cleanup(outputDir, assemblyNameStr, assemblyPath);
        }
    }

    [Fact]
    public void MethodLevelEmptyBuilderOnNonAsyncTask_ThrowsClearFodyWeavingException()
    {
        var ex = AssertMethodLevelBuilderWeaveThrows(module =>
        {
            var valueTypeRef = module.ImportReference(typeof(ValueType));
            var emptyBuilder = new TypeDefinition("Synthetic", "EmptyBuilder", TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, valueTypeRef);
            module.Types.Add(emptyBuilder);
            return emptyBuilder;
        });

        Assert.Contains("EmptyBuilder", ex.Message);
        Assert.Contains("Create()", ex.Message);
        Assert.Contains("Start<TStateMachine>", ex.Message);
        Assert.Contains("Task property", ex.Message);
        Assert.Contains("SetStateMachine", ex.Message);
        Assert.Contains("SetException", ex.Message);
        Assert.Contains("SetResult", ex.Message);
        Assert.DoesNotContain("NullReferenceException", ex.Message);
    }

    [Fact]
    public void MethodLevelMismatchedBuilderTaskType_ThrowsClearFodyWeavingException()
    {
        var ex = AssertMethodLevelBuilderWeaveThrows(module => module.ImportReference(typeof(AsyncTaskMethodBuilder)));

        Assert.Contains("Task property type", ex.Message);
        Assert.Contains("does not match method return type", ex.Message);
    }

    [Fact]
    public void MethodLevelBuilderMissingSetResultArg_ThrowsClearFodyWeavingException()
    {
        var ex = AssertMethodLevelBuilderWeaveThrows(module =>
        {
            var builder = CreateSimpleBuilder(module, "ZeroArgSetResultBuilder", out _);
            var taskOfIntRef = new GenericInstanceType(module.ImportReference(typeof(Task<>)));
            taskOfIntRef.GenericArguments.Add(module.TypeSystem.Int32);
            AddBuilderTaskProperty(builder, taskOfIntRef);
            return builder;
        });

        Assert.Contains("ZeroArgSetResultBuilder", ex.Message);
        Assert.Contains("SetResult(TResult)", ex.Message);
    }

    [Fact]
    public void MethodLevelObjectBuilder_ThrowsClearFodyWeavingException()
    {
        var ex = AssertMethodLevelBuilderWeaveThrows(module => module.TypeSystem.Object);

        Assert.Contains("System.Object", ex.Message);
        Assert.Contains("Create()", ex.Message);
        Assert.DoesNotContain("NullReferenceException", ex.Message);
    }

    [Fact]
    public void WeaverAssemblyVersion_MatchesRougamoPackageVersion()
    {
        var rougamoAsm = typeof(MoAttribute).Assembly;
        var weaverAsm = typeof(ModuleWeaver).Assembly;

        Assert.Equal(rougamoAsm.GetName().Version, weaverAsm.GetName().Version);
        Assert.NotEqual(new Version(1, 0, 0, 0), weaverAsm.GetName().Version);

        var rougamoInfo = rougamoAsm.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .SingleOrDefault()?.InformationalVersion;
        var weaverInfo = weaverAsm.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .SingleOrDefault()?.InformationalVersion;

        Assert.False(string.IsNullOrEmpty(rougamoInfo));
        Assert.False(string.IsNullOrEmpty(weaverInfo));
        Assert.Equal(rougamoInfo!.Split('+')[0], weaverInfo!.Split('+')[0]);
    }

#if NETCOREAPP3_0_OR_GREATER
    [Fact]
    public void CustomTaskReturnTypeCache_DoesNotPreventCollectibleAssemblyUnload()
    {
        var outputDir = Path.GetDirectoryName(typeof(CustomAsyncBuilderValidationTests).Assembly.Location)!;
        var assemblyNameStr = $"SyntheticPluginTask_{Guid.NewGuid():N}";
        var assemblyPath = Path.Combine(outputDir, $"{assemblyNameStr}.dll");
        try
        {
            var assemblyName = new AssemblyNameDefinition(assemblyNameStr, new Version(1, 0, 0, 0));
            using (var assembly = AssemblyDefinition.CreateAssembly(assemblyName, assemblyNameStr, ModuleKind.Dll))
            {
                var module = assembly.MainModule;
                var builderType = CreateSimpleBuilder(module, "PluginTaskBuilder", out var builderRef);
                var taskType = CreateTaskType(module, "PluginTask", builderRef, 0);
                var awaiterType = CreateAwaiterType(module, "PluginTaskAwaiter", implementNotify: true, addIsCompleted: true, addGetResult: true);
                AddGetAwaiter(taskType, awaiterType);
                AddBuilderTaskProperty(builderType, taskType);

                var noAwaiterBuilder = CreateSimpleBuilder(module, "PluginNoAwaiterBuilder", out var noAwaiterBuilderRef);
                var noAwaiterTask = CreateTaskType(module, "PluginNoAwaiterTask", noAwaiterBuilderRef, 0);
                AddBuilderTaskProperty(noAwaiterBuilder, noAwaiterTask);

                var sampleType = new TypeDefinition("Synthetic", "PluginEntry", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
                module.Types.Add(sampleType);

                var m1 = new MethodDefinition("RunAsync", MethodAttributes.Public | MethodAttributes.Static, taskType);
                var v1 = new VariableDefinition(taskType);
                m1.Body.Variables.Add(v1);
                m1.Body.InitLocals = true;
                m1.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, v1));
                m1.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, taskType));
                m1.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
                m1.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                sampleType.Methods.Add(m1);

                var m2 = new MethodDefinition("FireAndForgetAsync", MethodAttributes.Public | MethodAttributes.Static, noAwaiterTask);
                var v2 = new VariableDefinition(noAwaiterTask);
                m2.Body.Variables.Add(v2);
                m2.Body.InitLocals = true;
                m2.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, v2));
                m2.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, noAwaiterTask));
                m2.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
                m2.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                sampleType.Methods.Add(m2);

                assembly.Write(assemblyPath);
            }

            var alcRef = LoadResolveAndUnloadPlugin(assemblyPath);

            for (var i = 0; i < 10 && alcRef.IsAlive; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            Assert.False(alcRef.IsAlive);
        }
        finally
        {
            Cleanup(outputDir, assemblyNameStr, assemblyPath);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadResolveAndUnloadPlugin(string assemblyPath)
    {
        var alc = new AssemblyLoadContext($"PluginAlc_{Guid.NewGuid():N}", isCollectible: true);
        var weakRef = new WeakReference(alc, trackResurrection: true);

        using (var fs = File.OpenRead(assemblyPath))
        {
            var asm = alc.LoadFromStream(fs);
            var entryType = asm.GetType("Synthetic.PluginEntry", true)!;

            var ctx = new MethodContext
            {
                Method = entryType.GetMethod("RunAsync")!
            };
            // Compile-time weaving injects TaskReturnType via SetTaskReturnType;
            // MethodContext holds no static cache and TryReset clears the per-call reference.
            ctx.SetTaskReturnType(typeof(void));
            Assert.Equal(typeof(void), ctx.TaskReturnType);
            Assert.False(ctx.HasReturnValue);
            ctx.TryReset();

            ctx.Method = entryType.GetMethod("FireAndForgetAsync")!;
            Assert.Equal("PluginNoAwaiterTask", ctx.TaskReturnType?.Name);
            Assert.True(ctx.HasReturnValue);
            ctx.TryReset();
        }

        alc.Unload();
        return weakRef;
    }
#endif

    private static FodyWeavingException AssertMethodLevelBuilderWeaveThrows(Func<ModuleDefinition, TypeReference> buildBuilderType)
    {
        var outputDir = Path.GetDirectoryName(typeof(CustomAsyncBuilderValidationTests).Assembly.Location)!;
        var assemblyNameStr = $"SyntheticMethodBuilder_{Guid.NewGuid():N}";
        var assemblyPath = Path.Combine(outputDir, $"{assemblyNameStr}.dll");
        try
        {
            var assemblyName = new AssemblyNameDefinition(assemblyNameStr, new Version(1, 0, 0, 0));
            using (var assembly = AssemblyDefinition.CreateAssembly(assemblyName, assemblyNameStr, ModuleKind.Dll))
            {
                var module = assembly.MainModule;
                var moCtorRef = module.ImportReference(typeof(Issues.Attributes._111_Attribute).GetConstructor(Type.EmptyTypes));
                var ambCtorRef = module.ImportReference(typeof(AsyncMethodBuilderAttribute).GetConstructor([typeof(Type)]));
                var taskOfIntRef = new GenericInstanceType(module.ImportReference(typeof(Task<>)));
                taskOfIntRef.GenericArguments.Add(module.TypeSystem.Int32);
                var fromResultDef = module.ImportReference(typeof(Task).GetMethod(nameof(Task.FromResult))!);
                var fromResultInt = new GenericInstanceMethod(fromResultDef);
                fromResultInt.GenericArguments.Add(module.TypeSystem.Int32);

                var builderTypeRef = buildBuilderType(module);

                var sampleType = new TypeDefinition("Synthetic", "EntryPoint", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
                module.Types.Add(sampleType);

                var methodDef = new MethodDefinition("NotAsyncTaskOfInt", MethodAttributes.Public | MethodAttributes.Static, taskOfIntRef);
                methodDef.CustomAttributes.Add(new CustomAttribute(moCtorRef));
                var ambAttr = new CustomAttribute(ambCtorRef);
                ambAttr.ConstructorArguments.Add(new CustomAttributeArgument(module.ImportReference(typeof(Type)), builderTypeRef));
                methodDef.CustomAttributes.Add(ambAttr);

                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_1));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Call, fromResultInt));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                sampleType.Methods.Add(methodDef);

                assembly.Write(assemblyPath);
            }

            var weaver = new ModuleWeaver(true);
            return Assert.Throws<FodyWeavingException>(() => weaver.ExecuteTestRun(assemblyPath, false));
        }
        finally
        {
            Cleanup(outputDir, assemblyNameStr, assemblyPath);
        }
    }

    private static FodyWeavingException AssertWeaveThrows(Func<ModuleDefinition, TypeReference> buildReturnType)
    {
        var outputDir = Path.GetDirectoryName(typeof(CustomAsyncBuilderValidationTests).Assembly.Location)!;
        var assemblyNameStr = $"SyntheticCustomAsync_{Guid.NewGuid():N}";
        var assemblyPath = Path.Combine(outputDir, $"{assemblyNameStr}.dll");
        try
        {
            var assemblyName = new AssemblyNameDefinition(assemblyNameStr, new Version(1, 0, 0, 0));
            using (var assembly = AssemblyDefinition.CreateAssembly(assemblyName, assemblyNameStr, ModuleKind.Dll))
            {
                var module = assembly.MainModule;
                var moCtorRef = module.ImportReference(typeof(Issues.Attributes._111_Attribute).GetConstructor(Type.EmptyTypes));
                var returnType = buildReturnType(module);

                var sampleType = new TypeDefinition("Synthetic", "Sample", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
                module.Types.Add(sampleType);

                var methodDef = new MethodDefinition("RunAsync", MethodAttributes.Public | MethodAttributes.Static, returnType);
                methodDef.CustomAttributes.Add(new CustomAttribute(moCtorRef));
                var vRet = new VariableDefinition(returnType);
                methodDef.Body.Variables.Add(vRet);
                methodDef.Body.InitLocals = true;
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, vRet));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, returnType));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                sampleType.Methods.Add(methodDef);

                assembly.Write(assemblyPath);
            }

            var weaver = new ModuleWeaver(true);
            return Assert.Throws<FodyWeavingException>(() => weaver.ExecuteTestRun(assemblyPath, false));
        }
        finally
        {
            Cleanup(outputDir, assemblyNameStr, assemblyPath);
        }
    }

    private static TypeDefinition CreateSimpleBuilder(ModuleDefinition module, string name, out TypeDefinition builderRef, int genericCount = 0)
    {
        var valueTypeRef = module.ImportReference(typeof(ValueType));
        var builder = new TypeDefinition("Synthetic", name, TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, valueTypeRef);
        for (var i = 0; i < genericCount; i++)
        {
            builder.GenericParameters.Add(new GenericParameter($"T{i}", builder));
        }
        module.Types.Add(builder);

        var create = new MethodDefinition("Create", MethodAttributes.Public | MethodAttributes.Static, builder);
        var v = new VariableDefinition(builder);
        create.Body.Variables.Add(v);
        create.Body.InitLocals = true;
        create.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, v));
        create.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, builder));
        create.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
        create.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builder.Methods.Add(create);

        var start = new MethodDefinition("Start", MethodAttributes.Public, module.TypeSystem.Void);
        var gpSm = new GenericParameter("TStateMachine", start);
        start.GenericParameters.Add(gpSm);
        start.Parameters.Add(new ParameterDefinition("stateMachine", ParameterAttributes.None, new ByReferenceType(gpSm)));
        start.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builder.Methods.Add(start);

        var setSm = new MethodDefinition("SetStateMachine", MethodAttributes.Public, module.TypeSystem.Void);
        setSm.Parameters.Add(new ParameterDefinition("stateMachine", ParameterAttributes.None, module.ImportReference(typeof(IAsyncStateMachine))));
        setSm.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builder.Methods.Add(setSm);

        var setResult = new MethodDefinition("SetResult", MethodAttributes.Public, module.TypeSystem.Void);
        setResult.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builder.Methods.Add(setResult);

        var setEx = new MethodDefinition("SetException", MethodAttributes.Public, module.TypeSystem.Void);
        setEx.Parameters.Add(new ParameterDefinition("exception", ParameterAttributes.None, module.ImportReference(typeof(Exception))));
        setEx.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builder.Methods.Add(setEx);

        var awaitOnCompleted = new MethodDefinition("AwaitOnCompleted", MethodAttributes.Public, module.TypeSystem.Void);
        var gpA = new GenericParameter("TAwaiter", awaitOnCompleted);
        var gpS = new GenericParameter("TStateMachine", awaitOnCompleted);
        awaitOnCompleted.GenericParameters.Add(gpA);
        awaitOnCompleted.GenericParameters.Add(gpS);
        awaitOnCompleted.Parameters.Add(new ParameterDefinition("awaiter", ParameterAttributes.None, new ByReferenceType(gpA)));
        awaitOnCompleted.Parameters.Add(new ParameterDefinition("stateMachine", ParameterAttributes.None, new ByReferenceType(gpS)));
        awaitOnCompleted.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builder.Methods.Add(awaitOnCompleted);

        builderRef = builder;
        return builder;
    }

    private static TypeDefinition CreateTaskType(ModuleDefinition module, string name, TypeDefinition builderType, int genericCount)
    {
        var valueTypeRef = module.ImportReference(typeof(ValueType));
        var taskType = new TypeDefinition("Synthetic", name, TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, valueTypeRef);
        for (var i = 0; i < genericCount; i++)
        {
            taskType.GenericParameters.Add(new GenericParameter($"T{i}", taskType));
        }

        var ambCtor = module.ImportReference(typeof(AsyncMethodBuilderAttribute).GetConstructor([typeof(Type)]));
        var attr = new CustomAttribute(ambCtor);
        attr.ConstructorArguments.Add(new CustomAttributeArgument(module.ImportReference(typeof(Type)), builderType));
        taskType.CustomAttributes.Add(attr);

        module.Types.Add(taskType);
        return taskType;
    }

    private static void AddBuilderTaskProperty(TypeDefinition builderType, TypeReference taskType)
    {
        var getter = new MethodDefinition("get_Task", MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig, taskType);
        var v = new VariableDefinition(taskType);
        getter.Body.Variables.Add(v);
        getter.Body.InitLocals = true;
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, v));
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, taskType));
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        builderType.Methods.Add(getter);
        builderType.Properties.Add(new PropertyDefinition("Task", PropertyAttributes.None, taskType) { GetMethod = getter });
    }

    private static void AddGetAwaiter(TypeDefinition taskType, TypeReference awaiterType)
    {
        var m = new MethodDefinition("GetAwaiter", MethodAttributes.Public, awaiterType);
        var v = new VariableDefinition(awaiterType);
        m.Body.Variables.Add(v);
        m.Body.InitLocals = true;
        m.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloca_S, v));
        m.Body.Instructions.Add(Instruction.Create(OpCodes.Initobj, awaiterType));
        m.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc_0));
        m.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        taskType.Methods.Add(m);
    }

    private static TypeDefinition CreateAwaiterType(ModuleDefinition module, string name, bool implementNotify, bool addIsCompleted, bool addGetResult)
    {
        var valueTypeRef = module.ImportReference(typeof(ValueType));
        var awaiter = new TypeDefinition("Synthetic", name, TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, valueTypeRef);
        module.Types.Add(awaiter);

        if (implementNotify)
        {
            awaiter.Interfaces.Add(new InterfaceImplementation(module.ImportReference(typeof(INotifyCompletion))));
            var onCompleted = new MethodDefinition("OnCompleted", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.NewSlot | MethodAttributes.HideBySig, module.TypeSystem.Void);
            onCompleted.Parameters.Add(new ParameterDefinition("continuation", ParameterAttributes.None, module.ImportReference(typeof(Action))));
            onCompleted.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            awaiter.Methods.Add(onCompleted);
        }

        if (addIsCompleted)
        {
            var getter = new MethodDefinition("get_IsCompleted", MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig, module.TypeSystem.Boolean);
            getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_1));
            getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            awaiter.Methods.Add(getter);
            awaiter.Properties.Add(new PropertyDefinition("IsCompleted", PropertyAttributes.None, module.TypeSystem.Boolean) { GetMethod = getter });
        }

        if (addGetResult)
        {
            var getResult = new MethodDefinition("GetResult", MethodAttributes.Public, module.TypeSystem.Void);
            getResult.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            awaiter.Methods.Add(getResult);
        }

        return awaiter;
    }

    private static void Cleanup(string outputDir, string assemblyNameStr, string assemblyPath)
    {
        if (File.Exists(assemblyPath)) File.Delete(assemblyPath);
        var weavedPath = Path.Combine(outputDir, "fodytemp", $"{assemblyNameStr}.dll");
        if (File.Exists(weavedPath)) File.Delete(weavedPath);
    }
}
