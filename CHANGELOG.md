# 5.1.0

## 新特性

- [[#113](https://github.com/inversionhourglass/Rougamo/issues/113)] 支持 .NET 11 `runtime-async` 原生异步织入
  - 支持直接织入编译器生成的 `runtime-async` 方法，并在开启 `runtime-async` 的程序集中将符合前置条件的非 `async` `Task`/`Task<T>`/`ValueTask`/`ValueTask<T>` 方法路由至原生 `runtime-async` 织入路径
  - 完整支持同步/异步/混合切面、参数重写、返回值替换、异常处理、重试与对象池回收等能力；目标程序集缺少 `AsyncHelpers` 支持时在编译期快速报错
- [[#110](https://github.com/inversionhourglass/Rougamo/issues/110)] 新增对返回 `IEnumerator`、`IEnumerator<T>` 和 `IAsyncEnumerator<T>` 的迭代器方法的织入支持
- [[#111](https://github.com/inversionhourglass/Rougamo/issues/111)][[#112](https://github.com/inversionhourglass/Rougamo/pull/112)] 完善自定义异步返回类型与 Unity 异步场景支持
  - 完善无 `GetAwaiter()` 异步方法判定，支持 Unity `UniTask`、`Awaitable` 以及类型/方法级 `[AsyncMethodBuilder]` 标记的自定义 task-like 类型，对不满足规范的自定义 builder 在编译期快速失败并提示
  - 编译期为自定义 task-like 异步方法预注入 `MethodContext.TaskReturnType`，在保持通用切面语义一致的同时避免常规返回类型承担运行时反射与缓存开销
- 新增 `MethodContext.ClosedMethod` 属性与 `Omit.ClosedMethod` 优化项
  - 在同步方法、构造方法、传统状态机（`async`/迭代器/异步迭代器）与 .NET 11 `runtime-async` 路径下，统一为泛型类型与泛型方法提供闭合后的 `MethodBase` 实例（可获取实际泛型实参及闭合后的参数/返回类型），非泛型方法零额外 IL 并直接回退返回 `Method`
  - 默认开启，可通过 `[Optimization(MethodContext = Omit.ClosedMethod)]`（或 `Omit.All`）跳过织入并回退至 `Method`
- `Rougamo.Analyzers` 新增 `MethodContext` 使用规范诊断规则（`RGM0530`~`RGM0533`）
  - 对直接修改框架管理的只读元数据属性（`Mos`、`Target`、`TargetType`、`Method`、`ClosedMethod`、`Arguments`，不拦截对象初始化器与 `Arguments[i]` 元素赋值）、直接修改 `ReturnValue` / `Exception`，以及直接调用内部织入方法（`SetTaskReturnType`、`ResetForRetry`）发出编译期警告提示
- [[#108](https://github.com/inversionhourglass/Rougamo/issues/108)][[#109](https://github.com/inversionhourglass/Rougamo/pull/109)][[#112](https://github.com/inversionhourglass/Rougamo/pull/112)] 完善对 Mono 运行时与 Unity 编译环境的兼容支持
  - 修复 Mono JIT 下 `async`/迭代器/异步迭代器状态机方法 token 引发的运行时断言崩溃问题，并保证 `MethodContext.Method` 返回泛型方法定义以维持语义一致
  - 改进类型转发（Type-Forwarded）类型解析与 Unity IL 编译器的兼容处理

## 问题修复

- [[#114](https://github.com/inversionhourglass/Rougamo/issues/114)] 修复状态机模式下异步切面挂起导致的异常丢失与状态机复用残留问题
  - 将状态机捕获的异常提升为状态机字段，修复 `async` 方法与 `IAsyncEnumerable<T>`/`IAsyncEnumerator<T>` 异步迭代器在 `OnExceptionAsync`、`OnExitAsync` 或 `DisposeAsync` 挂起后未处理异常被静默吞掉的问题
  - 修复同一 `IAsyncEnumerable<T>` 实例同线程复用状态机连续枚举时，上一轮异常对象与内部迭代器引用残留导致的误重抛或重复释放问题
- [[#110](https://github.com/inversionhourglass/Rougamo/issues/110)] 修复迭代器 `Dispose` 空引用、`current` 参数名冲突以及异步迭代器释放与返回值记录问题
- 修复方法重试前未清理 `MethodContext` 单次执行状态的问题：新增 `MethodContext.ResetForRetry()` 并在同步方法、构造方法、传统状态机异步方法及 .NET 11 `runtime-async` 重试路径中统一清理残留的异常与返回值状态（保留 `Datas`、`Arguments`、`RetryCount` 等跨重试上下文）
- 修复状态机 `this` 字段误匹配同类型参数、结构体迭代器传递字段被误删以及值类型状态机缺失 `this` 导致的 IL 错误
- 修复泛型异步与迭代器方法返回泛型数组 `T[]` 时的类型映射错误
- 修复泛型方法克隆后签名与方法体仍引用原方法泛型参数的问题，并保留克隆方法的 `ImplAttributes`
- 修复 `[MethodImpl(MethodImplOptions.Synchronized)]` 方法克隆后代理方法与原方法双重加锁的问题
- 修复类/程序集级别应用非泛型 `[Rougamo(typeof(TMo))]` 特性时未被正确识别的问题
