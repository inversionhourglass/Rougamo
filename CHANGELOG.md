# 5.1.0

## 新特性

### 新增 `MethodContext.ClosedMethod` 与 `Omit.ClosedMethod`

`MethodContext.Method` 始终返回开放的泛型方法定义（适合作为字典缓存键进行特性/元数据缓存）。5.1.0 新增 `MethodContext.ClosedMethod`，在同步方法、构造方法、传统状态机（`async`/迭代器/异步迭代器）以及 .NET 11 `runtime-async` 路径下，统一提供闭合后的 `MethodBase` 实例：

```csharp
public class GenericCacheAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        // 以调用 new Repository<User>().GetAsync<Order>() 为例：

        // context.Method 为开放定义：Repository<TEntity>.GetAsync<TResult>()
        // context.Method.DeclaringType.IsGenericTypeDefinition == true
        // context.Method.IsGenericMethodDefinition == true

        // context.ClosedMethod 为闭合实例：Repository<User>.GetAsync<Order>()
        var entityType = context.ClosedMethod.DeclaringType!.GenericTypeArguments[0]; // typeof(User)
        var resultType = context.ClosedMethod.GetGenericArguments()[0];               // typeof(Order)
        var closedReturnType = ((MethodInfo)context.ClosedMethod).ReturnType;         // typeof(Task<Order>)
    }
}
```

- 对于非泛型类中的非泛型方法，编译期不会生成任何额外 IL，`ClosedMethod` 直接回退返回 `Method`。
- 默认开启；如果切面不需要闭合方法信息，可通过 `Omit.ClosedMethod`（或 `Omit.All`）跳过织入（此时 `ClosedMethod` 回退返回 `Method`）：

```csharp
[Optimization(MethodContext = Omit.ClosedMethod)]
public class LightweightLogAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context) { }
}
```

### [[#113](https://github.com/inversionhourglass/Rougamo/issues/113)] 支持 .NET 11 `runtime-async` 原生异步织入

在启用 .NET 11 `runtime-async`（`<Features>runtime-async=on</Features>`）的项目中，切面和业务代码写法保持不变，Rougamo 会自动采用原生 `runtime-async` 方式织入，不再退回传统状态机：

- 支持直接织入编译器生成的 `runtime-async` 方法，并将符合前置条件的非 `async` 包装方法（返回 `Task`/`Task<T>`/`ValueTask`/`ValueTask<T>`）一并路由至原生 `runtime-async` 织入路径
- 完整支持同步/异步/混合切面、参数重写、返回值替换、异常处理、重试与对象池回收；当目标程序集缺少 `AsyncHelpers` 支持时在编译期快速报错提示

### [[#110](https://github.com/inversionhourglass/Rougamo/issues/110)] 支持返回 `IEnumerator` / `IEnumerator<T>` / `IAsyncEnumerator<T>` 的迭代器方法

5.1.0 之前仅支持 `IEnumerable`、`IEnumerable<T>` 和 `IAsyncEnumerable<T>`，现在直接返回枚举器接口的迭代器方法也可以正常应用切面：

```csharp
public class StreamService
{
    [Logging]
    public IEnumerator GetRawItems()
    {
        yield return 1;
        yield return 2;
    }

    [Logging]
    public IEnumerator<int> GetItems()
    {
        yield return 1;
        yield return 2;
    }

    [Logging]
    public async IAsyncEnumerator<string> GetItemsAsync()
    {
        await Task.Yield();
        yield return "a";
        yield return "b";
    }
}
```

### [[#111](https://github.com/inversionhourglass/Rougamo/issues/111)][[#112](https://github.com/inversionhourglass/Rougamo/pull/112)] 完善自定义异步返回类型与 Unity 异步场景支持

- 支持 Unity `UniTask` / `UniTask<T>`、Unity `Awaitable` / `Awaitable<T>`，以及类型级和方法级 `[AsyncMethodBuilder]` 标记的自定义 task-like 返回类型；对不满足规范的自定义 builder 在编译期快速失败并给出明确提示
- 对无实例 `GetAwaiter()` 方法的异步返回类型（如 `UniTaskVoid` 或仅通过扩展方法提供 `GetAwaiter()` 的类型），自动回退为同步织入并输出明确的编译警告
- 编译期为自定义 task-like 异步方法预注入 `MethodContext.TaskReturnType`，既让通用切面开箱即用，又避免常规同步/标准 `Task` 方法承担运行时反射与缓存开销：

```csharp
public class UnityService
{
    [Cache]
    public async UniTask DoWorkAsync() => await UniTask.Yield();
    // 切面内：context.TaskReturnType == typeof(void)，context.HasReturnValue == false

    [Cache]
    public async UniTask<int> GetScoreAsync()
    {
        await UniTask.Yield();
        return 42;
    }
    // 切面内：context.TaskReturnType == typeof(int)，context.HasReturnValue == true

    [Cache]
    [AsyncMethodBuilder(typeof(MyCustomTaskMethodBuilder))]
    public async MyCustomTask RunWithMethodLevelBuilderAsync() => await Task.Yield();
}
```

### `Rougamo.Analyzers` 新增 `MethodContext` 使用规范诊断规则

新增 4 条编译期警告规则（`RGM0530`~`RGM0533`），帮助在编写切面时及时发现无效赋值或内部方法误用：

| 规则 ID | 级别 | 说明 |
|:---:|:---:|---|
| `RGM0530` | Warning | 不要直接赋值框架管理的元数据属性（`Mos`、`Target`、`TargetType`、`Method`、`ClosedMethod`、`Arguments`） |
| `RGM0531` | Warning | 不要直接赋值 `ReturnValue`，应调用 `ReplaceReturnValue` 或 `HandledException` |
| `RGM0532` | Warning | 不要直接赋值 `Exception`，应调用 `HandledException` |
| `RGM0533` | Warning | 不要直接调用仅供织入使用的内部方法（`SetTaskReturnType`、`ResetForRetry`） |

```csharp
public class MyMoAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
        context.Method = null!;              // ⚠ RGM0530
        context.Arguments = [];              // ⚠ RGM0530
        context.SetTaskReturnType(typeof(void)); // ⚠ RGM0533

        // ✅ 允许：修改参数数组元素与可写控制属性
        context.RewriteArguments = true;
        context.Arguments[0] = "new-value";
    }

    public override void OnSuccess(MethodContext context)
    {
        context.ReturnValue = 42;            // ⚠ RGM0531：不会设置 ReturnValueReplaced
        context.ReplaceReturnValue(this, 42); // ✅ 正确用法
    }

    public override void OnException(MethodContext context)
    {
        context.Exception = null;            // ⚠ RGM0532：不会设置 ExceptionHandled
        context.HandledException(this, 0);   // ✅ 正确用法
    }

    // ✅ 允许：单元测试中通过对象初始化器构造 MethodContext 不触发告警
    public static MethodContext CreateForTest() => new()
    {
        Method = typeof(MyMoAttribute).GetMethod(nameof(CreateForTest))!,
        Arguments = []
    };
}
```

### [[#108](https://github.com/inversionhourglass/Rougamo/issues/108)][[#109](https://github.com/inversionhourglass/Rougamo/pull/109)][[#112](https://github.com/inversionhourglass/Rougamo/pull/112)] 完善对 Mono 运行时与 Unity 编译环境的兼容支持

- 修复 Mono JIT 下 `async`/迭代器/异步迭代器泛型状态机方法 token 引发的运行时断言崩溃问题，并在编译期初始化时一次性归一化为泛型方法定义，保持 `MethodContext.Method` 语义一致且零 getter 开销
- 改进类型转发（Type-Forwarded）类型解析与 Unity IL 编译器的兼容处理

## 问题修复

- [[#114](https://github.com/inversionhourglass/Rougamo/issues/114)] 修复状态机模式下异步切面挂起导致的异常丢失与状态机复用残留问题
  - 将状态机捕获的异常提升为状态机字段，修复 `async` 方法与 `IAsyncEnumerable<T>`/`IAsyncEnumerator<T>` 异步迭代器在 `OnExceptionAsync`、`OnExitAsync` 或 `DisposeAsync` 挂起后未处理异常被静默吞掉的问题
  - 修复同一 `IAsyncEnumerable<T>` 实例同线程复用状态机连续枚举时，上一轮异常对象与内部迭代器引用残留导致的误重抛或重复释放问题
- [[#110](https://github.com/inversionhourglass/Rougamo/issues/110)] 修复迭代器 `Dispose` 空引用、`current` 参数名冲突以及异步迭代器释放与返回值记录问题
- 修复同步/异步迭代器（`IEnumerable`/`IEnumerator`/`IAsyncEnumerable<T>`/`IAsyncEnumerator<T>`）提前 `break` 或主动调用 `Dispose()`/`DisposeAsync()` 时未触发切面回调的问题：提前释放时在执行原迭代器 `finally` 后记录已产出元素（启用 `iterator-returns` 时）并触发 `OnSuccess`/`OnExit`；若内层 `finally` 抛错则触发 `OnException`/`OnExit` 后保留原始堆栈重抛并正确归还对象池
- 修复 `Rougamo.Fody` 织入器与 `Rougamo.Analyzers` 分析器程序集版本号未与包版本同步的问题，统一由 `src/Directory.Build.props` 管理 `VersionPrefix`
- 修复方法重试前未清理 `MethodContext` 单次执行状态的问题：重试前自动重置单次执行状态（`ReturnValue`、`ReturnValueReplaced`、`ReturnValueModifier`、`Exception`、`ExceptionHandled`、`ExceptionHandler`），同时保留跨重试上下文（`Datas`、`Arguments`、`RetryCount`），避免上一次失败的异常或返回值残留到下一次重试的 `OnSuccess`/`OnException`/`OnExit` 中：
  ```csharp
  public class RetryAttribute : MoAttribute
  {
      public override void OnException(MethodContext context)
      {
          if (!context.Datas.Contains("retried"))
          {
              context.Datas["retried"] = true; // ✅ 跨重试保留
              context.RetryCount = 1;          // 触发重试，再次执行前自动清空 Exception / ExceptionHandled / ReturnValue 等状态
          }
          else
          {
              context.RetryCount = 0;          // 已重试过，清零停止继续重试
          }
      }

      public override void OnSuccess(MethodContext context)
      {
          context.RetryCount = 0;              // 重试成功后清零；此时 context.Exception == null，context.HasException == false
      }
  }
  ```
- 修复状态机 `this` 字段误匹配同类型参数、结构体迭代器传递字段被误删以及值类型状态机缺失 `this` 导致的 IL 错误
- 修复泛型异步与迭代器方法返回泛型数组 `T[]` 时的类型映射错误
- 修复泛型方法克隆后签名与方法体仍引用原方法泛型参数的问题，并保留克隆方法的 `ImplAttributes`
- 修复 `[MethodImpl(MethodImplOptions.Synchronized)]` 方法克隆后代理方法与原方法双重加锁的问题
- 修复类/程序集级别应用非泛型 `[Rougamo(typeof(TMo))]` 特性时未被正确识别的问题
