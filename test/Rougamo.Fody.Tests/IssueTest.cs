using Issues;
using Issues.Attributes;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Rougamo.Fody.Tests;

public class IssueTest
{
    private static readonly WeavedAssembly Assembly;

    static IssueTest()
    {
        Assembly = new("Issues");
    }

    [Fact]
    public async Task Issue8Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue8));

        await (Task)instance.Command();

        instance.Command1();

        instance.Execute();

        await Task.Delay(1000);
    }

    [Fact]
    public async Task Issue9Test()
    {
        var instance = Assembly.GetStaticInstance(nameof(Issue9));

        await Issue9.ManualTestAsync();
        await (Task)instance.WeaveTestAsync();

        Assert.Equal(Issue9.Nodestrings, (List<string>)instance.Nodestrings);
    }

    [Fact]
    public async Task Issue16Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue16));

        var items = new List<string>();
        await (Task)instance.TestAsync(items);

        var expected = new[] { Issue16.Flag1, Issue16.Flag1, Issue16.Flag2, Issue16.Flag2 };
        Array.Sort(expected);
        items.Sort();
        Assert.Equal(expected, items);
    }

    [Fact]
    public async Task Issue20Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue20));
        var expected = new[] { "OnEntry-1", "OnEntry-2", "OnExit-2", "OnExit-1" };

        var items = new List<string>();
        await (Task)instance.M(items);
        Assert.Equal(expected, items);
    }

    [Fact]
    public async Task Issue25Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue25));

        instance.GenericMethod<System.IO.MemoryStream>();
        await (Task)instance.AsyncGenericMethod<System.IO.MemoryStream>();
    }

    [Fact]
    public async Task Issue27Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue27));

        instance.Get<object>();
        await (Task<object>)instance.GetAsync<object>();
    }

#if !DEBUG
    // This issue only appears in release mode
    [Fact]
    public async Task Issue29Test()
    {
        var instancee = Assembly.GetInstance(nameof(Issue29));

        await (Task)instancee.Test(null);
    }
#endif

    [Fact]
    public async Task Issue30Test()
    {
        var sInstance = Assembly.GetStaticInstance(nameof(Issue30));

        var v = await (Task<string>)sInstance.Test(" 123");
        Assert.Equal("123", v);
    }

    [Fact]
    public void Issue40Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue40), false);
        var sInstance = Assembly.GetStaticInstance(nameof(Issue40), false);

        var instanceValue = (int)instance.Instance();
        var staticValue = (int)sInstance.Static();

        Assert.Equal(_40_Attribute.ReplacedValue, instanceValue);
        Assert.Equal(Issue40.Static(), staticValue);
    }

    [Fact]
    public async Task Issue51Test()
    {
        var sInstance = Assembly.GetStaticInstance(nameof(Issue51), false);

        await (Task)sInstance.TestAsync();
    }

    [Fact]
    public async Task Issue60Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue60), false);

        var items = new List<string>();
        await (ValueTask)instance.Async(items);
        Assert.Equal(_60_Attribute.SUCCEED, items);

        items.Clear();
        await Assert.ThrowsAsync<Exception>(async () => await (ValueTask)instance.AsyncException(items));
        Assert.Equal(_60_Attribute.FAILED, items);
    }

    [Fact]
    public void Issue61Test()
    {
        object instance = Assembly.GetInstance(nameof(Issue61), false);

        Issue61.In mReadOnlySpanIn = Assembly.GetMethodDelegate<Issue61.In>(instance, nameof(Issue61.ReadOnlySpanIn));
        Issue61.Out mReadOnlySpanOut = Assembly.GetMethodDelegate<Issue61.Out>(instance, nameof(Issue61.ReadOnlySpanOut));

        var pIn = new ReadOnlySpan<char>("abc".ToCharArray());
        var pOut = "xyz";
        var str = mReadOnlySpanIn(pIn);
        var span = mReadOnlySpanOut(pOut);
        Assert.Equal(pIn.ToString(), str);
        Assert.Equal(pOut, span.ToString());
    }

    [Fact]
    public async void Issue63Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue63));
        var sInstance = Assembly.GetStaticInstance(nameof(Issue63));

        var iIn = 1;
        var iOut = instance.WillBeReplaced(iIn);
        Assert.NotEqual(iIn, iOut);

        var fIn = 1f;
        var fOut = await (ValueTask<float>)instance.WontBeReplaced(fIn);
        Assert.Equal(fIn, fOut);

        var sIn = string.Empty;
        var sOut = sInstance.WillBeReplaced(sIn);
        Assert.NotEqual(sIn, sOut);
    }

    [Fact]
    public void Issue66Test()
    {
        var instance = Assembly.GetInstance("Issue66`2", false, t => t.MakeGenericType(typeof(int), typeof(int)));
        instance.M();
    }

    [Fact]
    public void Issue72Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue72));
        var logs = new List<string>();
        instance.Plus(logs, 1, 2);

        Assert.Equal(["OnEntry"], logs);
    }

    [Fact]
    public async Task Issue73Test()
    {
        var instance = Assembly.GetInstance("Issue73", false, t =>
        {
            var nt = t.GetNestedTypes().Single(x => x.Name == "Cls`1");
            return nt.MakeGenericType(typeof(int));
        });

        await (Task)instance.MAsync();
    }

    [Fact]
    public void Issue79Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue79));

        instance.M();
    }

    [Fact]
    public void Issue80Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue80));

        instance.M();
    }

    [Fact]
    public void Issue81Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue81));

        instance.M();
    }

    [Fact]
    public void Issue83Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue83));

        Assert.Throws<Exception>(() => instance.M());
    }

    [Fact]
    public void Issue86Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue86));

        instance.M();
    }

    [Fact]
    public void Issue97Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue97));

        var orders = new List<double>();
        instance.M(orders);

        Assert.Equal(2, orders.Count);
        Assert.Equal([1.0, 2.0], orders);
    }

    [Fact]
    public void Issue106Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue106));
        instance.Test();
    }

    [Fact]
    public void Issue107Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue107));
        instance.Test();
    }

    [Fact]
    public void Issue108Test()
    {
        var instance = Assembly.GetInstance("Issue108`1", false, t => t.MakeGenericType(typeof(string)));
        instance.CatchAndGetStackTrace(108, "mono-stacktrace");
    }

    [Fact]
    public async Task Issue110Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue110));
        var logs = new List<string>();

        var enumerator = (IEnumerator)instance.Enumerator(logs);
        while (enumerator.MoveNext()) ;
        Assert.Equal(["Enumerator OnEntry", "Enumerator OnSuccess", "Enumerator OnExit"], logs);
        logs.Clear();

        var genericEnumerator = (IEnumerator<int>)instance.GenericEnumerator(logs);
        while (genericEnumerator.MoveNext()) ;
        Assert.Equal(["GenericEnumerator OnEntry", "GenericEnumerator OnSuccess", "GenericEnumerator OnExit"], logs);
        logs.Clear();

        var genericEnumerator1 = (IEnumerator<Guid>)instance.GenericEnumerator<Guid>(logs);
        while (genericEnumerator1.MoveNext()) ;
        Assert.Equal(["GenericEnumerator`1 OnEntry", "GenericEnumerator`1 OnSuccess", "GenericEnumerator`1 OnExit"], logs);
        logs.Clear();

        var enumerable = (IEnumerable)instance.Enumerable(logs);
        foreach (var item in enumerable) ;
        Assert.Equal(["Enumerable OnEntry", "Enumerable OnSuccess", "Enumerable OnExit"], logs);
        logs.Clear();

        var genericEnumerable = (IEnumerable<int>)instance.GenericEnumerable(logs);
        foreach (var item in genericEnumerable) ;
        Assert.Equal(["GenericEnumerable OnEntry", "GenericEnumerable OnSuccess", "GenericEnumerable OnExit"], logs);
        logs.Clear();

        var genericEnumerable1 = (IEnumerable<string>)instance.GenericEnumerable<string>(logs);
        foreach (var item in genericEnumerable1) ;
        Assert.Equal(["GenericEnumerable`1 OnEntry", "GenericEnumerable`1 OnSuccess", "GenericEnumerable`1 OnExit"], logs);
        logs.Clear();

        var asyncEnumerator = (IAsyncEnumerator<int>)instance.EnumeratorAsync(logs);
        while (await asyncEnumerator.MoveNextAsync()) ;
        Assert.Equal(["EnumeratorAsync OnEntry", "EnumeratorAsync OnSuccess", "EnumeratorAsync OnExit"], logs);
        logs.Clear();

        var asyncEnumerator1 = (IAsyncEnumerator<decimal>)instance.EnumeratorAsync<decimal>(logs);
        while (await asyncEnumerator1.MoveNextAsync()) ;
        Assert.Equal(["EnumeratorAsync`1 OnEntry", "EnumeratorAsync`1 OnSuccess", "EnumeratorAsync`1 OnExit"], logs);
        logs.Clear();

        var asyncEnumerable = (IAsyncEnumerable<int>)instance.EnumerableAsync(logs);
        await foreach (var item in asyncEnumerable) ;
        Assert.Equal(["EnumerableAsync OnEntry", "EnumerableAsync OnSuccess", "EnumerableAsync OnExit"], logs);
        logs.Clear();

        var asyncEnumerable1 = (IAsyncEnumerable<DateTime>)instance.EnumerableAsync<DateTime>(logs);
        await foreach (var item in asyncEnumerable1) ;
        Assert.Equal(["EnumerableAsync`1 OnEntry", "EnumerableAsync`1 OnSuccess", "EnumerableAsync`1 OnExit"], logs);
        logs.Clear();
    }

    [Fact]
    public async Task Issue110EdgeCasesTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue110));
        var logs = new List<string>();

        // 1. Dispose before MoveNext should not throw NullReferenceException
        var unstartedNonGeneric = (IDisposable)instance.Enumerator(logs);
        unstartedNonGeneric.Dispose();
        var unstartedGeneric = (IEnumerator<int>)instance.GenericEnumerator(logs);
        unstartedGeneric.Dispose();
        var unstartedAsync = (IAsyncEnumerator<int>)instance.EnumeratorAsync(logs);
        await unstartedAsync.DisposeAsync();
        Assert.Empty(logs);

        // 2. OnEntry throwing inside iterator MoveNext should propagate original exception, not NRE from Dispose
        var entryThrowNonGeneric = (IEnumerator)instance.EnumeratorEntryThrow();
        var ex1 = Assert.Throws<InvalidOperationException>(() => entryThrowNonGeneric.MoveNext());
        Assert.Equal("entry-boom", ex1.Message);

        var entryThrowGeneric = (IEnumerator<int>)instance.GenericEnumeratorEntryThrow();
        var ex2 = Assert.Throws<InvalidOperationException>(() => entryThrowGeneric.MoveNext());
        Assert.Equal("entry-boom", ex2.Message);

        // 3. Iterator / AsyncIterator with parameter named "current"
        var values = new List<int>();
        var curEnum = (IEnumerator)instance.EnumeratorWithCurrentParam(logs, 10);
        while (curEnum.MoveNext()) values.Add((int)curEnum.Current!);
        Assert.Equal([10, 11], values);
        Assert.Equal(["EnumeratorWithCurrentParam OnEntry", "EnumeratorWithCurrentParam OnSuccess", "EnumeratorWithCurrentParam OnExit"], logs);
        logs.Clear();
        values.Clear();

        foreach (var v in (IEnumerable<int>)instance.EnumerableWithCurrentParam(logs, 20)) values.Add(v);
        Assert.Equal([20, 21], values);
        Assert.Equal(["EnumerableWithCurrentParam OnEntry", "EnumerableWithCurrentParam OnSuccess", "EnumerableWithCurrentParam OnExit"], logs);
        logs.Clear();
        values.Clear();

        var curAsyncEnum = (IAsyncEnumerator<int>)instance.AsyncEnumeratorWithCurrentParam(logs, 30);
        while (await curAsyncEnum.MoveNextAsync()) values.Add(curAsyncEnum.Current);
        Assert.Equal([30, 31], values);
        Assert.Equal(["AsyncEnumeratorWithCurrentParam OnEntry", "AsyncEnumeratorWithCurrentParam OnSuccess", "AsyncEnumeratorWithCurrentParam OnExit"], logs);
        logs.Clear();
        values.Clear();

        await foreach (var v in (IAsyncEnumerable<int>)instance.AsyncEnumerableWithCurrentParam(logs, 40)) values.Add(v);
        Assert.Equal([40, 41], values);
        Assert.Equal(["AsyncEnumerableWithCurrentParam OnEntry", "AsyncEnumerableWithCurrentParam OnSuccess", "AsyncEnumerableWithCurrentParam OnExit"], logs);
        logs.Clear();
        values.Clear();

        // 4. Async iterator RecordingIteratorReturns (enabled by default in DEBUG)
#if DEBUG
        var captured = new List<object>();
        var recAsyncEnum = (IAsyncEnumerator<int>)instance.AsyncEnumeratorRecordReturn(captured);
        while (await recAsyncEnum.MoveNextAsync()) ;
        Assert.Single(captured);
        Assert.Equal([1, 2, 3], (int[])captured[0]);
        captured.Clear();

        await foreach (var _ in (IAsyncEnumerable<int>)instance.AsyncEnumerableRecordReturn(captured)) ;
        Assert.Single(captured);
        Assert.Equal([1, 2, 3], (int[])captured[0]);
#endif

        // 5. Async iterator early break / DisposeAsync runs inner finally and returns pooled Mo
        var pooledInstances = new List<object>();
        await foreach (var v in (IAsyncEnumerable<int>)instance.AsyncEnumerableEarlyDispose(pooledInstances, logs))
        {
            values.Add(v);
            break;
        }
        Assert.Equal([1], values);
        Assert.Equal(["Yield1", "Finally"], logs);
        logs.Clear();
        values.Clear();

        // Second call reuses the pooled Mo instance returned during early dispose
        var earlyEnumerator = (IAsyncEnumerator<int>)instance.AsyncEnumeratorEarlyDispose(pooledInstances, logs);
        Assert.True(await earlyEnumerator.MoveNextAsync());
        Assert.Equal(1, earlyEnumerator.Current);
        await earlyEnumerator.DisposeAsync();
        Assert.Equal(["Yield1", "Finally"], logs);
        Assert.Equal(2, pooledInstances.Count);
        Assert.Same(pooledInstances[0], pooledInstances[1]);
    }

    [Fact]
    public async Task Issue111Test()
    {
        var instance = Assembly.GetInstance(nameof(Issue111));
        var logs = new List<string>();

        // 1. NoAwaiterTask (UniTaskVoid style) sync fallback
        instance.NoAwaiterAsync(logs);
        Assert.Equal(["OnEntry", "OnSuccess", "OnExit"], logs);
        logs.Clear();

        var tcs = new TaskCompletionSource<bool>();
        instance.NoAwaiterSuspendAsync(logs, tcs);
        await tcs.Task;
        Assert.Contains("OnEntry", logs);
        Assert.Contains("BeforeYield", logs);
        Assert.Contains("AfterYield", logs);
        logs.Clear();

        // 2. SimUniTask / SimUniTask<T> (ICriticalNotifyCompletion + AwaitUnsafeOnCompleted)
        await (Task)instance.UniTaskVoidReturnAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
        logs.Clear();

        var uniVal = await (Task<int>)instance.UniTaskValueReturnAsync(logs).AsTask();
        Assert.Equal(42, uniVal);
        Assert.Equal(["OnEntry:True:Int32", "Body", "OnSuccess:42", "OnExit"], logs);
        logs.Clear();

        var genericUniVal = await (Task<int>)instance.GenericUniTaskValueAsync(logs, 99).AsTask();
        Assert.Equal(99, genericUniVal);
        Assert.Equal(["OnEntry:True:Int32", "Body", "OnSuccess:99", "OnExit"], logs);
        logs.Clear();

        var uniWrap = await (Task<string>)instance.UniTaskWrapperAsync(logs).AsTask();
        Assert.Equal("wrapped", uniWrap);
        Assert.Equal(["OnEntry:True:String", "Wrapper", "OnSuccess:wrapped", "OnExit"], logs);
        logs.Clear();

        var uniEx = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.UniTaskThrowAsync(logs).AsTask());
        Assert.Equal("unitask-boom", uniEx.Message);
        Assert.Equal(["OnEntry:False:Void", "OnException:unitask-boom", "OnExit"], logs);
        logs.Clear();

        // 3. SimUnityAwaitable / SimUnityAwaitable<T> (INotifyCompletion-only Awaiter -> AwaitOnCompleted)
        await (Task)instance.UnityAwaitableVoidAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
        logs.Clear();

        var unityVal = await (Task<string>)instance.UnityAwaitableValueAsync(logs).AsTask();
        Assert.Equal("unity-ok", unityVal);
        Assert.Equal(["OnEntry:True:String", "Body", "OnSuccess:unity-ok", "OnExit"], logs);
        logs.Clear();

        // 4. Builder with only AwaitOnCompleted
        await (Task)instance.OnlyAwaitOnCompletedAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
        logs.Clear();

        // 5. Overloaded GetAwaiter() + GetAwaiter(bool) and generic overload GetAwaiter<T>() / GetResult<T>()
        await (Task)instance.OverloadedGetAwaiterAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
        logs.Clear();

        await (Task)instance.GenericOverloadGetAwaiterAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
        logs.Clear();

        // 6. Inherited GetAwaiter() and inherited GetResult()
        await (Task)instance.DerivedAwaitableAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
        logs.Clear();

        // 7. C# 10 method-level [AsyncMethodBuilder]
#if NET6_0_OR_GREATER
        await (Task)instance.MethodLevelBuilderAsync(logs).AsTask();
        Assert.Equal(["OnEntry:False:Void", "Body", "OnSuccess:", "OnExit"], logs);
#endif
    }

#if NET11_0_OR_GREATER
    // Issue #113 针对 .NET 11 runtime-async 原生织入进行端到端验证。
    [Fact]
    public async Task Issue113StandardReturnTypesTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue113));
        var logs = new List<string>();

        await (Task)instance.TaskCompleted(logs);
        Assert.Equal(["OnEntryAsync", "Body", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        await (Task)instance.TaskYield(logs);
        Assert.Equal(["OnEntryAsync", "BeforeYield", "AfterYield", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        var taskInt = await (Task<int>)instance.TaskResultCompleted(logs);
        Assert.Equal(42, taskInt);
        Assert.Equal(["OnEntryAsync", "Body", "OnSuccessAsync:42", "OnExitAsync"], logs);
        logs.Clear();

        var taskStr = await (Task<string>)instance.TaskResultYield(logs);
        Assert.Equal("ok", taskStr);
        Assert.Equal(["OnEntryAsync", "BeforeYield", "AfterYield", "OnSuccessAsync:ok", "OnExitAsync"], logs);
        logs.Clear();

        await (ValueTask)instance.ValueTaskCompleted(logs);
        Assert.Equal(["OnEntryAsync", "Body", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        await (ValueTask)instance.ValueTaskYield(logs);
        Assert.Equal(["OnEntryAsync", "BeforeYield", "AfterYield", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        var vtInt = await (ValueTask<int>)instance.ValueTaskResultCompleted(logs);
        Assert.Equal(7, vtInt);
        Assert.Equal(["OnEntryAsync", "Body", "OnSuccessAsync:7", "OnExitAsync"], logs);
        logs.Clear();

        var vtStr = await (ValueTask<string>)instance.ValueTaskResultYield(logs);
        Assert.Equal("vt-ok", vtStr);
        Assert.Equal(["OnEntryAsync", "BeforeYield", "AfterYield", "OnSuccessAsync:vt-ok", "OnExitAsync"], logs);
    }

    [Fact]
    public async Task Issue113WrapperAndFallbackTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue113));
        var logs = new List<string>();

        await (Task)instance.WrapperTaskCompleted(logs);
        Assert.Equal(["OnEntryAsync", "Wrapper", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        await (Task)instance.WrapperTaskPending(logs);
        Assert.Equal(["OnEntryAsync", "Wrapper", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.WrapperTaskSyncThrow(logs));
        Assert.Equal(["OnEntryAsync", "WrapperThrow", "OnExceptionAsync:InvalidOperationException", "OnExitAsync"], logs);
        logs.Clear();

        var wrapInt = await (Task<int>)instance.WrapperTaskResult(logs);
        Assert.Equal(123, wrapInt);
        Assert.Equal(["OnEntryAsync", "Wrapper", "OnSuccessAsync:123", "OnExitAsync"], logs);
        logs.Clear();

        await (ValueTask)instance.WrapperValueTask(logs);
        Assert.Equal(["OnEntryAsync", "Wrapper", "OnSuccessAsync:", "OnExitAsync"], logs);
        logs.Clear();

        var wrapVtStr = await (ValueTask<string>)instance.WrapperValueTaskResult(logs);
        Assert.Equal("vt-wrap", wrapVtStr);
        Assert.Equal(["OnEntryAsync", "Wrapper", "OnSuccessAsync:vt-wrap", "OnExitAsync"], logs);
        logs.Clear();

        await (Task)instance.SynchronizedTask(logs);
        Assert.Equal(["OnEntryAsync", "SyncBody", "OnSuccessAsync:", "OnExitAsync"], logs);
    }

    [Fact]
    public async Task Issue113HookCombinationsTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue113));
        var logs = new List<string>();

        var syncRes = await (Task<int>)instance.SyncHooksSuccess(logs);
        Assert.Equal(10, syncRes);
        Assert.Equal(["OnEntry", "Body", "OnSuccess:10", "OnExit"], logs);
        logs.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.SyncHooksThrow(logs));
        Assert.Equal(["OnEntry", "Body", "OnException:InvalidOperationException", "OnExit"], logs);
        logs.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.SyncExAsyncExitThrow(logs));
        Assert.Equal(["OnEntry", "Body", "OnException", "OnExitAsync"], logs);
        logs.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.AsyncExSyncExitThrow(logs));
        Assert.Equal(["OnEntryAsync", "Body", "OnExceptionAsync", "OnExit"], logs);
        logs.Clear();

        await (Task)instance.MultiMoOrder(logs);
        Assert.Equal(["Entry:1", "Entry:2", "Body", "Success:2", "Success:1", "Exit:2", "Exit:1"], logs);
    }

    [Fact]
    public async Task Issue113ReplaceHandleRetryRewriteTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue113));
        var logs = new List<string>();

        Assert.Equal("replaced", await (Task<string>)instance.EntryReplaceAsyncExit(logs));
        Assert.Equal(["OnEntryAsync", "OnExitAsync"], logs);
        logs.Clear();

        Assert.Equal(88, await (ValueTask<int>)instance.EntryReplaceSyncExit(logs));
        Assert.Equal(["OnEntryAsync", "OnExit"], logs);
        logs.Clear();

        await (Task)instance.EntryReplaceVoidTask(logs);
        Assert.Equal(["OnEntryAsync", "OnExitAsync"], logs);
        logs.Clear();

        Assert.Equal("new-value", await (Task<string>)instance.SuccessReplace(logs));
        Assert.Equal(["Body", "OnSuccessAsync:old-value", "OnExitAsync"], logs);
        logs.Clear();

        await (Task)instance.ExceptionHandleVoidTask(logs);
        Assert.Equal(["Body", "OnExceptionAsync", "OnExitAsync"], logs);
        logs.Clear();

        Assert.Equal("fallback", await (Task<string>)instance.ExceptionHandleTaskResult(logs));
        Assert.Equal(["Body", "OnExceptionAsync", "OnExitAsync"], logs);
        logs.Clear();

        Assert.Equal(999, await (ValueTask<int>)instance.ExceptionHandleValueTaskResult(logs));
        Assert.Equal(["Body", "OnExceptionAsync", "OnExitAsync"], logs);
        logs.Clear();

        Assert.Equal(555, await (Task<int>)instance.SyncExceptionHandleTaskResult(logs));
        Assert.Equal(["Body", "OnException", "OnExit"], logs);
        logs.Clear();

        Assert.Equal(321, await (Task<int>)instance.RetryOnException(logs));
        Assert.Equal(["OnEntryAsync", "Try", "OnExceptionAsync:1", "Try", "OnSuccessAsync:0", "OnExitAsync"], logs);
        logs.Clear();

        await (Task)instance.RetryOnSuccess(logs);
        Assert.Equal(["OnEntryAsync", "Try", "OnSuccessAsync:1", "Try", "OnSuccessAsync:0", "OnExitAsync"], logs);
        logs.Clear();

        var rewritten = await (Task<(string, int)>)instance.RewriteArgs(logs, "origin", 1);
        Assert.Equal(("rewritten", 99), rewritten);
    }

    [Fact]
    public async Task Issue113LifetimeStructGenericAndCompatTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue113));
        var objLogs = new List<object>();

        await (Task)instance.PooledNormal(objLogs);
        await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.PooledThrow(objLogs));
        await (Task)instance.PooledNormal(objLogs);
        Assert.Same(objLogs[0], objLogs[3]);
        Assert.Same(objLogs[0], objLogs[5]);
        objLogs.Clear();

        await (Task)instance.SingletonNormal(objLogs);
        await (Task)instance.SingletonNormal(objLogs);
        Assert.Same(objLogs[0], objLogs[3]);
        objLogs.Clear();

        await (Task)instance.TransientNormal(objLogs);
        await (Task)instance.TransientNormal(objLogs);
        Assert.NotSame(objLogs[0], objLogs[3]);
        objLogs.Clear();

        // Struct & generic struct
        var structInstance = Assembly.GetInstance(nameof(Issue113Struct));
        structInstance.Value = 10;
        Assert.Equal(15, await (Task<int>)structInstance.ComputeAsync(objLogs, 5));
        Assert.Equal(10, ((dynamic)objLogs[0]).Value);
        Assert.Equal("Success:15", objLogs[1]);
        objLogs.Clear();

        Assert.Equal(17, await (ValueTask<int>)structInstance.RetryComputeAsync(objLogs, 7));
        Assert.Equal(10, ((dynamic)objLogs[0]).Value);
        Assert.Equal("Try", objLogs[1]);
        Assert.Equal("OnExceptionAsync", objLogs[2]);
        Assert.Equal("Success:17", objLogs[3]);
        objLogs.Clear();

        var gStructInstance = Assembly.GetInstance("Issue113GenericStruct`1", false, t => t.MakeGenericType(typeof(string)));
        gStructInstance.Value = "hello";
        Assert.Equal("hello", await (ValueTask<string>)gStructInstance.GetAsync(objLogs));
        Assert.Equal("hello", ((dynamic)objLogs[0]).Value);
        Assert.Equal("Success:hello", objLogs[1]);

        // Generic class & generic methods
        var genInstance = Assembly.GetInstance("Issue113Generic`1", false, t => t.MakeGenericType(typeof(string)));
        var logs = new List<string>();
        Assert.Equal(42, await (Task<int>)genInstance.EchoTaskAsync<int>(logs, 42));
        Assert.Equal(["OnEntryAsync", "OnSuccessAsync:42", "OnExitAsync"], logs);
        logs.Clear();

        Assert.Equal(9L, await (ValueTask<long?>)genInstance.EchoValueTaskAsync<long?>(logs, 9L));
        Assert.Equal(["OnEntryAsync", "OnSuccessAsync:9", "OnExitAsync"], logs);
        logs.Clear();

        var listRes = await (Task<List<int>>)genInstance.WrapListAsync<int>(logs, "a", 5);
        Assert.Equal([5], listRes);

        logs.Clear();
        Assert.Null(await (Task<string>)genInstance.ReplaceAsync<string>(logs, "origin"));
        Assert.Equal(["OnSuccessAsync:origin", "OnExitAsync"], logs);

        logs.Clear();
        Assert.Null(await (Task<long?>)genInstance.HandleAsync<long?>(logs));
        Assert.Equal(["OnExceptionAsync", "OnExitAsync"], logs);

        logs.Clear();
        await Assert.ThrowsAsync<NullReferenceException>(() => (Task<int>)genInstance.HandleAsync<int>(logs));

        logs.Clear();
        Assert.Equal("replaced-generic", await (Task<string>)genInstance.ReplaceStringAsync(logs, "origin"));
        Assert.Equal(["OnSuccessAsync:origin", "OnExitAsync"], logs);

        logs.Clear();
        Assert.Equal(777, await (Task<int>)genInstance.HandleIntAsync(logs));
        Assert.Equal(["OnExceptionAsync", "OnExitAsync"], logs);

        // Same-assembly compatibility: async void & IAsyncEnumerable<int>
        logs.Clear();
        var tcs = new TaskCompletionSource<bool>();
        instance.AsyncVoidCompat(logs, tcs);
        await tcs.Task;
        Assert.Contains("OnEntry", logs);
        Assert.Contains("AsyncVoidBody", logs);

        logs.Clear();
        var items = new List<int>();
        await foreach (var item in (IAsyncEnumerable<int>)instance.AsyncEnumerableCompat(logs))
        {
            items.Add(item);
        }
        Assert.Equal([1, 2], items);
#if DEBUG
        Assert.Equal(["OnEntryAsync", "BeforeYield", "OnSuccessAsync:System.Int32[]", "OnExitAsync"], logs);
#else
        Assert.Equal(["OnEntryAsync", "BeforeYield", "OnSuccessAsync:", "OnExitAsync"], logs);
#endif
    }

    [Fact]
    public void Issue113RuntimeAsyncMetadataTest()
    {
        const int MethodImplAsync = 0x2000;
        var issue113Type = Assembly.GetType("Issues.Issue113")!;

        // 1. Native runtime-async method: proxy & $Rougamo_ both have 0x2000, no AsyncStateMachineAttribute, no nested state machine
        var taskYield = issue113Type.GetMethod(nameof(Issue113.TaskYield))!;
        var taskYieldActual = issue113Type.GetMethod($"$Rougamo_{nameof(Issue113.TaskYield)}", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        Assert.NotEqual(0, (int)taskYield.MethodImplementationFlags & MethodImplAsync);
        Assert.NotEqual(0, (int)taskYieldActual.MethodImplementationFlags & MethodImplAsync);
        Assert.Null(taskYield.GetCustomAttributes(typeof(System.Runtime.CompilerServices.AsyncStateMachineAttribute), false).FirstOrDefault());
        Assert.Contains(taskYield.GetCustomAttributes(typeof(System.Diagnostics.StackTraceHiddenAttribute), false), _ => true);

        var nestedStateMachines = issue113Type.GetNestedTypes(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
            .Where(t => typeof(System.Runtime.CompilerServices.IAsyncStateMachine).IsAssignableFrom(t))
            .Select(t => t.Name)
            .ToArray();
        Assert.DoesNotContain(nestedStateMachines, name => name.Contains(nameof(Issue113.TaskYield)));
        Assert.DoesNotContain(nestedStateMachines, name => name.Contains(nameof(Issue113.WrapperTaskCompleted)));

        // 2. Upgraded non-async wrapper method: proxy has 0x2000, $Rougamo_ does NOT have 0x2000
        var wrapper = issue113Type.GetMethod(nameof(Issue113.WrapperTaskCompleted))!;
        var wrapperActual = issue113Type.GetMethod($"$Rougamo_{nameof(Issue113.WrapperTaskCompleted)}", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        Assert.NotEqual(0, (int)wrapper.MethodImplementationFlags & MethodImplAsync);
        Assert.Equal(0, (int)wrapperActual.MethodImplementationFlags & MethodImplAsync);

        // 3. Synchronized non-async Task method: safely fell back, proxy does NOT have 0x2000
        var syncTask = issue113Type.GetMethod(nameof(Issue113.SynchronizedTask))!;
        Assert.Equal(0, (int)syncTask.MethodImplementationFlags & MethodImplAsync);

        // 4. Assembly compiled WITHOUT runtime-async=on keeps AsyncStateMachineAttribute on async methods
        var patternAsm = new WeavedAssembly("PatternUsage");
        var clsType = patternAsm.GetType("PatternUsage.ClsAB")!;
        var legacyAsync = clsType.GetMethod("PublicSingleGenericAsync");
        if (legacyAsync != null)
        {
            Assert.Equal(0, (int)legacyAsync.MethodImplementationFlags & MethodImplAsync);
            Assert.NotNull(legacyAsync.GetCustomAttributes(typeof(System.Runtime.CompilerServices.AsyncStateMachineAttribute), false).FirstOrDefault());
        }
    }
#endif

    [Fact]
    public async Task Issue114AsyncUnhandledExceptionNotSwallowedTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue114));
        var logs = new List<string>();

        var ex1 = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.ThrowTaskAsync(logs));
        Assert.Equal("boom-task", ex1.Message);
        Assert.Equal(["OnEntryAsync", "Body", "OnExceptionAsync:boom-task", "OnExitAsync"], logs);
        logs.Clear();

        var ex2 = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task<string>)instance.ThrowGenericTaskAsync(logs));
        Assert.Equal("boom-task-t", ex2.Message);
        Assert.Equal(["OnEntryAsync", "Body", "OnExceptionAsync:boom-task-t", "OnExitAsync"], logs);
        logs.Clear();

        var ex3 = await Assert.ThrowsAsync<InvalidOperationException>(() => ((ValueTask)instance.ThrowValueTaskAsync(logs)).AsTask());
        Assert.Equal("boom-vt", ex3.Message);
        Assert.Equal(["OnEntryAsync", "Body", "OnExceptionAsync:boom-vt", "OnExitAsync"], logs);
        logs.Clear();

        var ex4 = await Assert.ThrowsAsync<InvalidOperationException>(() => ((ValueTask<int>)instance.ThrowGenericValueTaskAsync(logs)).AsTask());
        Assert.Equal("boom-vt-t", ex4.Message);
        Assert.Equal(["OnEntryAsync", "Body", "OnExceptionAsync:boom-vt-t", "OnExitAsync"], logs);
        logs.Clear();

        var ex5 = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.WrapperSyncThrow(logs));
        Assert.Equal("boom-wrapper", ex5.Message);
        Assert.Equal(["OnEntryAsync", "Wrapper", "OnExceptionAsync:boom-wrapper", "OnExitAsync"], logs);
        logs.Clear();

        var ex6 = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.SyncExAsyncExitThrow(logs));
        Assert.Equal("boom-sync-ex", ex6.Message);
        Assert.Equal(["OnEntry", "Body", "OnException:boom-sync-ex", "OnExitAsync"], logs);
        logs.Clear();

        var ex7 = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.AsyncExSyncExitThrow(logs));
        Assert.Equal("boom-async-ex", ex7.Message);
        Assert.Equal(["OnEntryAsync", "Body", "OnExceptionAsync:boom-async-ex", "OnExit"], logs);
        logs.Clear();

        var ex8 = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task)instance.OnlyEntryExitThrow(logs));
        Assert.Equal("boom-exit-only", ex8.Message);
        Assert.Equal(["OnEntryAsync", "Body", "OnExitAsync"], logs);
    }

    [Fact]
    public async Task Issue114HandledExceptionAndRetryAcrossAsyncHooksTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue114));
        var logs = new List<string>();

        await (Task)instance.HandledTaskWithAsyncExit(logs);
        Assert.Equal(["Body", "OnExceptionAsync:handled-void", "OnExitAsync"], logs);
        logs.Clear();

        var recovered = await (Task<string>)instance.HandledGenericTaskWithAsyncExit(logs);
        Assert.Equal("recovered", recovered);
        Assert.Equal(["Body", "OnExceptionAsync:handled-str", "OnExitAsync"], logs);
        logs.Clear();

        var recoveredInt = await (ValueTask<int>)instance.HandledValueTaskWithAsyncExit(logs);
        Assert.Equal(42, recoveredInt);
        Assert.Equal(["Body", "OnExceptionAsync:handled-int", "OnExitAsync"], logs);
        logs.Clear();

        var retryOk = await (Task<int>)instance.RetryThenSucceed(logs);
        Assert.Equal(100, retryOk);
        Assert.Equal(["OnEntryAsync", "Try", "OnExceptionAsync:first-fail:1", "Try", "OnSuccessAsync:100", "OnExitAsync"], logs);
        logs.Clear();

        var retryEx = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task<int>)instance.RetryExhaustedThrowsLast(logs));
        Assert.Equal("fail-2", retryEx.Message);
        Assert.Equal(["OnEntryAsync", "Try", "OnExceptionAsync:fail-1:1", "Try", "OnExceptionAsync:fail-2:0", "OnExitAsync"], logs);
    }

    [Fact]
    public async Task Issue114AsyncIteratorUnhandledExceptionNotSwallowedTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue114));
        var logs = new List<string>();

        var yielded = new List<int>();
        var ex1 = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var item in (IAsyncEnumerable<int>)instance.AsyncEnumerableThrow(logs))
            {
                yielded.Add(item);
            }
        });
        Assert.Equal("boom-iter", ex1.Message);
        Assert.Equal([1], yielded);
        Assert.Equal(["OnEntryAsync", "IterStart", "OnExceptionAsync:boom-iter", "OnExitAsync"], logs);
        logs.Clear();
        yielded.Clear();

        var ex2 = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var item in (IAsyncEnumerable<int>)instance.AsyncEnumerableThrowWithAsyncDispose(logs))
            {
                yielded.Add(item);
            }
        });
        Assert.Equal("boom-iter-dispose", ex2.Message);
        Assert.Equal([1], yielded);
        Assert.Equal(["OnEntryAsync", "IterStart", "IterFinally", "OnExceptionAsync:boom-iter-dispose", "OnExitAsync"], logs);
        logs.Clear();
        yielded.Clear();

        var enumerator = (IAsyncEnumerator<int>)instance.AsyncEnumeratorThrowWithAsyncDispose(logs);
        var ex3 = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            while (await enumerator.MoveNextAsync())
            {
                yielded.Add(enumerator.Current);
            }
        });
        Assert.Equal("boom-enum-dispose", ex3.Message);
        Assert.Equal([10], yielded);
        Assert.Equal(["OnEntryAsync", "EnumStart", "EnumFinally", "OnExceptionAsync:boom-enum-dispose", "OnExitAsync"], logs);
    }

    [Fact]
    public void Issue114AsyncIteratorReenumerationClearsPreviousExceptionTest()
    {
        static async Task DrainAsync(IAsyncEnumerator<int> enumerator, List<int> yielded)
        {
            await using (enumerator)
            {
                while (await enumerator.MoveNextAsync())
                {
                    yielded.Add(enumerator.Current);
                }
            }
        }

        var instance = Assembly.GetInstance(nameof(Issue114));
        var logs = new List<string>();
        var yielded = new List<int>();

        // 1. 同一 IAsyncEnumerable<T> 实例同线程连续枚举两次（验证确实复用了状态机实例），第二次不应直接重抛第一轮异常对象
        var enumerable = (IAsyncEnumerable<int>)instance.AsyncEnumerableThrow(logs);
        var enum1 = enumerable.GetAsyncEnumerator();
        var ex1 = Assert.Throws<InvalidOperationException>(() => DrainAsync(enum1, yielded).GetAwaiter().GetResult());
        Assert.Equal("boom-iter", ex1.Message);
        Assert.Equal([1], yielded);
        Assert.Equal(["OnEntryAsync", "IterStart", "OnExceptionAsync:boom-iter", "OnExitAsync"], logs);

        logs.Clear();
        yielded.Clear();

        var enum2 = enumerable.GetAsyncEnumerator();
        Assert.Same(enum1, enum2);
        var ex2 = Assert.Throws<InvalidOperationException>(() => DrainAsync(enum2, yielded).GetAwaiter().GetResult());
        Assert.Equal("boom-iter", ex2.Message);
        Assert.NotSame(ex1, ex2);
        Assert.Equal([1], yielded);
        Assert.Equal(["OnEntryAsync", "IterStart", "OnExceptionAsync:boom-iter", "OnExitAsync"], logs);

        // 2. 同一实例第一轮抛错、第二轮正常完成时，第二轮应完整产出所有元素并走 OnSuccessAsync
        logs.Clear();
        yielded.Clear();
        var state = new int[1];
        var failThenSucceed = (IAsyncEnumerable<int>)instance.AsyncEnumerableFailThenSucceed(logs, state);
        var ftsEnum1 = failThenSucceed.GetAsyncEnumerator();
        var round1Ex = Assert.Throws<InvalidOperationException>(() => DrainAsync(ftsEnum1, yielded).GetAwaiter().GetResult());
        Assert.Equal("boom-round-1", round1Ex.Message);
        Assert.Equal([1], yielded);

        logs.Clear();
        yielded.Clear();
        var ftsEnum2 = failThenSucceed.GetAsyncEnumerator();
        Assert.Same(ftsEnum1, ftsEnum2);
        DrainAsync(ftsEnum2, yielded).GetAwaiter().GetResult();
        Assert.Equal([1, 2], yielded);
#if DEBUG
        Assert.Equal(["OnEntryAsync", "IterStart:2", "OnSuccessAsync:System.Int32[]", "OnExitAsync"], logs);
#else
        Assert.Equal(["OnEntryAsync", "IterStart:2", "OnSuccessAsync:", "OnExitAsync"], logs);
#endif

        // 3. 同一实例带异步 finally 抛错后，第二轮仅 GetAsyncEnumerator + DisposeAsync 不应重复触发上一轮 finally
        logs.Clear();
        yielded.Clear();
        var withAsyncDispose = (IAsyncEnumerable<int>)instance.AsyncEnumerableThrowWithAsyncDispose(logs);
        var adEnum1 = withAsyncDispose.GetAsyncEnumerator();
        Assert.Throws<InvalidOperationException>(() => DrainAsync(adEnum1, yielded).GetAwaiter().GetResult());
        Assert.Equal(1, logs.Count(x => x == "IterFinally"));

        logs.Clear();
        var adEnum2 = withAsyncDispose.GetAsyncEnumerator();
        Assert.Same(adEnum1, adEnum2);
        adEnum2.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Assert.Empty(logs);
    }

    [Fact]
    public async Task RetryResetsMethodContextExecutionStateTest()
    {
        var instance = Assembly.GetInstance(nameof(RetryContextReset));
        var logs = new List<string>();

        // 1. 同步方法：异常重试成功后，OnSuccess / OnExit 不再残留 HasException
        Assert.Equal(321, (int)instance.SyncRetryOnExceptionThenSucceed(logs));
        Assert.Equal(
        [
            "OnEntry",
            "Try",
            "OnException:sync-fail-1:HasEx=True:Ret=:Replaced=False:Handled=False:Tag=kept",
            "Try",
            "OnSuccess:321:HasEx=False:ExNull=True:Handled=False:Replaced=False:Tag=kept",
            "OnExit:HasEx=False:ExNull=True:Ret=321:Handled=False:Replaced=False:Tag=kept"
        ], logs);
        logs.Clear();

        // 2. 构造函数：异常重试成功后，OnSuccess / OnExit 不再残留 HasException
        _ = Assembly.GetInstance(nameof(RetryContextResetCtor), args: [logs]);
        Assert.Equal(
        [
            "OnEntry",
            "Try",
            "OnException:ctor-fail-1:HasEx=True:Ret=:Replaced=False:Handled=False:Tag=kept",
            "Try",
            "OnSuccess::HasEx=False:ExNull=True:Handled=False:Replaced=False:Tag=kept",
            "OnExit:HasEx=False:ExNull=True:Ret=:Handled=False:Replaced=False:Tag=kept"
        ], logs);
        logs.Clear();

        // 3. 异步方法（异步切面）：net9.0 走 WeavingAsync，net11.0 走 WeavingRuntimeAsync
        Assert.Equal(321, await (Task<int>)instance.AsyncRetryOnExceptionThenSucceed(logs));
        Assert.Equal(
        [
            "OnEntryAsync",
            "Try",
            "OnExceptionAsync:async-fail-1:HasEx=True:Ret=:Replaced=False:Handled=False:Tag=kept",
            "Try",
            "OnSuccessAsync:321:HasEx=False:ExNull=True:Handled=False:Replaced=False:Tag=kept",
            "OnExitAsync:HasEx=False:ExNull=True:Ret=321:Handled=False:Replaced=False:Tag=kept"
        ], logs);
        logs.Clear();

        // 4. 异步方法（全同步切面快路径）：覆盖 WeavingAsync & WeavingRuntimeAsync 同步快路径
        Assert.Equal(321, await (Task<int>)instance.AsyncSyncHooksRetryOnExceptionThenSucceed(logs));
        Assert.Equal(
        [
            "OnEntry",
            "Try",
            "OnException:async-sync-hook-fail-1:HasEx=True:Ret=:Replaced=False:Handled=False:Tag=kept",
            "Try",
            "OnSuccess:321:HasEx=False:ExNull=True:Handled=False:Replaced=False:Tag=kept",
            "OnExit:HasEx=False:ExNull=True:Ret=321:Handled=False:Replaced=False:Tag=kept"
        ], logs);
        logs.Clear();

        // 5. OnSuccess 触发重试后下一轮抛错：ReturnValue 不应残留上一轮返回值
        var syncEx = Assert.Throws<InvalidOperationException>(() => instance.SyncRetryOnSuccessThenThrow(logs));
        Assert.Equal("sync-fail-2", syncEx.Message);
        Assert.Equal(
        [
            "Try",
            "OnSuccess:100:HasEx=False",
            "Try",
            "OnException:sync-fail-2:RetNull=True:Replaced=False:ModNull=True",
            "OnExit:HasEx=True:RetNull=True:Replaced=False"
        ], logs);
        logs.Clear();

        var asyncEx = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task<int>)instance.AsyncRetryOnSuccessThenThrow(logs));
        Assert.Equal("async-fail-2", asyncEx.Message);
        Assert.Equal(
        [
            "Try",
            "OnSuccessAsync:100:HasEx=False",
            "Try",
            "OnExceptionAsync:async-fail-2:RetNull=True:Replaced=False:ModNull=True",
            "OnExitAsync:HasEx=True:RetNull=True:Replaced=False"
        ], logs);
        logs.Clear();

        // 6. 多切面：Mo1 先 HandledException，Mo2 再置 RetryCount=1 触发重试；第二轮抛错不应被残留的 ExceptionHandled 误吞
        var multiSyncEx = Assert.Throws<InvalidOperationException>(() => instance.SyncMultiAspectHandledThenRetryThrow(logs));
        Assert.Equal("sync-multi-2", multiSyncEx.Message);
        Assert.Equal(
        [
            "Try",
            "Mo1:Handled",
            "Mo2:Retry",
            "Try",
            "Mo1:SecondEx:Handled=False:HandlerNull=True:RetNull=True:Replaced=False:ModNull=True",
            "Mo2:SecondEx:Handled=False:RetNull=True"
        ], logs);
        logs.Clear();

        var multiAsyncEx = await Assert.ThrowsAsync<InvalidOperationException>(() => (Task<int>)instance.AsyncMultiAspectHandledThenRetryThrow(logs));
        Assert.Equal("async-multi-2", multiAsyncEx.Message);
        Assert.Equal(
        [
            "Try",
            "Mo1:HandledAsync",
            "Mo2:RetryAsync",
            "Try",
            "Mo1:SecondExAsync:Handled=False:HandlerNull=True:RetNull=True:Replaced=False:ModNull=True",
            "Mo2:SecondExAsync:Handled=False:RetNull=True"
        ], logs);
    }

    [Fact]
    public async Task StateMachineDeclaringThisAndStructWithoutThisTest()
    {
        var self = Assembly.GetInstance(nameof(StateMachineThisNode));
        self.Name = "self";
        var other = Assembly.GetInstance(nameof(StateMachineThisNode));
        other.Name = "other";
        var staticType = Assembly.GetStaticInstance(nameof(StateMachineThisNode));
        var targets = new List<object>();

        // 1. Static state machine methods with declaring-type parameter must have Target == null
        Assert.Equal("other", await (Task<string>)staticType.StaticAsync(targets, other));
        Assert.Single(targets);
        Assert.Null(targets[0]);
        targets.Clear();

        var se = (IEnumerator)staticType.StaticEnumerator(targets, other);
        Assert.True(se.MoveNext());
        Assert.Equal("other", se.Current);
        Assert.False(se.MoveNext());
        Assert.Single(targets);
        Assert.Null(targets[0]);
        targets.Clear();

        var saItems = new List<string>();
        await foreach (var item in (IAsyncEnumerable<string>)staticType.StaticAsyncEnumerable(targets, other)) saItems.Add(item);
        Assert.Equal(["other"], saItems);
        Assert.Single(targets);
        Assert.Null(targets[0]);
        targets.Clear();

        // 2. Instance state machine methods without `this` and with declaring-type parameter must bind Target to `self`, not `other`
        Assert.Equal("other", await (Task<string>)self.InstanceAsyncWithoutThis(targets, other));
        Assert.Single(targets);
        Assert.Same((object)self, targets[0]);
        targets.Clear();

        var ie = (IEnumerator)self.InstanceEnumeratorWithoutThis(targets, other);
        Assert.True(ie.MoveNext());
        Assert.Equal("other", ie.Current);
        Assert.False(ie.MoveNext());
        Assert.Single(targets);
        Assert.Same((object)self, targets[0]);
        targets.Clear();

        var enumerableItems = new List<string>();
        foreach (var item in (IEnumerable<string>)self.InstanceEnumerableWithoutThis(targets, other)) enumerableItems.Add(item);
        Assert.Equal(["other"], enumerableItems);
        Assert.Single(targets);
        Assert.Same((object)self, targets[0]);
        targets.Clear();

        var iaItems = new List<string>();
        await foreach (var item in (IAsyncEnumerable<string>)self.InstanceAsyncEnumerableWithoutThis(targets, other)) iaItems.Add(item);
        Assert.Equal(["other"], iaItems);
        Assert.Single(targets);
        Assert.Same((object)self, targets[0]);
        targets.Clear();

        Assert.Equal("self:other", await (Task<string>)self.InstanceAsyncWithThisAndOther(targets, other));
        Assert.Single(targets);
        Assert.Same((object)self, targets[0]);
        targets.Clear();

        // 3. Struct state machine methods without referencing `this` must emit valid ldobj IL
        var st = Assembly.GetInstance(nameof(StateMachineThisStruct));
        st.Id = 42;

        Assert.Equal(123, await (Task<int>)st.AsyncWithoutThis(targets));
        Assert.Single(targets);
        Assert.Equal(42, ((dynamic)targets[0]).Id);
        targets.Clear();

        var stEnum = (IEnumerator)st.EnumeratorWithoutThis(targets);
        Assert.True(stEnum.MoveNext());
        Assert.Equal(123, stEnum.Current);
        Assert.False(stEnum.MoveNext());
        Assert.Single(targets);
        Assert.Equal(42, ((dynamic)targets[0]).Id);
        targets.Clear();

        var stEnumerableItems = new List<int>();
        foreach (var item in (IEnumerable<int>)st.EnumerableWithoutThis(targets)) stEnumerableItems.Add(item);
        Assert.Equal([123], stEnumerableItems);
        Assert.Single(targets);
        Assert.Equal(42, ((dynamic)targets[0]).Id);
        targets.Clear();

        var stAsyncItems = new List<int>();
        await foreach (var item in (IAsyncEnumerable<int>)st.AsyncEnumerableWithoutThis(targets)) stAsyncItems.Add(item);
        Assert.Equal([123], stAsyncItems);
        Assert.Single(targets);
        Assert.Equal(42, ((dynamic)targets[0]).Id);
        targets.Clear();

        // 4. Generic struct state machine methods without referencing `this`
        var gst = Assembly.GetInstance("StateMachineThisGenericStruct`1", false, t => t.MakeGenericType(typeof(string)));
        gst.Value = "hello";

        Assert.Equal(456, await (Task<int>)gst.AsyncWithoutThis(targets));
        Assert.Single(targets);
        Assert.Equal("hello", ((dynamic)targets[0]).Value);
        targets.Clear();

        var gstEnum = (IEnumerator)gst.EnumeratorWithoutThis(targets);
        Assert.True(gstEnum.MoveNext());
        Assert.Equal(456, gstEnum.Current);
        Assert.False(gstEnum.MoveNext());
        Assert.Single(targets);
        Assert.Equal("hello", ((dynamic)targets[0]).Value);
        targets.Clear();

        var gstAsyncItems = new List<int>();
        await foreach (var item in (IAsyncEnumerable<int>)gst.AsyncEnumerableWithoutThis(targets)) gstAsyncItems.Add(item);
        Assert.Equal([456], gstAsyncItems);
        Assert.Single(targets);
        Assert.Equal("hello", ((dynamic)targets[0]).Value);
    }

    [Fact]
    public async Task GenericStateMachineArrayReturnTest()
    {
        var instance = Assembly.GetInstance(nameof(GenericArrayReturnCases));
        var logs = new List<string>();

        var taskArr = await (Task<string[]>)instance.TaskArrayAsync<string>(logs, "a");
        Assert.Equal(["a"], taskArr);
        Assert.Equal(["TaskArrayAsync`1 OnEntry", "TaskArrayAsync`1 OnSuccess", "TaskArrayAsync`1 OnExit"], logs);
        logs.Clear();

        var vtArr = await (ValueTask<int[]>)instance.ValueTaskArrayAsync<int>(logs, 7);
        Assert.Equal([7], vtArr);
        Assert.Equal(["ValueTaskArrayAsync`1 OnEntry", "ValueTaskArrayAsync`1 OnSuccess", "ValueTaskArrayAsync`1 OnExit"], logs);
        logs.Clear();

        var enumItems = new List<string[]>();
        var e1 = (IEnumerator<string[]>)instance.EnumeratorArray<string>(logs, "b");
        while (e1.MoveNext()) enumItems.Add(e1.Current);
        Assert.Single(enumItems);
        Assert.Equal(["b"], enumItems[0]);
        Assert.Equal(["EnumeratorArray`1 OnEntry", "EnumeratorArray`1 OnSuccess", "EnumeratorArray`1 OnExit"], logs);
        logs.Clear();
        enumItems.Clear();

        foreach (var item in (IEnumerable<string[]>)instance.EnumerableArray<string>(logs, "c")) enumItems.Add(item);
        Assert.Single(enumItems);
        Assert.Equal(["c"], enumItems[0]);
        Assert.Equal(["EnumerableArray`1 OnEntry", "EnumerableArray`1 OnSuccess", "EnumerableArray`1 OnExit"], logs);
        logs.Clear();
        enumItems.Clear();

        var ae1 = (IAsyncEnumerator<string[]>)instance.AsyncEnumeratorArray<string>(logs, "d");
        while (await ae1.MoveNextAsync()) enumItems.Add(ae1.Current);
        Assert.Single(enumItems);
        Assert.Equal(["d"], enumItems[0]);
        Assert.Equal(["AsyncEnumeratorArray`1 OnEntry", "AsyncEnumeratorArray`1 OnSuccess", "AsyncEnumeratorArray`1 OnExit"], logs);
        logs.Clear();
        enumItems.Clear();

        await foreach (var item in (IAsyncEnumerable<string[]>)instance.AsyncEnumerableArray<string>(logs, "e")) enumItems.Add(item);
        Assert.Single(enumItems);
        Assert.Equal(["e"], enumItems[0]);
        Assert.Equal(["AsyncEnumerableArray`1 OnEntry", "AsyncEnumerableArray`1 OnSuccess", "AsyncEnumerableArray`1 OnExit"], logs);
    }

    [Fact]
    public async Task IteratorEarlyDisposeLifecycleTest()
    {
        var instance = Assembly.GetInstance(nameof(Issue110));
        var logs = new List<string>();
        var captured = new List<object>();

        // 1. Sync IEnumerable<T> early break calls inner finally, records yielded items, then calls OnSuccess & OnExit
        var items = new List<int>();
        foreach (var v in (IEnumerable<int>)instance.SyncEnumerableEarlyDispose(logs, captured))
        {
            items.Add(v);
            break;
        }
        Assert.Equal([1], items);
        Assert.Equal(["OnEntry", "Yield1", "Finally", "OnSuccess", "OnExit"], logs);
#if DEBUG
        Assert.Single(captured);
        Assert.Equal([1], (int[])captured[0]);
#endif
        logs.Clear();
        captured.Clear();
        items.Clear();

        // 2. Sync IEnumerator<T> early Dispose (including idempotent double Dispose)
        var syncEnum = (IEnumerator<int>)instance.SyncEnumeratorEarlyDispose(logs, captured);
        Assert.True(syncEnum.MoveNext());
        Assert.Equal(10, syncEnum.Current);
        syncEnum.Dispose();
        syncEnum.Dispose();
        Assert.Equal(["OnEntry", "Yield1", "Finally", "OnSuccess", "OnExit"], logs);
#if DEBUG
        Assert.Single(captured);
        Assert.Equal([10], (int[])captured[0]);
#endif
        logs.Clear();
        captured.Clear();

        // 3. Sync non-generic IEnumerator early Dispose
        var rawEnum = (IEnumerator)instance.SyncNonGenericEnumeratorEarlyDispose(logs, captured);
        Assert.True(rawEnum.MoveNext());
        Assert.Equal(100, rawEnum.Current);
        ((IDisposable)rawEnum).Dispose();
        ((IDisposable)rawEnum).Dispose();
        Assert.Equal(["OnEntry", "Yield1", "Finally", "OnSuccess", "OnExit"], logs);
#if DEBUG
        Assert.Single(captured);
        Assert.Equal([100], ((object[])captured[0]).Cast<int>().ToArray());
#endif
        logs.Clear();
        captured.Clear();

        // 4. Sync iterator inner finally throws on early break -> OnException + OnExit (no OnSuccess), rethrows, returns pooled Mo
        var pooled = new List<object>();
        var syncFinallyEx = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var _ in (IEnumerable<int>)instance.SyncEnumerableEarlyDisposeFinallyThrow(logs, pooled))
            {
                break;
            }
        });
        Assert.Equal("sync-finally-boom", syncFinallyEx.Message);
        Assert.Equal(["OnEntry", "Yield1", "FinallyThrow", "OnException:sync-finally-boom", "OnExit"], logs);
        logs.Clear();

        // Verify pooled Mo was returned despite exception in inner finally
        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var _ in (IEnumerable<int>)instance.SyncEnumerableEarlyDisposeFinallyThrow(logs, pooled))
            {
                break;
            }
        });
        Assert.Equal(2, pooled.Count);
        Assert.Same(pooled[0], pooled[1]);
        logs.Clear();
        pooled.Clear();

        // 5. Sync iterator with OnSuccess-only aspect throwing on 2nd iteration must NOT invoke OnSuccess in fault->Dispose
        var secondEx = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var _ in (IEnumerable<int>)instance.SyncEnumerableOnlySuccessThrowOnSecond(logs)) ;
        });
        Assert.Equal("second-boom", secondEx.Message);
        Assert.Equal(["Yield1"], logs);
        logs.Clear();

        // 6. Async IAsyncEnumerable<T> early break with suspending finally & async aspect
        await foreach (var v in (IAsyncEnumerable<int>)instance.AsyncEnumerableEarlyDisposeLifecycle(logs, captured))
        {
            items.Add(v);
            break;
        }
        Assert.Equal([1], items);
        Assert.Equal(["OnEntryAsync", "Yield1", "Finally", "OnSuccessAsync", "OnExitAsync"], logs);
#if DEBUG
        Assert.Single(captured);
        Assert.Equal([1], (int[])captured[0]);
#endif
        logs.Clear();
        captured.Clear();
        items.Clear();

        // 7. Async IAsyncEnumerator<T> early DisposeAsync (including idempotent double DisposeAsync)
        var asyncEnum = (IAsyncEnumerator<int>)instance.AsyncEnumeratorEarlyDisposeLifecycle(logs, captured);
        Assert.True(await asyncEnum.MoveNextAsync());
        Assert.Equal(10, asyncEnum.Current);
        await asyncEnum.DisposeAsync();
        await asyncEnum.DisposeAsync();
        Assert.Equal(["OnEntryAsync", "Yield1", "Finally", "OnSuccessAsync", "OnExitAsync"], logs);
#if DEBUG
        Assert.Single(captured);
        Assert.Equal([10], (int[])captured[0]);
#endif
        logs.Clear();
        captured.Clear();

        // 8. Async iterator suspending finally throws on early break -> OnExceptionAsync + OnExitAsync (no OnSuccessAsync), rethrows
        var asyncFinallyEx = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var _ in (IAsyncEnumerable<int>)instance.AsyncEnumerableEarlyDisposeFinallyThrow(logs))
            {
                break;
            }
        });
        Assert.Equal("async-finally-boom", asyncFinallyEx.Message);
        Assert.Equal(["OnEntryAsync", "Yield1", "FinallyThrow", "OnExceptionAsync:async-finally-boom", "OnExitAsync"], logs);
        logs.Clear();

        // 9. Async iterator sync finally throws on early break -> OnException + OnExit, rethrows, returns pooled Mo
        var asyncSyncFinallyEx = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var _ in (IAsyncEnumerable<int>)instance.AsyncEnumerableEarlyDisposeSyncFinallyThrow(logs, pooled))
            {
                break;
            }
        });
        Assert.Equal("async-sync-finally-boom", asyncSyncFinallyEx.Message);
        Assert.Equal(["OnEntry", "Yield1", "FinallyThrow", "OnException:async-sync-finally-boom", "OnExit"], logs);
        logs.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var _ in (IAsyncEnumerable<int>)instance.AsyncEnumerableEarlyDisposeSyncFinallyThrow(logs, pooled))
            {
                break;
            }
        });
        Assert.Equal(2, pooled.Count);
        Assert.Same(pooled[0], pooled[1]);
    }
}
