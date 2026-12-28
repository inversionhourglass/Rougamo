using Mono.Cecil;

namespace Rougamo.Fody.Contexts
{
    internal class IteratorFields(
        FieldDefinition[] mos, FieldDefinition methodContext,
        FieldDefinition state, FieldDefinition current,
        FieldDefinition? initialThreadId, FieldDefinition? recordedReturn,
        FieldDefinition? declaringThis, FieldDefinition? transitDeclaringThis, FieldDefinition iterator,
        FieldDefinition?[] transitParameters, FieldDefinition?[] parameters) : IIteratorFields
    {
        public FieldDefinition[] Mos { get; } = mos;

        public FieldDefinition MethodContext { get; } = methodContext!;

        public FieldDefinition State { get; } = state!;

        public FieldDefinition Current { get; } = current!;

        // 当方法返回值直接是 IEnumerator 时，记录初始线程 ID 和返回值，否则不记录
        public FieldDefinition? InitialThreadId { get; } = initialThreadId;

        public FieldDefinition? RecordedReturn { get; } = recordedReturn;

        public FieldDefinition?[] TransitParameters { get; set; } = transitParameters;

        public FieldDefinition?[] Parameters { get; } = parameters;

        public FieldDefinition? DeclaringThis { get; set; } = declaringThis;

        public FieldDefinition? TransitDeclaringThis { get; } = transitDeclaringThis;

        public FieldDefinition Iterator { get; set; } = iterator!;

        public void SetParameter(int index, FieldDefinition fieldDef)
        {
            Parameters[index] = fieldDef;
        }
    }
}
