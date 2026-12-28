using Rougamo;
using Rougamo.Context;
using Rougamo.Metadatas;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues.Attributes;

public class _114_AsyncLogAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"OnSuccessAsync:{context.ReturnValue}");
    }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.Exception?.Message}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

[Optimization(ForceSync = ForceSync.OnEntry | ForceSync.OnException)]
public class _114_SyncExAsyncExitAttribute : RawMoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnEntry");
    }

    public override ValueTask OnEntryAsync(MethodContext context) => default;

    public override void OnSuccess(MethodContext context) { }

    public override ValueTask OnSuccessAsync(MethodContext context) => default;

    public override void OnException(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"OnException:{context.Exception?.Message}");
    }

    public override ValueTask OnExceptionAsync(MethodContext context) => default;

    public override void OnExit(MethodContext context) { }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

[Optimization(ForceSync = ForceSync.OnExit)]
public class _114_AsyncExSyncExitAttribute : RawMoAttribute
{
    public override void OnEntry(MethodContext context) { }

    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
    }

    public override void OnSuccess(MethodContext context) { }

    public override ValueTask OnSuccessAsync(MethodContext context) => default;

    public override void OnException(MethodContext context) { }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.Exception?.Message}");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }

    public override ValueTask OnExitAsync(MethodContext context) => default;
}

[Advice(Feature.OnEntry | Feature.OnExit)]
public class _114_OnlyEntryExitAsyncAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

public class _114_HandleAndAsyncExitAttribute : AsyncMoAttribute
{
    public object Replacement { get; set; }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.Exception?.Message}");
        context.HandledException(this, Replacement);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

public class _114_RetryAsyncAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 2;
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
    }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount--;
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.Exception?.Message}:{context.RetryCount}");
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 0;
        ((List<string>)context.Arguments[0]).Add($"OnSuccessAsync:{context.ReturnValue}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}
