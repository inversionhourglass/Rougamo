using Issues.Attributes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues;

public class Issue114
{
    [_114_AsyncLog]
    public async Task ThrowTaskAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-task");
    }

    [_114_AsyncLog]
    public async Task<string> ThrowGenericTaskAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-task-t");
    }

    [_114_AsyncLog]
    public async ValueTask ThrowValueTaskAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-vt");
    }

    [_114_AsyncLog]
    public async ValueTask<int> ThrowGenericValueTaskAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-vt-t");
    }

    [_114_AsyncLog]
    public Task WrapperSyncThrow(List<string> logs)
    {
        logs.Add("Wrapper");
        throw new InvalidOperationException("boom-wrapper");
    }

    [_114_SyncExAsyncExit]
    public async Task SyncExAsyncExitThrow(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-sync-ex");
    }

    [_114_AsyncExSyncExit]
    public async Task AsyncExSyncExitThrow(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-async-ex");
    }

    [_114_OnlyEntryExitAsync]
    public async Task OnlyEntryExitThrow(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("boom-exit-only");
    }

    [_114_HandleAndAsyncExit]
    public async Task HandledTaskWithAsyncExit(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled-void");
    }

    [_114_HandleAndAsyncExit(Replacement = "recovered")]
    public async Task<string> HandledGenericTaskWithAsyncExit(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled-str");
    }

    [_114_HandleAndAsyncExit(Replacement = 42)]
    public async ValueTask<int> HandledValueTaskWithAsyncExit(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        throw new InvalidOperationException("handled-int");
    }

    [_114_RetryAsync]
    public async Task<int> RetryThenSucceed(List<string> logs)
    {
        await Task.Yield();
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            throw new InvalidOperationException("first-fail");
        }
        return 100;
    }

    [_114_RetryAsync]
    public async Task<int> RetryExhaustedThrowsLast(List<string> logs)
    {
        await Task.Yield();
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        throw new InvalidOperationException($"fail-{attempt}");
    }

    [_114_AsyncLog]
    public async IAsyncEnumerable<int> AsyncEnumerableThrow(List<string> logs)
    {
        logs.Add("IterStart");
        await Task.Yield();
        yield return 1;
        throw new InvalidOperationException("boom-iter");
    }

    [_114_AsyncLog]
    public async IAsyncEnumerable<int> AsyncEnumerableThrowWithAsyncDispose(List<string> logs)
    {
        try
        {
            logs.Add("IterStart");
            await Task.Yield();
            yield return 1;
            throw new InvalidOperationException("boom-iter-dispose");
        }
        finally
        {
            await Task.Yield();
            logs.Add("IterFinally");
        }
    }

    [_114_AsyncLog]
    public async IAsyncEnumerator<int> AsyncEnumeratorThrowWithAsyncDispose(List<string> logs)
    {
        try
        {
            logs.Add("EnumStart");
            await Task.Yield();
            yield return 10;
            throw new InvalidOperationException("boom-enum-dispose");
        }
        finally
        {
            await Task.Yield();
            logs.Add("EnumFinally");
        }
    }

    [_114_AsyncLog]
    public async IAsyncEnumerable<int> AsyncEnumerableFailThenSucceed(List<string> logs, int[] state)
    {
        var round = ++state[0];
        logs.Add($"IterStart:{round}");
        await Task.Yield();
        yield return 1;
        if (round == 1)
        {
            throw new InvalidOperationException("boom-round-1");
        }
        await Task.Yield();
        yield return 2;
    }
}
