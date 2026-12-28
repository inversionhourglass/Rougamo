using Rougamo;
using Rougamo.Context;
using Rougamo.Flexibility;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues.Attributes;

public class _RetryReset_SyncAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        context.RetryCount = 2;
        context.Datas["tag"] = "kept";
        ((List<string>)context.Arguments[0]).Add("OnEntry");
    }

    public override void OnException(MethodContext context)
    {
        context.RetryCount--;
        ((List<string>)context.Arguments[0]).Add(
            $"OnException:{context.Exception?.Message}:HasEx={context.HasException}:Ret={context.ReturnValue}:Replaced={context.ReturnValueReplaced}:Handled={context.ExceptionHandled}:Tag={context.Datas["tag"]}");
    }

    public override void OnSuccess(MethodContext context)
    {
        context.RetryCount = 0;
        ((List<string>)context.Arguments[0]).Add(
            $"OnSuccess:{context.ReturnValue}:HasEx={context.HasException}:ExNull={context.Exception == null}:Handled={context.ExceptionHandled}:Replaced={context.ReturnValueReplaced}:Tag={context.Datas["tag"]}");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add(
            $"OnExit:HasEx={context.HasException}:ExNull={context.Exception == null}:Ret={context.ReturnValue}:Handled={context.ExceptionHandled}:Replaced={context.ReturnValueReplaced}:Tag={context.Datas["tag"]}");
    }
}

public class _RetryReset_AsyncAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 2;
        context.Datas["tag"] = "kept";
        ((List<string>)context.Arguments[0]).Add("OnEntryAsync");
    }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount--;
        ((List<string>)context.Arguments[0]).Add(
            $"OnExceptionAsync:{context.Exception?.Message}:HasEx={context.HasException}:Ret={context.ReturnValue}:Replaced={context.ReturnValueReplaced}:Handled={context.ExceptionHandled}:Tag={context.Datas["tag"]}");
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 0;
        ((List<string>)context.Arguments[0]).Add(
            $"OnSuccessAsync:{context.ReturnValue}:HasEx={context.HasException}:ExNull={context.Exception == null}:Handled={context.ExceptionHandled}:Replaced={context.ReturnValueReplaced}:Tag={context.Datas["tag"]}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add(
            $"OnExitAsync:HasEx={context.HasException}:ExNull={context.Exception == null}:Ret={context.ReturnValue}:Handled={context.ExceptionHandled}:Replaced={context.ReturnValueReplaced}:Tag={context.Datas["tag"]}");
    }
}

public class _RetryReset_RetryOnSuccessSyncAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        context.RetryCount = 2;
    }

    public override void OnSuccess(MethodContext context)
    {
        context.RetryCount--;
        ((List<string>)context.Arguments[0]).Add($"OnSuccess:{context.ReturnValue}:HasEx={context.HasException}");
    }

    public override void OnException(MethodContext context)
    {
        context.RetryCount = 0;
        ((List<string>)context.Arguments[0]).Add(
            $"OnException:{context.Exception?.Message}:RetNull={context.ReturnValue == null}:Replaced={context.ReturnValueReplaced}:ModNull={context.ReturnValueModifier == null}");
    }

    public override void OnExit(MethodContext context)
    {
        ((List<string>)context.Arguments[0]).Add(
            $"OnExit:HasEx={context.HasException}:RetNull={context.ReturnValue == null}:Replaced={context.ReturnValueReplaced}");
    }
}

public class _RetryReset_RetryOnSuccessAsyncAttribute : AsyncMoAttribute
{
    public override async ValueTask OnEntryAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 2;
    }

    public override async ValueTask OnSuccessAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount--;
        ((List<string>)context.Arguments[0]).Add($"OnSuccessAsync:{context.ReturnValue}:HasEx={context.HasException}");
    }

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        context.RetryCount = 0;
        ((List<string>)context.Arguments[0]).Add(
            $"OnExceptionAsync:{context.Exception?.Message}:RetNull={context.ReturnValue == null}:Replaced={context.ReturnValueReplaced}:ModNull={context.ReturnValueModifier == null}");
    }

    public override async ValueTask OnExitAsync(MethodContext context)
    {
        await Task.Yield();
        ((List<string>)context.Arguments[0]).Add(
            $"OnExitAsync:HasEx={context.HasException}:RetNull={context.ReturnValue == null}:Replaced={context.ReturnValueReplaced}");
    }
}

public class _RetryReset_HandleFirstSyncAttribute : MoAttribute, IFlexibleOrderable
{
    public double Order { get; set; } = 2;

    public override void OnException(MethodContext context)
    {
        var logs = (List<string>)context.Arguments[0];
        if (!context.Datas.Contains("handledOnce"))
        {
            context.Datas["handledOnce"] = true;
            context.HandledException(this, 777);
            logs.Add("Mo1:Handled");
        }
        else
        {
            logs.Add($"Mo1:SecondEx:Handled={context.ExceptionHandled}:HandlerNull={context.ExceptionHandler == null}:RetNull={context.ReturnValue == null}:Replaced={context.ReturnValueReplaced}:ModNull={context.ReturnValueModifier == null}");
        }
    }
}

public class _RetryReset_ForceRetryOnceSyncAttribute : MoAttribute, IFlexibleOrderable
{
    public double Order { get; set; } = 1;

    public override void OnException(MethodContext context)
    {
        var logs = (List<string>)context.Arguments[0];
        if (!context.Datas.Contains("retriedOnce"))
        {
            context.Datas["retriedOnce"] = true;
            context.RetryCount = 1;
            logs.Add("Mo2:Retry");
        }
        else
        {
            context.RetryCount = 0;
            logs.Add($"Mo2:SecondEx:Handled={context.ExceptionHandled}:RetNull={context.ReturnValue == null}");
        }
    }
}

public class _RetryReset_HandleFirstAsyncAttribute : AsyncMoAttribute, IFlexibleOrderable
{
    public double Order { get; set; } = 2;

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        var logs = (List<string>)context.Arguments[0];
        if (!context.Datas.Contains("handledOnce"))
        {
            context.Datas["handledOnce"] = true;
            context.HandledException(this, 777);
            logs.Add("Mo1:HandledAsync");
        }
        else
        {
            logs.Add($"Mo1:SecondExAsync:Handled={context.ExceptionHandled}:HandlerNull={context.ExceptionHandler == null}:RetNull={context.ReturnValue == null}:Replaced={context.ReturnValueReplaced}:ModNull={context.ReturnValueModifier == null}");
        }
    }
}

public class _RetryReset_ForceRetryOnceAsyncAttribute : AsyncMoAttribute, IFlexibleOrderable
{
    public double Order { get; set; } = 1;

    public override async ValueTask OnExceptionAsync(MethodContext context)
    {
        await Task.Yield();
        var logs = (List<string>)context.Arguments[0];
        if (!context.Datas.Contains("retriedOnce"))
        {
            context.Datas["retriedOnce"] = true;
            context.RetryCount = 1;
            logs.Add("Mo2:RetryAsync");
        }
        else
        {
            context.RetryCount = 0;
            logs.Add($"Mo2:SecondExAsync:Handled={context.ExceptionHandled}:RetNull={context.ReturnValue == null}");
        }
    }
}
