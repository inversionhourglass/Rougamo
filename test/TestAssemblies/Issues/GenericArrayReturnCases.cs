using Issues.Attributes;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues;

public class GenericArrayReturnCases
{
    [_110_]
    public async Task<T[]> TaskArrayAsync<T>(List<string> logs, T item)
    {
        await Task.Yield();
        return [item];
    }

    [_110_]
    public async ValueTask<T[]> ValueTaskArrayAsync<T>(List<string> logs, T item)
    {
        await Task.Yield();
        return [item];
    }

    [_110_]
    public IEnumerator<T[]> EnumeratorArray<T>(List<string> logs, T item)
    {
        yield return [item];
    }

    [_110_]
    public IEnumerable<T[]> EnumerableArray<T>(List<string> logs, T item)
    {
        yield return [item];
    }

    [_110_]
    public async IAsyncEnumerator<T[]> AsyncEnumeratorArray<T>(List<string> logs, T item)
    {
        await Task.Yield();
        yield return [item];
    }

    [_110_]
    public async IAsyncEnumerable<T[]> AsyncEnumerableArray<T>(List<string> logs, T item)
    {
        await Task.Yield();
        yield return [item];
    }
}
