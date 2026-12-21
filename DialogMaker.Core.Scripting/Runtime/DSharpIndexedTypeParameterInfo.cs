namespace DialogMaker.Core.Scripting.Runtime
{
    internal sealed class DSharpIndexedTypeParameterInfo(IDSharpAssembly assembly, string name, int typeTokenIndex, IReadOnlyList<DSharpMetadataToken> typeTokensList, DSharpMethodParameterMode mode, DSharpPresetValue? defaultValue)
        : DSharpParameterInfo(assembly)
    {
        public override string Name { get; } = name;
        public override IDSharpType Type
        {
            get
            {
                var token = typeTokensList[typeTokenIndex];

                if (field == null || _lastTypeToken != token)
                {
                    field = Assembly.GetMember<IDSharpType>(token);
                    _lastTypeToken = token;
                }

                return field;
            }
        }
        public override DSharpMethodParameterMode Mode { get; } = mode;
        public override DSharpPresetValue? DefaultValue { get; } = defaultValue;

        private DSharpMetadataToken? _lastTypeToken;
    }
}
