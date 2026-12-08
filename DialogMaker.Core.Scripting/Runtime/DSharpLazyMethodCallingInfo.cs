namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyMethodCallingInfo(IDSharpAssembly assembly, DSharpMetadataToken callableToken, DSharpMetadataToken[] parameterTokens, KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[] genericParameterTokens) : DSharpMethodCallingInfo
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public override IDSharpCallableMember Callable
        {
            get
            {
                field ??= Assembly.GetMember<IDSharpCallableMember>(callableToken);
                return field;
            }
        }
        public override IReadOnlyList<IDSharpType> Parameters
        {
            get
            {
                field ??= DSharpLazyMembersReadOnlyList<IDSharpType>.Create(Assembly, parameterTokens);
                return field;
            }
        }
        public override IReadOnlyDictionary<IDSharpType, IDSharpType> GenericParameters
        {
            get
            {
                field ??= DSharpLazyMembersReadOnlyDictionary<IDSharpType, IDSharpType>.Create(Assembly, genericParameterTokens);
                return field;
            }
        }
    }
}
