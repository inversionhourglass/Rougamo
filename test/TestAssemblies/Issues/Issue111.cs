using Issues.Attributes;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Issues;

public class Issue111
{
    [_111_]
    public async NoAwaiterTask NoAwaiterAsync(List<string> logs)
    {
    }

    [_111_]
    public async NoAwaiterTask NoAwaiterSuspendAsync(List<string> logs, TaskCompletionSource<bool> tcs)
    {
        logs.Add("BeforeYield");
        await Task.Yield();
        logs.Add("AfterYield");
        tcs.TrySetResult(true);
    }

    [_111_Meta]
    public async SimUniTask UniTaskVoidReturnAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_111_Meta]
    public async SimUniTask<int> UniTaskValueReturnAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        return 42;
    }

    [_111_Meta]
    public async SimUniTask<T> GenericUniTaskValueAsync<T>(List<string> logs, T value)
    {
        await Task.Yield();
        logs.Add("Body");
        return value;
    }

    [_111_Meta]
    public SimUniTask<string> UniTaskWrapperAsync(List<string> logs)
    {
        logs.Add("Wrapper");
        return new SimUniTask<string>(Task.FromResult("wrapped"));
    }

    [_111_Meta]
    public async SimUniTask UniTaskThrowAsync(List<string> logs)
    {
        await Task.Yield();
        throw new InvalidOperationException("unitask-boom");
    }

    [_111_Meta]
    public async SimUnityAwaitable UnityAwaitableVoidAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_111_Meta]
    public async SimUnityAwaitable<string> UnityAwaitableValueAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
        return "unity-ok";
    }

    [_111_Meta]
    public OnlyAwaitOnCompletedTask OnlyAwaitOnCompletedAsync(List<string> logs)
    {
        logs.Add("Body");
        return new OnlyAwaitOnCompletedTask(Task.Run(() => { }));
    }

    [_111_Meta]
    public async OverloadedGetAwaiterTask OverloadedGetAwaiterAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_111_Meta]
    public async GenericOverloadGetAwaiterTask GenericOverloadGetAwaiterAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

    [_111_Meta]
    public async DerivedAwaitableTask DerivedAwaitableAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }

#if NET6_0_OR_GREATER
    [_111_Meta]
    [AsyncMethodBuilder(typeof(MethodLevelTaskBuilder))]
    public async MethodLevelBuilderTask MethodLevelBuilderAsync(List<string> logs)
    {
        await Task.Yield();
        logs.Add("Body");
    }
#endif

    // 1. No GetAwaiter (UniTaskVoid / ETVoid style)
    [AsyncMethodBuilder(typeof(NoAwaiterTaskMethodBuilder))]
    public readonly struct NoAwaiterTask
    {
    }

    public struct NoAwaiterTaskMethodBuilder
    {
        public NoAwaiterTask Task => new();

        public static NoAwaiterTaskMethodBuilder Create() => new();

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
        {
            stateMachine.MoveNext();
        }

        public void SetStateMachine(IAsyncStateMachine stateMachine)
        {
        }

        public void SetResult()
        {
        }

        public void SetException(Exception exception)
        {
        }

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine
        {
            var sm = stateMachine;
            awaiter.OnCompleted(() => sm.MoveNext());
        }

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine
        {
            var sm = stateMachine;
            awaiter.UnsafeOnCompleted(() => sm.MoveNext());
        }
    }

    // 2. UniTask / UniTask<T> style (ICriticalNotifyCompletion + AwaitUnsafeOnCompleted)
    [AsyncMethodBuilder(typeof(SimUniTaskMethodBuilder))]
    public readonly struct SimUniTask
    {
        private readonly Task _inner;

        public SimUniTask(Task inner) => _inner = inner;

        public Task AsTask() => _inner;

        public Awaiter GetAwaiter() => new(_inner.GetAwaiter());

        public readonly struct Awaiter : ICriticalNotifyCompletion
        {
            private readonly TaskAwaiter _inner;

            public Awaiter(TaskAwaiter inner) => _inner = inner;

            public bool IsCompleted => _inner.IsCompleted;

            public void GetResult() => _inner.GetResult();

            public void OnCompleted(Action continuation) => _inner.OnCompleted(continuation);

            public void UnsafeOnCompleted(Action continuation) => _inner.UnsafeOnCompleted(continuation);
        }
    }

    public struct SimUniTaskMethodBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static SimUniTaskMethodBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public SimUniTask Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    [AsyncMethodBuilder(typeof(SimUniTaskMethodBuilder<>))]
    public readonly struct SimUniTask<T>
    {
        private readonly Task<T> _inner;

        public SimUniTask(Task<T> inner) => _inner = inner;

        public Task<T> AsTask() => _inner;

        public Awaiter GetAwaiter() => new(_inner.GetAwaiter());

        public readonly struct Awaiter : ICriticalNotifyCompletion
        {
            private readonly TaskAwaiter<T> _inner;

            public Awaiter(TaskAwaiter<T> inner) => _inner = inner;

            public bool IsCompleted => _inner.IsCompleted;

            public T GetResult() => _inner.GetResult();

            public void OnCompleted(Action continuation) => _inner.OnCompleted(continuation);

            public void UnsafeOnCompleted(Action continuation) => _inner.UnsafeOnCompleted(continuation);
        }
    }

    public struct SimUniTaskMethodBuilder<T>
    {
        private AsyncTaskMethodBuilder<T> _inner;

        public static SimUniTaskMethodBuilder<T> Create() => new() { _inner = AsyncTaskMethodBuilder<T>.Create() };

        public SimUniTask<T> Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult(T result) => _inner.SetResult(result);

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    // 3. UnityEngine.Awaitable / Awaitable<T> style (Awaiter implements ONLY INotifyCompletion!)
    [AsyncMethodBuilder(typeof(SimUnityAwaitableMethodBuilder))]
    public class SimUnityAwaitable
    {
        private readonly Task _inner;

        public SimUnityAwaitable(Task inner) => _inner = inner;

        public Task AsTask() => _inner;

        public Awaiter GetAwaiter() => new(_inner.GetAwaiter());

        public struct Awaiter : INotifyCompletion
        {
            private readonly TaskAwaiter _inner;

            public Awaiter(TaskAwaiter inner) => _inner = inner;

            public bool IsCompleted => _inner.IsCompleted;

            public void GetResult() => _inner.GetResult();

            public void OnCompleted(Action continuation) => _inner.OnCompleted(continuation);
        }
    }

    public struct SimUnityAwaitableMethodBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static SimUnityAwaitableMethodBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public SimUnityAwaitable Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    [AsyncMethodBuilder(typeof(SimUnityAwaitableMethodBuilder<>))]
    public class SimUnityAwaitable<T>
    {
        private readonly Task<T> _inner;

        public SimUnityAwaitable(Task<T> inner) => _inner = inner;

        public Task<T> AsTask() => _inner;

        public Awaiter GetAwaiter() => new(_inner.GetAwaiter());

        public struct Awaiter : INotifyCompletion
        {
            private readonly TaskAwaiter<T> _inner;

            public Awaiter(TaskAwaiter<T> inner) => _inner = inner;

            public bool IsCompleted => _inner.IsCompleted;

            public T GetResult() => _inner.GetResult();

            public void OnCompleted(Action continuation) => _inner.OnCompleted(continuation);
        }
    }

    public struct SimUnityAwaitableMethodBuilder<T>
    {
        private AsyncTaskMethodBuilder<T> _inner;

        public static SimUnityAwaitableMethodBuilder<T> Create() => new() { _inner = AsyncTaskMethodBuilder<T>.Create() };

        public SimUnityAwaitable<T> Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult(T result) => _inner.SetResult(result);

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    // 4. Builder implementing ONLY AwaitOnCompleted (no AwaitUnsafeOnCompleted)
    [AsyncMethodBuilder(typeof(OnlyAwaitOnCompletedBuilder))]
    public readonly struct OnlyAwaitOnCompletedTask
    {
        private readonly Task _inner;

        public OnlyAwaitOnCompletedTask(Task inner) => _inner = inner;

        public Task AsTask() => _inner;

        public TaskAwaiter GetAwaiter() => _inner.GetAwaiter();
    }

    public struct OnlyAwaitOnCompletedBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static OnlyAwaitOnCompletedBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public OnlyAwaitOnCompletedTask Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);
    }

    // 5. Overloaded GetAwaiter (GetAwaiter() + GetAwaiter(bool))
    [AsyncMethodBuilder(typeof(OverloadedGetAwaiterBuilder))]
    public readonly struct OverloadedGetAwaiterTask
    {
        private readonly Task _inner;

        public OverloadedGetAwaiterTask(Task inner) => _inner = inner;

        public Task AsTask() => _inner;

        public TaskAwaiter GetAwaiter() => _inner.GetAwaiter();

        public ConfiguredTaskAwaitable.ConfiguredTaskAwaiter GetAwaiter(bool continueOnCapturedContext) => _inner.ConfigureAwait(continueOnCapturedContext).GetAwaiter();
    }

    public struct OverloadedGetAwaiterBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static OverloadedGetAwaiterBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public OverloadedGetAwaiterTask Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    // 5b. Generic overloaded GetAwaiter() + GetAwaiter<T>() and GetResult() + GetResult<T>()
    [AsyncMethodBuilder(typeof(GenericOverloadGetAwaiterBuilder))]
    public readonly struct GenericOverloadGetAwaiterTask
    {
        private readonly Task _inner;

        public GenericOverloadGetAwaiterTask(Task inner) => _inner = inner;

        public Task AsTask() => _inner;

        public Awaiter GetAwaiter() => new(_inner.GetAwaiter());

        public Awaiter GetAwaiter<T>() => new(_inner.GetAwaiter());

        public readonly struct Awaiter : ICriticalNotifyCompletion
        {
            private readonly TaskAwaiter _inner;

            public Awaiter(TaskAwaiter inner) => _inner = inner;

            public bool IsCompleted => _inner.IsCompleted;

            public void GetResult() => _inner.GetResult();

            public T GetResult<T>()
            {
                _inner.GetResult();
                return default;
            }

            public void OnCompleted(Action continuation) => _inner.OnCompleted(continuation);

            public void UnsafeOnCompleted(Action continuation) => _inner.UnsafeOnCompleted(continuation);
        }
    }

    public struct GenericOverloadGetAwaiterBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static GenericOverloadGetAwaiterBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public GenericOverloadGetAwaiterTask Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    // 6. Inherited GetAwaiter & inherited GetResult
    public class BaseAwaiter : INotifyCompletion
    {
        protected readonly TaskAwaiter Inner;

        public BaseAwaiter(TaskAwaiter inner) => Inner = inner;

        public bool IsCompleted => Inner.IsCompleted;

        public void GetResult() => Inner.GetResult();

        public void OnCompleted(Action continuation) => Inner.OnCompleted(continuation);
    }

    public class DerivedAwaiter : BaseAwaiter
    {
        public DerivedAwaiter(TaskAwaiter inner) : base(inner) { }
    }

    public class BaseAwaitableTask
    {
        protected readonly Task Inner;

        public BaseAwaitableTask(Task inner) => Inner = inner;

        public Task AsTask() => Inner;

        public DerivedAwaiter GetAwaiter() => new(Inner.GetAwaiter());
    }

    [AsyncMethodBuilder(typeof(DerivedAwaitableBuilder))]
    public class DerivedAwaitableTask : BaseAwaitableTask
    {
        public DerivedAwaitableTask(Task inner) : base(inner) { }
    }

    public struct DerivedAwaitableBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static DerivedAwaitableBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public DerivedAwaitableTask Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }

    // 7. C# 10 method-level [AsyncMethodBuilder] (type itself has NO [AsyncMethodBuilder])
    public readonly struct MethodLevelBuilderTask
    {
        private readonly Task _inner;

        public MethodLevelBuilderTask(Task inner) => _inner = inner;

        public Task AsTask() => _inner;

        public TaskAwaiter GetAwaiter() => _inner.GetAwaiter();
    }

    public struct MethodLevelTaskBuilder
    {
        private AsyncTaskMethodBuilder _inner;

        public static MethodLevelTaskBuilder Create() => new() { _inner = AsyncTaskMethodBuilder.Create() };

        public MethodLevelBuilderTask Task => new(_inner.Task);

        public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine => _inner.Start(ref stateMachine);

        public void SetStateMachine(IAsyncStateMachine stateMachine) => _inner.SetStateMachine(stateMachine);

        public void SetResult() => _inner.SetResult();

        public void SetException(Exception exception) => _inner.SetException(exception);

        public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitOnCompleted(ref awaiter, ref stateMachine);

        public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion
            where TStateMachine : IAsyncStateMachine => _inner.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
    }
}
