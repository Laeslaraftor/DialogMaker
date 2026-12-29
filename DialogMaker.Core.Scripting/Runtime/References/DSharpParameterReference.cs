namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpParameterReference(IDSharpAssemblyDescription assembly, DSharpMethodParameterMode mode, IDSharpTypeReference typeReference)
        : IDSharpParameterReference
    {
        public DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Parameter;
        public DSharpMethodParameterMode Mode { get; } = mode;
        public IDSharpTypeReference TypeReference { get; } = typeReference;
        public IDSharpAssemblyDescription Assembly { get; } = assembly;

        #region Controls

        public override string ToString()
        {
            if (Mode == DSharpMethodParameterMode.Default)
            {
                return TypeReference.ToString() ?? base.ToString() ?? "Invalid parameter reference";
            }

            return $"{Mode.ToString().ToLower()} {TypeReference}";
        }

        #endregion
    }
}
