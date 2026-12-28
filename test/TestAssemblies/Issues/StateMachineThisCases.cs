using Rougamo;
using Rougamo.Context;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Issues;

public class CaptureTargetAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        if (context.Arguments.Length > 0 && context.Arguments[0] is List<object> targets)
        {
            targets.Add(context.Target);
        }
    }
}

public class StateMachineThisNode
{
    public string Name { get; set; }

    [CaptureTarget]
    public static async Task<string> StaticAsync(List<object> targets, StateMachineThisNode other)
    {
        await Task.Yield();
        return other.Name;
    }

    [CaptureTarget]
    public static IEnumerator StaticEnumerator(List<object> targets, StateMachineThisNode other)
    {
        yield return other.Name;
    }

    [CaptureTarget]
    public static async IAsyncEnumerable<string> StaticAsyncEnumerable(List<object> targets, StateMachineThisNode other)
    {
        await Task.Yield();
        yield return other.Name;
    }

    [CaptureTarget]
    public async Task<string> InstanceAsyncWithoutThis(List<object> targets, StateMachineThisNode other)
    {
        await Task.Yield();
        return other.Name;
    }

    [CaptureTarget]
    public IEnumerator InstanceEnumeratorWithoutThis(List<object> targets, StateMachineThisNode other)
    {
        yield return other.Name;
    }

    [CaptureTarget]
    public IEnumerable<string> InstanceEnumerableWithoutThis(List<object> targets, StateMachineThisNode other)
    {
        yield return other.Name;
    }

    [CaptureTarget]
    public async IAsyncEnumerable<string> InstanceAsyncEnumerableWithoutThis(List<object> targets, StateMachineThisNode other)
    {
        await Task.Yield();
        yield return other.Name;
    }

    [CaptureTarget]
    public async Task<string> InstanceAsyncWithThisAndOther(List<object> targets, StateMachineThisNode other)
    {
        await Task.Yield();
        return $"{Name}:{other.Name}";
    }
}

public struct StateMachineThisStruct
{
    public int Id;

    [CaptureTarget]
    public async Task<int> AsyncWithoutThis(List<object> targets)
    {
        await Task.Yield();
        return 123;
    }

    [CaptureTarget]
    public IEnumerator EnumeratorWithoutThis(List<object> targets)
    {
        yield return 123;
    }

    [CaptureTarget]
    public IEnumerable<int> EnumerableWithoutThis(List<object> targets)
    {
        yield return 123;
    }

    [CaptureTarget]
    public async IAsyncEnumerable<int> AsyncEnumerableWithoutThis(List<object> targets)
    {
        await Task.Yield();
        yield return 123;
    }
}

public struct StateMachineThisGenericStruct<T>
{
    public T Value;

    [CaptureTarget]
    public async Task<int> AsyncWithoutThis(List<object> targets)
    {
        await Task.Yield();
        return 456;
    }

    [CaptureTarget]
    public IEnumerator EnumeratorWithoutThis(List<object> targets)
    {
        yield return 456;
    }

    [CaptureTarget]
    public async IAsyncEnumerable<int> AsyncEnumerableWithoutThis(List<object> targets)
    {
        await Task.Yield();
        yield return 456;
    }
}
