namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpExternalMembersRegistration(IDSharpAssembly assembly) : IDSharpGenericMemberRegistration
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public IDSharpMemberInfo this[DSharpMetadataToken token] => _members[(int)token.Type]?[token.Index]
            ?? throw new ArgumentException($"Member with token \"{token}\" not found", nameof(token));
        public IReadOnlyList<IDSharpType> Types
        {
            get
            {
                var typesList = _members[(int)DSharpMetadataTokenType.TypeDefinition];

                if (typesList == null)
                {
                    typesList = [];
                    _members[(int)DSharpMetadataTokenType.TypeDefinition] = typesList;
                }

                field ??= new CastList<IDSharpMemberInfo, IDSharpType>(typesList, static m => (IDSharpType)m);
                return field;
            }
        }

        private readonly List<IDSharpMemberInfo>?[] _members = new List<IDSharpMemberInfo>[DSharpMetadataTokenTypeHelper.Values.Length];
        private readonly Dictionary<IDSharpMemberInfo, DSharpMetadataToken> _memberTokens = [];
#if NET9_0_OR_GREATER
        private readonly Lock _lock = new();
#else
        private readonly object _lock = new();
#endif

        public DSharpMetadataToken Register(IDSharpMemberInfo memberInfo)
        {
            lock (_lock)
            {
                if (_memberTokens.TryGetValue(memberInfo, out var token))
                {
                    return token;
                }

                var members = _members[(int)memberInfo.MemberType];

                if (members == null)
                {
                    members = [];
                    _members[(int)memberInfo.MemberType] = members;
                }

                var index = members.Count;
                members.Add(memberInfo);
                token = new(memberInfo.MemberType, DSharpMetadataTokenMode.Local, true, index);
                _memberTokens.Add(memberInfo, token);

                return token;
            }
        }
    }
}
