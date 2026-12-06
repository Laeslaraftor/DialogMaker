namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpReadOnlyParameterInfo(IDSharpAssembly assembly, string name, IDSharpType type, DSharpMethodParameterMode mode, DSharpPresetValue? defaultValue)
        : DSharpParameterInfo(assembly)
    {
        public override string Name { get; } = name;
        public override IDSharpType Type { get; } = type;
        public override DSharpMethodParameterMode Mode { get; } = mode;
        public override DSharpPresetValue? DefaultValue { get; } = defaultValue;
    }
}
