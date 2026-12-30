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

public class _110_EarlyDisposeAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnEntry");
    }

    public override void OnSuccess(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnSuccess");
        if (context.Arguments.Length > 1 && context.Arguments[1] is List<object> captured && context.ReturnValue != null)
        {
            captured.Add(context.ReturnValue);
        }
    }

    public override void OnException(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"OnException:{context.Exception?.Message}");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }
}

public class _110_EarlyDisposeAsyncAttribute : AsyncMoAttribute
{
    public override async System.Threading.Tasks.ValueTask OnEntryAsync(MethodContext context)
    {
        await System.Threading.Tasks.Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
    }

    public override async System.Threading.Tasks.ValueTask OnSuccessAsync(MethodContext context)
    {
        await System.Threading.Tasks.Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnSuccessAsync");
        if (context.Arguments.Length > 1 && context.Arguments[1] is List<object> captured && context.ReturnValue != null)
        {
            captured.Add(context.ReturnValue);
        }
    }

    public override async System.Threading.Tasks.ValueTask OnExceptionAsync(MethodContext context)
    {
        await System.Threading.Tasks.Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.Exception?.Message}");
    }

    public override async System.Threading.Tasks.ValueTask OnExitAsync(MethodContext context)
    {
        await System.Threading.Tasks.Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

[Advice(Feature.OnSuccess)]
public class _110_OnlySuccessAttribute : MoAttribute
{
    public override void OnSuccess(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnSuccess");
    }
}

[Lifetime(Lifetime.Pooled)]
public class _110_PooledLogAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnEntry");
        if (context.Arguments.Length > 1 && context.Arguments[1] is List<object> instances)
        {
            instances.Add(this);
        }
    }

    public override void OnSuccess(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnSuccess");
    }

    public override void OnException(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"OnException:{context.Exception?.Message}");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }
}
