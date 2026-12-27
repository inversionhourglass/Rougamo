using Fody;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace Rougamo.Fody.Tests;

public class RuntimeAsyncValidationTests
{
    [Fact]
    public void WeavingRuntimeAsyncMethod_WithoutAsyncHelpers_ThrowsFodyWeavingException()
    {
        var outputDir = Path.GetDirectoryName(typeof(RuntimeAsyncValidationTests).Assembly.Location)!;
        var assemblyNameStr = $"SyntheticRuntimeAsync_{Guid.NewGuid():N}";
        var assemblyPath = Path.Combine(outputDir, $"{assemblyNameStr}.dll");
        try
        {
            var assemblyName = new AssemblyNameDefinition(assemblyNameStr, new Version(1, 0, 0, 0));
            using (var assembly = AssemblyDefinition.CreateAssembly(assemblyName, assemblyNameStr, ModuleKind.Dll))
            {
                var module = assembly.MainModule;
                var moCtorRef = module.ImportReference(typeof(Issues.Attributes._113_SyncHooksAttribute).GetConstructor(Type.EmptyTypes));
                var taskRef = module.ImportReference(typeof(Task));

                var typeDef = new TypeDefinition("Synthetic", "Sample", TypeAttributes.Public | TypeAttributes.Class, module.TypeSystem.Object);
                module.Types.Add(typeDef);

                var methodDef = new MethodDefinition("RunAsync", MethodAttributes.Public, taskRef)
                {
                    ImplAttributes = (MethodImplAttributes)0x2000
                };
                methodDef.CustomAttributes.Add(new CustomAttribute(moCtorRef));
                methodDef.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                typeDef.Methods.Add(methodDef);

                assembly.Write(assemblyPath);
            }

            var weaver = new ModuleWeaver(true);

            // 在 net11.0 以外的核心库下缺少 AsyncHelpers，织入应抛出 FodyWeavingException
#if !NET11_0_OR_GREATER
            var ex = Assert.Throws<FodyWeavingException>(() =>
            {
                weaver.ExecuteTestRun(assemblyPath, false);
            });
            Assert.Contains("AsyncHelpers", ex.Message);
#else
            Assert.NotNull(weaver);
#endif
        }
        finally
        {
            if (File.Exists(assemblyPath))
            {
                File.Delete(assemblyPath);
            }
            var weavedPath = Path.Combine(outputDir, "fodytemp", $"{assemblyNameStr}.dll");
            if (File.Exists(weavedPath))
            {
                File.Delete(weavedPath);
            }
        }
    }
}
