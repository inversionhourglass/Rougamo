namespace Rougamo.Analyzers
{
    public static class IDs
    {
        public const string OBSOLETED_IMO_PATTERN = "RGM0501";
        public const string OBSOLETED_IMO_PATTERN_FLEXIBLE = "RGM0502";
        public const string OBSOLETED_IMO_FLAGS = "RGM0503";
        public const string OBSOLETED_IMO_FLAGS_FLEXIBLE = "RGM0504";
        public const string OBSOLETED_IMO_ORDER_FLEXIBLE = "RGM0505";
        public const string OBSOLETED_IMO_FEATURES = "RGM0506";
        public const string OBSOLETED_IMO_OMITS = "RGM0507";
        public const string OBSOLETED_IMO_FORCESYNC = "RGM0508";

        public const string LIFETIME_UNEXPECTED_ARGUMENTS = "RGM0520";
        public const string LIFETIME_UNEXPECTED_PROPERTY = "RGM0521";
        public const string LIFETIME_STRUCT_UNSUPPORTED = "RGM0522";

        public const string METHOD_CONTEXT_READONLY_PROPERTY = "RGM0530";
        public const string METHOD_CONTEXT_DIRECT_SET_RETURN_VALUE = "RGM0531";
        public const string METHOD_CONTEXT_DIRECT_SET_EXCEPTION = "RGM0532";
        public const string METHOD_CONTEXT_INTERNAL_METHOD = "RGM0533";
    }
}
