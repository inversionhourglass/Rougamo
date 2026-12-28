using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Rougamo.Context
{
    /// <summary>
    /// Method execution context
    /// </summary>
    public class MethodContext : IResettable
    {
        private const string AsyncMethodBuilderAttributeFullName = "System.Runtime.CompilerServices.AsyncMethodBuilderAttribute";
        private static readonly ConditionalWeakTable<Type, Type> _CustomTaskReturnTypes = new();
        private static readonly ConditionalWeakTable<Type, Type>.CreateValueCallback _ResolveAwaiterResultTypeCallback = ResolveAwaiterResultType;

        private Type? _taskReturnType;
        private IDictionary? _datas;
        private MethodBase _method = null!;

        /// <summary>
        /// User-defined state data.
        /// </summary>
        public IDictionary Datas => _datas ??= new Dictionary<object, object>();

        /// <summary>
        /// All of the <see cref="IMo"/> instances that apply to the current method.
        /// </summary>
        public IReadOnlyList<IMo> Mos { get; set; } = [];

        /// <summary>
        /// Instance of the declaring type; return null if the current method is static.
        /// </summary>
        public object? Target { get; set; }

        /// <summary>
        /// The declaring type of current method.
        /// </summary>
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public Type TargetType { get; set; }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

        /// <summary>
        /// Current method information.
        /// </summary>
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public MethodBase Method
        {
            get
            {
                // 织入 async/iterator 状态机时，对泛型方法使用的是已实例化 token（GenericInstanceMethod），
                // 否则 Mono JIT 在 MoveNext 中会断言失败。但 MethodBase.Name 对构造后的泛型方法
                // 不会包含反引号（如 GenericEnumerator 而非 GenericEnumerator`1），为保证语义一致，
                // 这里统一返回泛型方法定义。
                if (_method is MethodInfo methodInfo && methodInfo.IsGenericMethod && !methodInfo.IsGenericMethodDefinition)
                {
                    return methodInfo.GetGenericMethodDefinition();
                }
                return _method;
            }
            set => _method = value;
        }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

        /// <summary>
        /// Arguments of current method.
        /// </summary>
        public object?[] Arguments { get; set; } = [];

        /// <summary>
        /// Set it to true in OnEntry or OnEntryAsync; the <see cref="Arguments"/> you change in OnEntry/OnEntryAsync will rewrite the method's arguments.
        /// </summary>
        public bool RewriteArguments { get; set; }

        /// <summary>
        /// The return type of current method.
        /// </summary>
        public Type? ReturnType => (Method as MethodInfo)?.ReturnType;

        /// <summary>
        /// Get void if the method's return type is <see cref="Task"/> or <see cref="ValueTask"/>;
        /// get the first generic argument type if the method's return type is <see cref="Task{TResult}"/> or <see cref="ValueTask{TResult}"/>
        /// </summary>
        public Type? TaskReturnType
        {
            get
            {
                if(_taskReturnType == null && Method is MethodInfo methodInfo)
                {
                    var returnType = methodInfo.ReturnType;
                    if (returnType == typeof(Task) || returnType == typeof(ValueTask))
                    {
                        returnType = typeof(void);
                    }
                    else if (returnType.IsGenericType)
                    {
                        var definitionType = returnType.GetGenericTypeDefinition();
                        if (definitionType == typeof(Task<>) || definitionType == typeof(ValueTask<>))
                        {
                            returnType = returnType.GenericTypeArguments[0];
                        }
                        else
                        {
                            returnType = ResolveCustomTaskReturnType(methodInfo, returnType);
                        }
                    }
                    else if (returnType != typeof(void))
                    {
                        returnType = ResolveCustomTaskReturnType(methodInfo, returnType);
                    }
                    _taskReturnType = returnType;
                }
                return _taskReturnType;
            }
        }

        private static Type ResolveCustomTaskReturnType(MethodInfo methodInfo, Type returnType)
        {
            if (HasAsyncMethodBuilderAttribute(returnType))
            {
                return _CustomTaskReturnTypes.GetValue(returnType, _ResolveAwaiterResultTypeCallback);
            }
            if (HasAsyncMethodBuilderAttribute(methodInfo))
            {
                return ResolveAwaiterResultType(returnType);
            }
            return returnType;
        }

        private static bool HasAsyncMethodBuilderAttribute(MemberInfo member)
        {
            try
            {
                foreach (var attr in member.CustomAttributes)
                {
                    if (attr.AttributeType.FullName == AsyncMethodBuilderAttributeFullName)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // Ignore reflection errors for non-standard custom attributes
            }
            return false;
        }

        private static Type ResolveAwaiterResultType(Type taskType)
        {
            try
            {
                var getAwaiter = FindParameterlessPublicInstanceMethod(taskType, "GetAwaiter");
                if (getAwaiter == null) return taskType;

                var getResult = FindParameterlessPublicInstanceMethod(getAwaiter.ReturnType, "GetResult");
                if (getResult == null) return taskType;

                return getResult.ReturnType;
            }
            catch
            {
                return taskType;
            }
        }

        private static MethodInfo? FindParameterlessPublicInstanceMethod(Type type, string methodName)
        {
            if (type.IsInterface)
            {
                var direct = FindDeclaredParameterlessPublicInstanceMethod(type, methodName);
                if (direct != null) return direct;

                foreach (var itf in type.GetInterfaces())
                {
                    var found = FindDeclaredParameterlessPublicInstanceMethod(itf, methodName);
                    if (found != null) return found;
                }
                return null;
            }

            var current = type;
            while (current != null && current != typeof(object))
            {
                var found = FindDeclaredParameterlessPublicInstanceMethod(current, methodName);
                if (found != null) return found;

                current = current.BaseType;
            }

            return null;
        }

        private static MethodInfo? FindDeclaredParameterlessPublicInstanceMethod(Type type, string methodName)
        {
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (method.Name == methodName && !method.IsGenericMethod && method.GetParameters().Length == 0)
                {
                    return method;
                }
            }
            return null;
        }

        /// <summary>
        /// Return true if return value type is not void or Task or ValueTask
        /// </summary>
        public bool HasReturnValue => TaskReturnType != typeof(void);

        /// <summary>
        /// Method return value. Do not change it directly, call <see cref="ReplaceReturnValue(IMo, object)"/> or <see cref="HandledException(IMo, object)"/> instead.
        /// </summary>
        public object? ReturnValue { get; set; }

        /// <summary>
        /// Return true if return value has been replaced.
        /// </summary>
        public bool ReturnValueReplaced { get; private set; }

        /// <summary>
        /// Which <see cref="IMo"/> changed the return value.
        /// </summary>
        public IMo? ReturnValueModifier { get; private set; }

        /// <summary>
        /// Exception thrown by method. Do not change it directly, call <see cref="HandledException(IMo, object)"/> instead.
        /// </summary>
        public Exception? Exception { get; set; }

        /// <summary>
        /// Is there an unhandled exception.
        /// </summary>
        public bool HasException => Exception != null;

        /// <summary>
        /// Return true if the exception has been handled
        /// </summary>
        public bool ExceptionHandled { get; private set; }

        /// <summary>
        /// Which <see cref="IMo"/> handled the exception.
        /// </summary>
        public IMo? ExceptionHandler { get; private set; }

        /// <summary>
        /// The current method will re-execute if the value is greater than 0 after <see cref="IMo.OnSuccess(MethodContext)"/> and
        /// <see cref="IMo.OnException(MethodContext)"/> have been executed.
        /// </summary>
        public int RetryCount { get; set; }

        /// <summary>
        /// Prevent exceptions thrown by the method and set the return value.
        /// If the return type is void, <paramref name="returnValue"/> is ignored.
        /// <see cref="ExceptionHandled"/> and <see cref="ReturnValueReplaced"/> will be set to true.
        /// </summary>
        public void HandledException(IMo handler, object returnValue)
        {
            ReplaceReturnValue(handler, returnValue);
            ExceptionHandler = handler;
            ExceptionHandled = true;
            Exception = null;
        }

        /// <summary>
        /// Replace return value, if the return type is void, <paramref name="returnValue"/> is ignored.
        /// <see cref="ReturnValueReplaced"/> will be set to true
        /// </summary>
        public void ReplaceReturnValue(IMo modifier, object returnValue)
        {
            if (HasReturnValue)
            {
                ReturnValue = returnValue;
            }
            ReturnValueReplaced = true;
            ReturnValueModifier = modifier;
            RetryCount = 0;
        }

        /// <summary>
        /// Reset per-attempt execution state before retrying the target method.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void ResetForRetry()
        {
            ReturnValue = null;
            ReturnValueReplaced = false;
            ReturnValueModifier = null;
            Exception = null;
            ExceptionHandled = false;
            ExceptionHandler = null;
        }

        /// <inheritdoc/>
        public bool TryReset()
        {
            _taskReturnType = null;
            _datas = null;
            Mos = [];
            Target = null;
            TargetType = null!;
            Method = null!;
            Arguments = [];
            RetryCount = 0;
            RewriteArguments = false;
            ResetForRetry();

            return true;
        }
    }
}
