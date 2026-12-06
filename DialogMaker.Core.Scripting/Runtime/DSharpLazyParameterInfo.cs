namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyParameterInfo(IDSharpAssembly assembly, string name, DSharpMetadataToken typeToken, DSharpMethodParameterMode mode, DSharpPresetValue? defaultValue)
        : DSharpParameterInfo(assembly)
    {
        public override string Name { get; } = name;
        public override IDSharpType Type
        {
            get
            {
                field ??= Assembly.GetMember<IDSharpType>(typeToken);
                return field;
            }
        }
        public override DSharpMethodParameterMode Mode { get; } = mode;
        public override DSharpPresetValue? DefaultValue { get; } = defaultValue;
    }
}
