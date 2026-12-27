using Issues.Attributes;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Issues;

public class Issue113
{
    #region 4 standard return types (sync-completed & suspending)

    [_113_AsyncHooks]
    public async Task TaskCompleted(List<string> logs)
    {
        logs.Add("Body");
    }

    [_113_AsyncHooks]
    public async Task TaskYield(List<string> logs)
    {
        logs.Add("BeforeYield");
        await Task.Yield();
        await Task.Delay(1);
        logs.Add("AfterYield");
    }

    [_113_AsyncHooks]
    public async Task<int> TaskResultCompleted(List<string> logs)
    {
        logs.Add("Body");
        return 42;
    }

    [_113_AsyncHooks]
    public async Task<string> TaskResultYield(List<string> logs)
    {
        logs.Add("BeforeYield");
        await Task.Yield();
        await Task.Delay(1);
        logs.Add("AfterYield");
        return "ok";
    }

    [_113_AsyncHooks]
    public async ValueTask ValueTaskCompleted(List<string> logs)
    {
        logs.Add("Body");
    }

    [_113_AsyncHooks]
    public async ValueTask ValueTaskYield(List<string> logs)
    {
        logs.Add("BeforeYield");
        await Task.Yield();
        logs.Add("AfterYield");
    }

    [_113_AsyncHooks]
    public async ValueTask<int> ValueTaskResultCompleted(List<string> logs)
    {
        logs.Add("Body");
        return 7;
    }

    [_113_AsyncHooks]
    public async ValueTask<string> ValueTaskResultYield(List<string> logs)
    {
        logs.Add("BeforeYield");
        await Task.Yield();
        logs.Add("AfterYield");
        return "vt-ok";
    }

    #endregion

    #region Non-async Task / ValueTask wrappers (upgrade candidates)

    [_113_AsyncHooks]
    public Task WrapperTaskCompleted(List<string> logs)
    {
        logs.Add("Wrapper");
        return Task.CompletedTask;
    }

    [_113_AsyncHooks]
    public Task WrapperTaskPending(List<string> logs)
    {
        logs.Add("Wrapper");
        return Task.Delay(1);
    }

    [_113_AsyncHooks]
    public Task WrapperTaskSyncThrow(List<string> logs)
    {
        logs.Add("WrapperThrow");
        throw new InvalidOperationException("sync throw");
    }

    [_113_AsyncHooks]
    public Task<int> WrapperTaskResult(List<string> logs)
    {
        logs.Add("Wrapper");
        return Task.FromResult(123);
    }

    [_113_AsyncHooks]
    public ValueTask WrapperValueTask(List<string> logs)
    {
        logs.Add("Wrapper");
        return default;
    }

    [_113_AsyncHooks]
    public ValueTask<string> WrapperValueTaskResult(List<string> logs)
    {
        logs.Add("Wrapper");
        return new ValueTask<string>("vt-wrap");
    }

    [_113_AsyncHooks]
    [MethodImpl(MethodImplOptions.Synchronized)]
    public Task SynchronizedTask(List<string> logs)
    {
        logs.Add("SyncBody");
        return Task.CompletedTask;
    }

    #endregion

    #region Hook combinations & features

    [_113_SyncHooks]
    public async Task<int> SyncHooksSuccess(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        return 10;
    }

    [_113_SyncHooks]
    public async Task SyncHooksThrow(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom");
    }

    [_113_SyncExAsyncExit]
    public async Task SyncExAsyncExitThrow(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom");
    }

    [_113_AsyncExSyncExit]
    public async Task AsyncExSyncExitThrow(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom");
    }

    [_113_Order1]
    [_113_Order2]
    public async Task MultiMoOrder(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_113_EntryReplace(Replacement = "replaced")]
    public async Task<string> EntryReplaceAsyncExit(List<string> logs)
    {
        logs.Add("ShouldNotRun");
        await Task.Yield();
        return "origin";
    }

    [_113_EntryReplaceSyncExit(Replacement = 88)]
    public async ValueTask<int> EntryReplaceSyncExit(List<string> logs)
    {
        logs.Add("ShouldNotRun");
        await Task.Yield();
        return 1;
    }

    [_113_EntryReplace]
    public async Task EntryReplaceVoidTask(List<string> logs)
    {
        logs.Add("ShouldNotRun");
        await Task.Yield();
    }

    [_113_SuccessReplace(Replacement = "new-value")]
    public async Task<string> SuccessReplace(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        return "old-value";
    }

    [_113_ExceptionHandle]
    public async Task ExceptionHandleVoidTask(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled");
    }

    [_113_ExceptionHandle(Replacement = "fallback")]
    public async Task<string> ExceptionHandleTaskResult(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled");
    }

    [_113_ExceptionHandle(Replacement = 999)]
    public async ValueTask<int> ExceptionHandleValueTaskResult(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled");
    }

    [_113_SyncExceptionHandle(Replacement = 555)]
    public async Task<int> SyncExceptionHandleTaskResult(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled");
    }

    [_113_AsyncRetry]
    public async Task<int> RetryOnException(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Try");
        if (logs.FindAll(x => x == "Try").Count < 2)
        {
            throw new InvalidOperationException("retry me");
        }
        return 321;
    }

    [_113_AsyncRetry]
    public async Task RetryOnSuccess(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Try");
    }

    [_113_RewriteArgs]
    public async Task<(string, int)> RewriteArgs(List<string> logs, string text, int number)
    {
        await Task.Yield();
        return (text, number);
    }

    [_113_Pooled]
    public async Task PooledNormal(List<object> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_113_Pooled]
    public async Task PooledThrow(List<object> logs)
    {
        await Task.Yield();
        throw new InvalidOperationException("pooled");
    }

    [_113_Singleton]
    public async Task SingletonNormal(List<object> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_113_Transient]
    public async Task TransientNormal(List<object> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    #endregion

    #region Same-assembly compatibility (async void / IAsyncEnumerable)

    [_113_SyncHooks]
    public async void AsyncVoidCompat(List<string> logs, TaskCompletionSource<bool> tcs)
    {
        await Task.Yield();
        logs.Add("AsyncVoidBody");
        tcs.TrySetResult(true);
    }

    [_113_AsyncHooks]
    public async IAsyncEnumerable<int> AsyncEnumerableCompat(List<string> logs)
    {
        logs.Add("BeforeYield");
        await Task.Yield();
        yield return 1;
        yield return 2;
    }

    #endregion
}

public struct Issue113Struct
{
    public int Value { get; set; }

    [_113_RecordTarget]
    public async Task<int> ComputeAsync(List<object> logs, int add)
    {
        await Task.Yield();
        return Value + add;
    }

    [_113_StructRetry]
    public async ValueTask<int> RetryComputeAsync(List<object> logs, int add)
    {
        await Task.Yield();
        if (logs.FindAll(x => x is string s && s == "Try").Count == 0)
        {
            logs.Add("Try");
            throw new InvalidOperationException("retry struct");
        }
        return Value + add;
    }
}

public struct Issue113GenericStruct<T>
{
    public T Value { get; set; }

    [_113_RecordTarget]
    public async ValueTask<T> GetAsync(List<object> logs)
    {
        await Task.Yield();
        return Value;
    }
}

public class Issue113Generic<TClass>
{
    [_113_AsyncHooks]
    public async Task<TMethod> EchoTaskAsync<TMethod>(List<string> logs, TMethod value)
    {
        await Task.Yield();
        return value;
    }

    [_113_AsyncHooks]
    public async ValueTask<TMethod> EchoValueTaskAsync<TMethod>(List<string> logs, TMethod value)
    {
        await Task.Yield();
        return value;
    }

    [_113_AsyncHooks]
    public async Task<List<TMethod>> WrapListAsync<TMethod>(List<string> logs, TClass first, TMethod second)
    {
        await Task.Yield();
        return [second];
    }

    [_113_SuccessReplace]
    public async Task<TMethod> ReplaceAsync<TMethod>(List<string> logs, TMethod value)
    {
        await Task.Yield();
        return value;
    }

    [_113_ExceptionHandle]
    public async Task<TMethod> HandleAsync<TMethod>(List<string> logs)
    {
        await Task.Yield();
        throw new InvalidOperationException("generic handle");
    }

    [_113_SuccessReplace(Replacement = "replaced-generic")]
    public async Task<string> ReplaceStringAsync(List<string> logs, string value)
    {
        await Task.Yield();
        return value;
    }

    [_113_ExceptionHandle(Replacement = 777)]
    public async Task<int> HandleIntAsync(List<string> logs)
    {
        await Task.Yield();
        throw new InvalidOperationException("generic handle int");
    }
}
