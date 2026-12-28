using Issues.Attributes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues;

public class RetryContextReset
{
    [_RetryReset_Sync]
    public int SyncRetryOnExceptionThenSucceed(List<string> logs)
    {
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            throw new InvalidOperationException("sync-fail-1");
        }
        return 321;
    }

    [_RetryReset_Async]
    public async Task<int> AsyncRetryOnExceptionThenSucceed(List<string> logs)
    {
        await Task.Yield();
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            throw new InvalidOperationException("async-fail-1");
        }
        return 321;
    }

    [_RetryReset_Sync]
    public async Task<int> AsyncSyncHooksRetryOnExceptionThenSucceed(List<string> logs)
    {
        await Task.Yield();
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            throw new InvalidOperationException("async-sync-hook-fail-1");
        }
        return 321;
    }

    [_RetryReset_RetryOnSuccessSync]
    public int SyncRetryOnSuccessThenThrow(List<string> logs)
    {
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            return 100;
        }
        throw new InvalidOperationException("sync-fail-2");
    }

    [_RetryReset_RetryOnSuccessAsync]
    public async Task<int> AsyncRetryOnSuccessThenThrow(List<string> logs)
    {
        await Task.Yield();
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            return 100;
        }
        throw new InvalidOperationException("async-fail-2");
    }

    [_RetryReset_HandleFirstSync]
    [_RetryReset_ForceRetryOnceSync]
    public int SyncMultiAspectHandledThenRetryThrow(List<string> logs)
    {
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        throw new InvalidOperationException($"sync-multi-{attempt}");
    }

    [_RetryReset_HandleFirstAsync]
    [_RetryReset_ForceRetryOnceAsync]
    public async Task<int> AsyncMultiAspectHandledThenRetryThrow(List<string> logs)
    {
        await Task.Yield();
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        throw new InvalidOperationException($"async-multi-{attempt}");
    }
}

public class RetryContextResetCtor
{
    [_RetryReset_Sync]
    public RetryContextResetCtor(List<string> logs)
    {
        var attempt = logs.FindAll(x => x == "Try").Count + 1;
        logs.Add("Try");
        if (attempt == 1)
        {
            throw new InvalidOperationException("ctor-fail-1");
        }
    }
}
