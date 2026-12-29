using Rougamo;
using Rougamo.Context;
using System;

namespace AnalyzerTestAssembly.MethodContextUsage
{
    public class ValidMethodContextUsageAttribute : MoAttribute
    {
        public override void OnEntry(MethodContext context)
        {
            _ = context.Mos;
            _ = context.Target;
            _ = context.TargetType;
            _ = context.Method;
            _ = context.ClosedMethod;
            _ = context.TaskReturnType;
            _ = context.HasReturnValue;

            context.RewriteArguments = true;
            if (context.Arguments.Length > 0)
            {
                context.Arguments[0] = "rewritten";
            }
            context.Datas["key"] = "value";
        }

        public override void OnSuccess(MethodContext context)
        {
            _ = context.ReturnValue;
            context.RetryCount = 1;
            context.ReplaceReturnValue(this, 42);
        }

        public override void OnException(MethodContext context)
        {
            _ = context.Exception;
            context.HandledException(this, 0);
        }

        public static MethodContext CreateForUnitTest()
        {
            var method = typeof(ValidMethodContextUsageAttribute).GetMethod(nameof(CreateForUnitTest))!;
            return new MethodContext
            {
                Mos = [],
                Target = null,
                TargetType = typeof(ValidMethodContextUsageAttribute),
                Method = method,
                ClosedMethod = method,
                Arguments = [],
                ReturnValue = null,
                Exception = null
            };
        }
    }
}
