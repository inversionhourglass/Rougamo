using Rougamo;
using Rougamo.Context;
using Rougamo.Metadatas;
using System.Collections.Generic;
using System.Reflection;

namespace BasicUsage.Attributes
{
    public class ClosedMethodRecordAttribute : MoAttribute
    {
        public override void OnEntry(MethodContext context)
        {
            ((List<MethodBase[]>)context.Arguments[0]).Add([context.Method, context.ClosedMethod]);
        }
    }

    [Optimization(MethodContext = Omit.ClosedMethod)]
    public class OmitClosedMethodRecordAttribute : MoAttribute
    {
        public override void OnEntry(MethodContext context)
        {
            ((List<MethodBase[]>)context.Arguments[0]).Add([context.Method, context.ClosedMethod]);
        }
    }

    [Optimization(MethodContext = Omit.All)]
    public class OmitAllClosedMethodRecordAttribute : MoAttribute
    {
        public static MethodBase[] LastRecord { get; set; }

        public override void OnEntry(MethodContext context)
        {
            LastRecord = [context.Method, context.ClosedMethod];
        }
    }
}
