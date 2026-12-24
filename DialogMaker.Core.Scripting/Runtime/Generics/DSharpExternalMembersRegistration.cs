namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpExternalMembersRegistration(IDSharpAssembly assembly) : IDSharpGenericMemberRegistration
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public IDSharpMemberInfo this[DSharpMetadataToken token] => _members[token.Type][token.Index];

        private readonly Dictionary<DSharpMetadataTokenType, List<IDSharpMemberInfo>> _members = [];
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
                if (!_members.TryGetValue(memberInfo.MemberType, out var members))
                {
                    members = [];
                    _members.Add(memberInfo.MemberType, members);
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
