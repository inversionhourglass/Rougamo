using BasicUsage.Attributes;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;

namespace BasicUsage
{
    public class ClosedMethodUseCase
    {
        [ClosedMethodRecord]
        public int NonGenericSync(List<MethodBase[]> records) => 1;

        [ClosedMethodRecord]
        public async Task<int> NonGenericAsync(List<MethodBase[]> records)
        {
            await Task.Yield();
            return 1;
        }

        [ClosedMethodRecord]
        public T GenericSync<T>(List<MethodBase[]> records, T value) => value;

        [ClosedMethodRecord]
        public async Task<T> GenericAsync<T>(List<MethodBase[]> records, T value)
        {
            await Task.Yield();
            return value;
        }

        [ClosedMethodRecord]
        public async ValueTask<T> GenericValueAsync<T>(List<MethodBase[]> records, T value)
        {
            await Task.Yield();
            return value;
        }

        [ClosedMethodRecord]
        public IEnumerable<T> GenericIterator<T>(List<MethodBase[]> records, T value)
        {
            yield return value;
        }

        [ClosedMethodRecord]
        public async IAsyncEnumerable<T> GenericAsyncIterator<T>(List<MethodBase[]> records, T value)
        {
            await Task.Yield();
            yield return value;
        }

        [OmitClosedMethodRecord]
        public T GenericSyncOmit<T>(List<MethodBase[]> records, T value) => value;

        [OmitClosedMethodRecord]
        public async Task<T> GenericAsyncOmit<T>(List<MethodBase[]> records, T value)
        {
            await Task.Yield();
            return value;
        }

        [OmitAllClosedMethodRecord]
        public T GenericSyncOmitAll<T>(T value) => value;
    }

    public class ClosedMethodGenericBox<TClass>
    {
        public TClass Seed { get; }

        [ClosedMethodRecord]
        public ClosedMethodGenericBox(List<MethodBase[]> records, TClass seed)
        {
            Seed = seed;
        }

        [ClosedMethodRecord]
        public TClass Sync(List<MethodBase[]> records, TClass value) => value;

        [ClosedMethodRecord]
        public async Task<TClass> Async(List<MethodBase[]> records, TClass value)
        {
            await Task.Yield();
            return value;
        }

        [ClosedMethodRecord]
        public IEnumerable<TClass> Iterator(List<MethodBase[]> records, TClass value)
        {
            yield return value;
        }

        [ClosedMethodRecord]
        public async IAsyncEnumerable<TClass> AsyncIterator(List<MethodBase[]> records, TClass value)
        {
            await Task.Yield();
            yield return value;
        }

        [ClosedMethodRecord]
        public KeyValuePair<TClass, TMethod> DoubleGenericSync<TMethod>(List<MethodBase[]> records, TClass a, TMethod b) =>
            new KeyValuePair<TClass, TMethod>(a, b);

        [ClosedMethodRecord]
        public async Task<KeyValuePair<TClass, TMethod>> DoubleGenericAsync<TMethod>(List<MethodBase[]> records, TClass a, TMethod b)
        {
            await Task.Yield();
            return new KeyValuePair<TClass, TMethod>(a, b);
        }

        [ClosedMethodRecord]
        public IEnumerable<TMethod> DoubleGenericIterator<TMethod>(List<MethodBase[]> records, TMethod value)
        {
            yield return value;
        }

        [ClosedMethodRecord]
        public async IAsyncEnumerable<TMethod> DoubleGenericAsyncIterator<TMethod>(List<MethodBase[]> records, TMethod value)
        {
            await Task.Yield();
            yield return value;
        }

        [OmitClosedMethodRecord]
        public TClass SyncOmit(List<MethodBase[]> records, TClass value) => value;

        public class Inner<TInner>
        {
            [ClosedMethodRecord]
            public TMethod NestedSync<TMethod>(List<MethodBase[]> records, TClass a, TInner b, TMethod c) => c;

            [ClosedMethodRecord]
            public async Task<TMethod> NestedAsync<TMethod>(List<MethodBase[]> records, TClass a, TInner b, TMethod c)
            {
                await Task.Yield();
                return c;
            }
        }
    }

    public struct ClosedMethodGenericStruct<T>
    {
        [ClosedMethodRecord]
        public static T StaticSync(List<MethodBase[]> records, T value) => value;

        [ClosedMethodRecord]
        public async Task<T> Async(List<MethodBase[]> records, T value)
        {
            await Task.Yield();
            return value;
        }

        [ClosedMethodRecord]
        public static TMethod StaticDoubleGenericSync<TMethod>(List<MethodBase[]> records, TMethod value) => value;

        [ClosedMethodRecord]
        public async Task<TMethod> DoubleGenericAsync<TMethod>(List<MethodBase[]> records, TMethod value)
        {
            await Task.Yield();
            return value;
        }
    }
}
