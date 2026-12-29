using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Rougamo.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class MethodContextAnalyzer : DiagnosticAnalyzer
    {
        private const string METHOD_CONTEXT_FULLNAME = "Rougamo.Context.MethodContext";

        private static readonly HashSet<string> _ReadonlyProperties =
        [
            "Mos",
            "Target",
            "TargetType",
            "Method",
            "ClosedMethod",
            "Arguments"
        ];

        private static readonly HashSet<string> _InternalMethods =
        [
            "SetTaskReturnType",
            "ResetForRetry"
        ];

        private static readonly LocalizableString _ReadonlyPropertyTitle = R.S(nameof(Resources.MethodContextReadonlyPropertyTitle));
        private static readonly LocalizableString _ReadonlyPropertyMessage = R.S(nameof(Resources.MethodContextReadonlyPropertyMessage));
        private static readonly LocalizableString _ReadonlyPropertyDescription = R.S(nameof(Resources.MethodContextReadonlyPropertyDescription));

        private static readonly LocalizableString _DirectSetReturnValueTitle = R.S(nameof(Resources.MethodContextDirectSetReturnValueTitle));
        private static readonly LocalizableString _DirectSetReturnValueMessage = R.S(nameof(Resources.MethodContextDirectSetReturnValueMessage));
        private static readonly LocalizableString _DirectSetReturnValueDescription = R.S(nameof(Resources.MethodContextDirectSetReturnValueDescription));

        private static readonly LocalizableString _DirectSetExceptionTitle = R.S(nameof(Resources.MethodContextDirectSetExceptionTitle));
        private static readonly LocalizableString _DirectSetExceptionMessage = R.S(nameof(Resources.MethodContextDirectSetExceptionMessage));
        private static readonly LocalizableString _DirectSetExceptionDescription = R.S(nameof(Resources.MethodContextDirectSetExceptionDescription));

        private static readonly LocalizableString _InternalMethodTitle = R.S(nameof(Resources.MethodContextInternalMethodTitle));
        private static readonly LocalizableString _InternalMethodMessage = R.S(nameof(Resources.MethodContextInternalMethodMessage));
        private static readonly LocalizableString _InternalMethodDescription = R.S(nameof(Resources.MethodContextInternalMethodDescription));

        private static readonly DiagnosticDescriptor _ReadonlyPropertyRule = new(
            IDs.METHOD_CONTEXT_READONLY_PROPERTY,
            _ReadonlyPropertyTitle,
            _ReadonlyPropertyMessage,
            R.CATEGORY,
            DiagnosticSeverity.Warning,
            true,
            _ReadonlyPropertyDescription);

        private static readonly DiagnosticDescriptor _DirectSetReturnValueRule = new(
            IDs.METHOD_CONTEXT_DIRECT_SET_RETURN_VALUE,
            _DirectSetReturnValueTitle,
            _DirectSetReturnValueMessage,
            R.CATEGORY,
            DiagnosticSeverity.Warning,
            true,
            _DirectSetReturnValueDescription);

        private static readonly DiagnosticDescriptor _DirectSetExceptionRule = new(
            IDs.METHOD_CONTEXT_DIRECT_SET_EXCEPTION,
            _DirectSetExceptionTitle,
            _DirectSetExceptionMessage,
            R.CATEGORY,
            DiagnosticSeverity.Warning,
            true,
            _DirectSetExceptionDescription);

        private static readonly DiagnosticDescriptor _InternalMethodRule = new(
            IDs.METHOD_CONTEXT_INTERNAL_METHOD,
            _InternalMethodTitle,
            _InternalMethodMessage,
            R.CATEGORY,
            DiagnosticSeverity.Warning,
            true,
            _InternalMethodDescription);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            _ReadonlyPropertyRule,
            _DirectSetReturnValueRule,
            _DirectSetExceptionRule,
            _InternalMethodRule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(compilationContext =>
            {
                var methodContextType = compilationContext.Compilation.GetTypeByMetadataName(METHOD_CONTEXT_FULLNAME);
                if (methodContextType == null) return;

                compilationContext.RegisterOperationAction(
                    opContext => AnalyzeAssignment(opContext, methodContextType),
                    OperationKind.SimpleAssignment,
                    OperationKind.CoalesceAssignment,
                    OperationKind.DeconstructionAssignment);

                compilationContext.RegisterOperationAction(
                    opContext => AnalyzeInvocation(opContext, methodContextType),
                    OperationKind.Invocation);
            });
        }

        private static void AnalyzeAssignment(OperationAnalysisContext context, INamedTypeSymbol methodContextType)
        {
            if (SymbolEqualityComparer.Default.Equals(context.ContainingSymbol?.ContainingType, methodContextType)) return;

            var assignment = (IAssignmentOperation)context.Operation;

            // Allow object initializers such as `new MethodContext { Method = ..., Arguments = ... }` for unit testing.
            if (assignment.Parent is IObjectOrCollectionInitializerOperation) return;

            InspectAssignmentTarget(context, assignment.Target, assignment.Syntax.GetLocation(), methodContextType);
        }

        private static void InspectAssignmentTarget(OperationAnalysisContext context, IOperation target, Location defaultLocation, INamedTypeSymbol methodContextType)
        {
            if (target is ITupleOperation tuple)
            {
                foreach (var element in tuple.Elements)
                {
                    InspectAssignmentTarget(context, element, element.Syntax.GetLocation(), methodContextType);
                }
                return;
            }

            if (target is not IPropertyReferenceOperation propertyRef) return;
            if (!SymbolEqualityComparer.Default.Equals(propertyRef.Property.ContainingType, methodContextType)) return;

            var propertyName = propertyRef.Property.Name;
            if (propertyName == "ReturnValue")
            {
                context.ReportDiagnostic(Diagnostic.Create(_DirectSetReturnValueRule, defaultLocation));
            }
            else if (propertyName == "Exception")
            {
                context.ReportDiagnostic(Diagnostic.Create(_DirectSetExceptionRule, defaultLocation));
            }
            else if (_ReadonlyProperties.Contains(propertyName))
            {
                context.ReportDiagnostic(Diagnostic.Create(_ReadonlyPropertyRule, defaultLocation, propertyName));
            }
        }

        private static void AnalyzeInvocation(OperationAnalysisContext context, INamedTypeSymbol methodContextType)
        {
            if (SymbolEqualityComparer.Default.Equals(context.ContainingSymbol?.ContainingType, methodContextType)) return;

            var invocation = (IInvocationOperation)context.Operation;
            if (!SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, methodContextType)) return;

            var methodName = invocation.TargetMethod.Name;
            if (_InternalMethods.Contains(methodName))
            {
                context.ReportDiagnostic(Diagnostic.Create(_InternalMethodRule, invocation.Syntax.GetLocation(), methodName));
            }
        }
    }
}
