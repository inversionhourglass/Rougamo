using Mono.Cecil;
using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace Rougamo.Fody.Tests;

/// <summary>
/// 验证 <see cref="MonoCloneExtension.Clone(MethodDefinition, string, Dictionary{object, object}, bool)"/>
/// 克隆泛型方法时，返回值、参数与泛型约束中对泛型参数的引用都会重映射到克隆后的泛型参数，
/// 且不会污染原方法。
/// </summary>
public class MonoCloneExtensionTest
{
    [Fact]
    public void Clone_GenericMethod_SignatureUsesClonedGenericParameters()
    {
        var module = ModuleDefinition.CreateModule(nameof(MonoCloneExtensionTest), ModuleKind.Dll);
        var typeDef = new TypeDefinition("Ns", "C", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
        module.Types.Add(typeDef);

        // T M<T, U>(List<T> items, T[] array, ref T byRef) where T : U
        var methodDef = new MethodDefinition("M", MethodAttributes.Public, module.TypeSystem.Void);
        typeDef.Methods.Add(methodDef);
        var gpT = new GenericParameter("T", methodDef);
        var gpU = new GenericParameter("U", methodDef);
        methodDef.GenericParameters.Add(gpT);
        methodDef.GenericParameters.Add(gpU);
        gpT.Constraints.Add(new GenericParameterConstraint(gpU));

        var listOfT = new GenericInstanceType(module.ImportReference(typeof(List<>)));
        listOfT.GenericArguments.Add(gpT);
        methodDef.Parameters.Add(new ParameterDefinition("items", ParameterAttributes.None, listOfT));
        methodDef.Parameters.Add(new ParameterDefinition("array", ParameterAttributes.None, new ArrayType(gpT)));
        methodDef.Parameters.Add(new ParameterDefinition("byRef", ParameterAttributes.None, new ByReferenceType(gpT)));
        methodDef.ReturnType = gpT;

        var clonedMethodDef = methodDef.Clone("M2");

        var clonedT = clonedMethodDef.GenericParameters[0];
        var clonedU = clonedMethodDef.GenericParameters[1];

        // 返回值 T 应指向克隆后的泛型参数
        Assert.Same(clonedT, clonedMethodDef.ReturnType);

        // List<T> 参数的泛型实参应指向克隆后的泛型参数
        var clonedItems = Assert.IsType<GenericInstanceType>(clonedMethodDef.Parameters[0].ParameterType);
        Assert.Same(clonedT, clonedItems.GenericArguments[0]);

        // T[] 参数的元素类型应指向克隆后的泛型参数
        var clonedArray = Assert.IsType<ArrayType>(clonedMethodDef.Parameters[1].ParameterType);
        Assert.Same(clonedT, clonedArray.ElementType);

        // ref T 参数的元素类型应指向克隆后的泛型参数
        var clonedByRef = Assert.IsType<ByReferenceType>(clonedMethodDef.Parameters[2].ParameterType);
        Assert.Same(clonedT, clonedByRef.ElementType);

        // 泛型约束 where T : U 应指向克隆后的泛型参数，且不与原泛型参数共享约束实例
        Assert.NotSame(gpT.Constraints[0], clonedT.Constraints[0]);
        Assert.Same(clonedU, clonedT.Constraints[0].ConstraintType);

        // 原方法不应被克隆过程污染
        Assert.Same(gpT, methodDef.ReturnType);
        Assert.Same(gpU, gpT.Constraints[0].ConstraintType);
        Assert.Same(gpT, ((GenericInstanceType)methodDef.Parameters[0].ParameterType).GenericArguments[0]);
        Assert.Same(gpT, ((ArrayType)methodDef.Parameters[1].ParameterType).ElementType);
    }

    private static ModuleDefinition CreateTestModule()
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location)!);
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(ValueTask).Assembly.Location)!);
        return ModuleDefinition.CreateModule(nameof(MonoCloneExtensionTest), new ModuleParameters
        {
            Kind = ModuleKind.Dll,
            AssemblyResolver = resolver
        });
    }

    [Fact]
    public void Clone_RuntimeAsyncAndGenericBody_PreservesImplAttributesAndRemapsBodyReferences()
    {
        var module = CreateTestModule();
        var typeDef = new TypeDefinition("Ns", "RuntimeAsyncHolder", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
        module.Types.Add(typeDef);

        // 构造泛型辅助方法 AwaitStub<T>(Task<T>) 用于模拟 AsyncHelpers.Await<T>
        var taskDef = module.ImportReference(typeof(Task<>));
        var awaitStub = new MethodDefinition("AwaitStub", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Void);
        var awaitGp = new GenericParameter("T", awaitStub);
        awaitStub.GenericParameters.Add(awaitGp);
        var awaitTaskOfT = new GenericInstanceType(taskDef);
        awaitTaskOfT.GenericArguments.Add(awaitGp);
        awaitStub.Parameters.Add(new ParameterDefinition("task", ParameterAttributes.None, awaitTaskOfT));
        awaitStub.ReturnType = awaitGp;
        typeDef.Methods.Add(awaitStub);

        // Task<T> M<T>(Task<T> task) with ImplAttributes = Async (0x2000) | NoInlining
        var methodDef = new MethodDefinition("M", MethodAttributes.Public, module.TypeSystem.Void);
        typeDef.Methods.Add(methodDef);
        var gpT = new GenericParameter("T", methodDef);
        methodDef.GenericParameters.Add(gpT);
        var taskOfT = new GenericInstanceType(taskDef);
        taskOfT.GenericArguments.Add(gpT);
        methodDef.ReturnType = taskOfT;
        methodDef.Parameters.Add(new ParameterDefinition("task", ParameterAttributes.None, taskOfT));
        methodDef.ImplAttributes = (MethodImplAttributes)0x2000 | MethodImplAttributes.NoInlining;

        var listOfT = new GenericInstanceType(module.ImportReference(typeof(List<>)));
        listOfT.GenericArguments.Add(gpT);
        var vT = new VariableDefinition(gpT);
        var vListT = new VariableDefinition(listOfT);
        methodDef.Body.Variables.Add(vT);
        methodDef.Body.Variables.Add(vListT);

        var gimAwait = new GenericInstanceMethod(awaitStub);
        gimAwait.GenericArguments.Add(gpT);

        var tryStart = Instruction.Create(OpCodes.Ldarg_1);
        var callAwait = Instruction.Create(OpCodes.Call, gimAwait);
        var stlocT = Instruction.Create(OpCodes.Stloc, vT);
        var initList = Instruction.Create(OpCodes.Box, listOfT);
        var pop = Instruction.Create(OpCodes.Pop);
        var leaveEnd = Instruction.Create(OpCodes.Leave, pop);
        var catchStart = Instruction.Create(OpCodes.Pop);
        var catchLeave = Instruction.Create(OpCodes.Leave, pop);
        var ret = Instruction.Create(OpCodes.Ret);

        methodDef.Body.Instructions.Add(tryStart);
        methodDef.Body.Instructions.Add(callAwait);
        methodDef.Body.Instructions.Add(stlocT);
        methodDef.Body.Instructions.Add(initList);
        methodDef.Body.Instructions.Add(leaveEnd);
        methodDef.Body.Instructions.Add(catchStart);
        methodDef.Body.Instructions.Add(catchLeave);
        methodDef.Body.Instructions.Add(pop);
        methodDef.Body.Instructions.Add(ret);

        // 使用 List<T> 构造泛型异常占位 CatchType 以验证 RemapTypeReference
        methodDef.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
        {
            TryStart = tryStart,
            TryEnd = catchStart,
            HandlerStart = catchStart,
            HandlerEnd = pop,
            CatchType = listOfT
        });

        var clonedMethodDef = methodDef.Clone("M2");
        var clonedT = clonedMethodDef.GenericParameters[0];

        Assert.Equal(methodDef.ImplAttributes, clonedMethodDef.ImplAttributes);
        Assert.True(clonedMethodDef.IsRuntimeAsync());

        // 局部变量类型应指向克隆后的泛型参数
        Assert.Same(clonedT, clonedMethodDef.Body.Variables[0].VariableType);
        var clonedListT = Assert.IsType<GenericInstanceType>(clonedMethodDef.Body.Variables[1].VariableType);
        Assert.Same(clonedT, clonedListT.GenericArguments[0]);

        // 指令操作数中的 GenericInstanceMethod 与 TypeReference 应指向克隆后的泛型参数
        var clonedGim = Assert.IsType<GenericInstanceMethod>(clonedMethodDef.Body.Instructions[1].Operand);
        Assert.Same(clonedT, clonedGim.GenericArguments[0]);
        var clonedBoxType = Assert.IsType<GenericInstanceType>(clonedMethodDef.Body.Instructions[3].Operand);
        Assert.Same(clonedT, clonedBoxType.GenericArguments[0]);

        // 异常处理器 CatchType 应指向克隆后的泛型参数
        var clonedCatchType = Assert.IsType<GenericInstanceType>(clonedMethodDef.Body.ExceptionHandlers[0].CatchType);
        Assert.Same(clonedT, clonedCatchType.GenericArguments[0]);

        // 原方法不应被污染
        Assert.Same(gpT, methodDef.Body.Variables[0].VariableType);
        Assert.Same(gpT, ((GenericInstanceMethod)methodDef.Body.Instructions[1].Operand).GenericArguments[0]);
        Assert.Same(gpT, ((GenericInstanceType)methodDef.Body.ExceptionHandlers[0].CatchType).GenericArguments[0]);
    }

    [Fact]
    public void TypeAndMethodRuntimeAsyncHelpers_WorkAsExpected()
    {
        var module = CreateTestModule();
        var typeDef = new TypeDefinition("Ns", "HelperCheck", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
        module.Types.Add(typeDef);

        var syncMethod = new MethodDefinition("Sync", MethodAttributes.Public, module.TypeSystem.Void);
        var asyncMethod = new MethodDefinition("Async", MethodAttributes.Public, module.ImportReference(typeof(Task)))
        {
            ImplAttributes = (MethodImplAttributes)0x2000
        };
        typeDef.Methods.Add(syncMethod);
        typeDef.Methods.Add(asyncMethod);

        Assert.False(syncMethod.IsRuntimeAsync());
        Assert.True(asyncMethod.IsRuntimeAsync());

        var taskRef = module.ImportReference(typeof(Task));
        var taskIntRef = new GenericInstanceType(module.ImportReference(typeof(Task<>)));
        taskIntRef.GenericArguments.Add(module.TypeSystem.Int32);
        var valueTaskRef = module.ImportReference(typeof(ValueTask));
        var valueTaskIntRef = new GenericInstanceType(module.ImportReference(typeof(ValueTask<>)));
        valueTaskIntRef.GenericArguments.Add(module.TypeSystem.Int32);

        Assert.True(taskRef.IsStandardTaskOrValueTask());
        Assert.True(taskIntRef.IsStandardTaskOrValueTask());
        Assert.True(valueTaskRef.IsStandardTaskOrValueTask());
        Assert.True(valueTaskIntRef.IsStandardTaskOrValueTask());
        Assert.False(module.TypeSystem.Void.IsStandardTaskOrValueTask());
        Assert.False(module.TypeSystem.Int32.IsStandardTaskOrValueTask());
        Assert.False(typeDef.IsStandardTaskOrValueTask());

        var byRefLikeAttrDef = new TypeDefinition("System.Runtime.CompilerServices", "IsByRefLikeAttribute", TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed, module.ImportReference(typeof(Attribute)));
        var byRefLikeCtorDef = new MethodDefinition(".ctor", MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, module.TypeSystem.Void);
        byRefLikeAttrDef.Methods.Add(byRefLikeCtorDef);
        module.Types.Add(byRefLikeAttrDef);

        var refStructDef = new TypeDefinition("Ns", "MyRefStruct", TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed, module.ImportReference(typeof(ValueType)));
        refStructDef.CustomAttributes.Add(new CustomAttribute(byRefLikeCtorDef));
        module.Types.Add(refStructDef);

        Assert.True(refStructDef.IsByRefLike());
        Assert.False(typeDef.IsByRefLike());
    }
}
