using Mono.Cecil;

namespace Rougamo.Fody.Contexts
{
    internal class AsyncFields : IStateMachineFields
    {
        public AsyncFields(
            FieldDefinition[] mos,
            FieldDefinition methodContext, FieldDefinition state,
            FieldDefinition builder, FieldDefinition? declaringThis,
            FieldDefinition awaiter, FieldDefinition? moAwaiter,
            FieldDefinition? result, FieldDefinition? innerException,
            FieldDefinition?[] parameters)
        {
            Mos = mos;
            MethodContext = methodContext;
            State = state;
            Builder = builder;
            Parameters = parameters;
            DeclaringThis = declaringThis;
            Awaiter = awaiter;
            MoAwaiter = moAwaiter ?? Awaiter;
            Result = result;
            InnerException = innerException;
        }

        public FieldDefinition[] Mos { get; }

        public FieldDefinition MethodContext { get; }

        public FieldDefinition State { get; }

        public FieldDefinition Builder { get; }

        public FieldDefinition?[] Parameters { get; }

        public FieldDefinition? DeclaringThis { get; set; }

        public FieldDefinition Awaiter { get; set; }

        public FieldDefinition MoAwaiter { get; set; }

        public FieldDefinition? Result { get; set; }

        public FieldDefinition? InnerException { get; }

        public void SetParameter(int index, FieldDefinition fieldDef)
        {
            Parameters[index] = fieldDef;
        }
    }
}
