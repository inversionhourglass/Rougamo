using Rougamo;
using Rougamo.Context;
using System;

namespace AnalyzerTestAssembly.MethodContextUsage
{
    public class InvalidMethodContextUsageAttribute : MoAttribute
    {
        public override void OnEntry(MethodContext context)
        {
            context.Mos = [];
            context.Target = null;
            context.TargetType = typeof(object);
            context.Method = context.Method;
            context.ClosedMethod = context.ClosedMethod;
            context.Arguments = [];
            context.Target ??= new object();
            (context.Method, context.ClosedMethod) = (context.Method, context.ClosedMethod);
            context.SetTaskReturnType(typeof(void));
        }

        public override void OnSuccess(MethodContext context)
        {
            context.ReturnValue = 123;
            context.ResetForRetry();
        }

        public override void OnException(MethodContext context)
        {
            context.Exception = new InvalidOperationException();
        }
    }
}
