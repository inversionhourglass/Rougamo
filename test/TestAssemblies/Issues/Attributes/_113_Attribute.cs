using Rougamo;
using Rougamo.Context;
using Rougamo.Flexibility;
using Rougamo.Metadatas;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues.Attributes;

public class _113_AsyncHooksAttribute : AsyncMoAttribute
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
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.Exception?.GetType().Name}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

[Optimization(ForceSync = ForceSync.All)]
public class _113_SyncHooksAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnEntry");
    }

    public override void OnSuccess(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"OnSuccess:{context.ReturnValue}");
    }

    public override void OnException(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add($"OnException:{context.Exception?.GetType().Name}");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }
}

[Optimization(ForceSync = ForceSync.OnEntry | ForceSync.OnException)]
public class _113_SyncExAsyncExitAttribute : RawMoAttribute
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
        ((List<string>)context.Arguments[0]).Add("OnException");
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
public class _113_AsyncExSyncExitAttribute : RawMoAttribute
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
        ((List<string>)context.Arguments[0]).Add("OnExceptionAsync");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }

    public override ValueTask OnExitAsync(MethodContext context) => default;
}

public abstract class _113_OrderBaseAttribute : AsyncMoAttribute, IFlexibleOrderable
{
    public virtual double Order { get; set; }

    protected abstract string Tag { get; }

    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"Entry:{Tag}");
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"Success:{Tag}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"Exit:{Tag}");
    }
}

public class _113_Order1Attribute : _113_OrderBaseAttribute
{
    public override double Order { get; set; } = 1;

    protected override string Tag => "1";
}

public class _113_Order2Attribute : _113_OrderBaseAttribute
{
    public override double Order { get; set; } = 2;

    protected override string Tag => "2";
}

public class _113_EntryReplaceAttribute : AsyncMoAttribute
{
    public object Replacement { get; set; }

    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
        context.ReplaceReturnValue(this, Replacement);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

[Optimization(ForceSync = ForceSync.OnExit)]
public class _113_EntryReplaceSyncExitAttribute : RawMoAttribute
{
    public object Replacement { get; set; }

    public override void OnEntry(MethodContext context) { }

    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
        context.ReplaceReturnValue(this, Replacement);
    }

    public override void OnSuccess(MethodContext context) { }

    public override ValueTask OnSuccessAsync(MethodContext context) => default;

    public override void OnException(MethodContext context) { }

    public override ValueTask OnExceptionAsync(MethodContext context) => default;

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }

    public override ValueTask OnExitAsync(MethodContext context) => default;
}

public class _113_SuccessReplaceAttribute : AsyncMoAttribute
{
    public object Replacement { get; set; }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add($"OnSuccessAsync:{context.ReturnValue}");
        context.ReplaceReturnValue(this, Replacement);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

public class _113_ExceptionHandleAttribute : AsyncMoAttribute
{
    public object Replacement { get; set; }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExceptionAsync");
        context.HandledException(this, Replacement);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

[Optimization(ForceSync = ForceSync.OnException | ForceSync.OnExit)]
public class _113_SyncExceptionHandleAttribute : MoAttribute
{
    public object Replacement { get; set; }

    public override void OnException(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnException");
        context.HandledException(this, Replacement);
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add("OnExit");
    }
}

public class _113_AsyncRetryAttribute : AsyncMoAttribute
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
        ((List<string>)context.Arguments[0]).Add($"OnExceptionAsync:{context.RetryCount}");
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount--;
        ((List<string>)context.Arguments[0]).Add($"OnSuccessAsync:{context.RetryCount}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add("OnExitAsync");
    }
}

public class _113_RewriteArgsAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        context.Arguments[1] = "rewritten";
        context.Arguments[2] = 99;
        context.RewriteArguments = true;
    }
}

public class _113_RecordTargetAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add(context.Target);
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add($"Success:{context.ReturnValue}");
    }
}

public class _113_StructRetryAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 2;
        ((List<object>)context.Arguments[0]).Add(context.Target);
    }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount--;
        ((List<object>)context.Arguments[0]).Add("OnExceptionAsync");
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 0;
        ((List<object>)context.Arguments[0]).Add($"Success:{context.ReturnValue}");
    }
}

[Lifetime(Lifetime.Pooled)]
[Advice(Feature.OnEntry | Feature.OnExit)]
public class _113_PooledAttribute : AsyncMoAttribute, IResettable
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add(this);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add("Exit");
    }

    public bool TryReset() => true;
}

[Lifetime(Lifetime.Singleton)]
[Advice(Feature.OnEntry | Feature.OnExit)]
public class _113_SingletonAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add(this);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add("Exit");
    }
}

[Lifetime(Lifetime.Transient)]
[Advice(Feature.OnEntry | Feature.OnExit)]
public class _113_TransientAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add(this);
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<object>)context.Arguments[0]).Add("Exit");
    }
}
