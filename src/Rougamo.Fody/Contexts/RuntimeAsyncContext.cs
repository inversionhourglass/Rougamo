using Mono.Cecil.Cil;
using System;
using System.Linq;
using static Mono.Cecil.Cil.Instruction;

namespace Rougamo.Fody.Contexts
{
    internal class RuntimeAsyncContext(RouMethod rouMethod)
    {
        public bool OnExceptionAllInSync { get; } = rouMethod.Mos.All(x => !x.Features.Contains(Feature.OnException) || x.ForceSync.Contains(ForceSync.OnException));

        public bool OnExitAllInSync { get; } = rouMethod.Mos.All(x => !x.Features.Contains(Feature.OnExit) || x.ForceSync.Contains(ForceSync.OnExit));

        public Instruction AnchorRetry { get; } = Create(OpCodes.Nop);

        public Instruction AnchorOnException { get; } = Create(OpCodes.Nop);

        public Instruction AnchorOnExit { get; } = Create(OpCodes.Nop);

        public Instruction AnchorReturnResult { get; } = Create(OpCodes.Nop);
    }
}
