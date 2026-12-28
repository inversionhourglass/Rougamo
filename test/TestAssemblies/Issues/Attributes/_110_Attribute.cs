using Rougamo;
using Rougamo.Context;
using Rougamo.Metadatas;
using System;
using System.Collections.Generic;

namespace Issues.Attributes;

public class _110_Attribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"{GetMethodName(context)} OnEntry");
    }

    public override void OnSuccess(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"{GetMethodName(context)} OnSuccess");
    }

    public override void OnException(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"{GetMethodName(context)} OnException");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"{GetMethodName(context)} OnExit");
    }

    public static string GetMethodName(MethodContext context)
    {
        if (!context.Method.IsGenericMethodDefinition) return context.Method.Name;

        var count = context.Method.GetGenericArguments().Length;

        return $"{context.Method.Name}`{count}";
    }
}

public class _110_EntryThrowAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        throw new InvalidOperationException("entry-boom");
    }
}

public class _110_RecordReturnAttribute : MoAttribute
{
    public override void OnSuccess(MethodContext context)
    {
        if (context.Arguments[0] is List<object> captured && context.ReturnValue != null)
        {
            captured.Add(context.ReturnValue);
        }
    }
}

[Lifetime(Lifetime.Pooled)]
public class _110_PooledAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        if (context.Arguments[0] is List<object> instances)
        {
            instances.Add(this);
        }
    }
}
