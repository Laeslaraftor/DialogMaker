using DialogMaker.Core.Scripting.Compiler.Builders;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal sealed class DSharpAssemblyData(IDSharpAssembly assembly)
        : IDSharpAssemblyMembersInfoProvider, IDSharpReferencesProvider
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>> Members { get; set; } = _emptyMembers;
        public IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>> GenericMemberReferences { get; set; } = _emptyReferences;
        public IReadOnlyList<IDSharpMemberReference> MemberReferences { get; set; } = _emptyMemberReferences;
        public ReadOnlyCollection<IDSharpMemberInfo> ExtraMembers
        {
            get
            {
                field ??= new(_extraMembers);
                return field;
            }
        }

        IDSharpAssembly IDSharpReferencesProvider.Owner => Assembly;

        private readonly Dictionary<IDSharpMemberInfo, IDSharpMemberReference> _references = [];
        private readonly Dictionary<IDSharpMemberInfo, DSharpMetadataToken> _memberTokens = [];
        private readonly List<IDSharpMemberInfo> _extraMembers = [];

        #region Controls

        public DSharpMetadataToken CreateToken(IDSharpMemberInfo memberInfo)
        {
            if (_memberTokens.TryGetValue(memberInfo, out var token))
            {
                return token;
            }
            if (Members.TryGetValue(memberInfo.MemberType, out var membersList))
            {
                var index = membersList.IndexOf(memberInfo);

                if (index != -1)
                {
                    token = new(memberInfo.MemberType, DSharpMetadataTokenMode.Local, false, index);
                    _memberTokens.Add(memberInfo, token);
                    return token;
                }
            }
            if (GenericMemberReferences.TryGetValue(memberInfo.MemberType, out var genericReferencesList))
            {
                for (int i = 0; i < genericReferencesList.Count; i++)
                {
                    var reference = genericReferencesList[i];

                    if (DSharpReferenceEqualityComparer.Equals(reference, memberInfo))
                    {
                        token = new(memberInfo.MemberType, DSharpMetadataTokenMode.Local, true, i);
                        _memberTokens.Add(memberInfo, token);
                        return token;
                    }
                }
            }

            for (int i = 0; i < MemberReferences.Count; i++)
            {
                var reference = MemberReferences[i];

                if (DSharpReferenceEqualityComparer.Equals(reference, memberInfo))
                {
                    token = new(memberInfo.MemberType, DSharpMetadataTokenMode.Reference, false, i);
                    _memberTokens.Add(memberInfo, token);
                    return token;
                }
            }
            if (memberInfo.Assembly == Assembly)
            {
                token = CreateToken(DSharpMetadataTokenMode.Local, _extraMembers.Count, memberInfo, isExtra: true);
                _extraMembers.Add(memberInfo);
            }
            else
            {
                CreateReferenceAndToken(memberInfo, out token);
            }

            return token;
        }

        public IDSharpMemberInfo GetMember(DSharpAssemblyMemberInfo assemblyMemberInfo)
        {
            if (!Members.TryGetValue(assemblyMemberInfo.MemberType, out var members))
            {
                throw new ArgumentException($"Assembly \"{Assembly}\" does not contains members with type \"{assemblyMemberInfo.MemberType}\"", nameof(assemblyMemberInfo));
            }

            return members[assemblyMemberInfo.Index];
        }
        public DSharpAssemblyMemberInfo GetMemberInfo(IDSharpMemberInfo memberInfo)
        {
            if (!Members.TryGetValue(memberInfo.MemberType, out var members))
            {
                throw new ArgumentException($"Assembly \"{Assembly}\" does not contains members with type \"{memberInfo.MemberType}\"", nameof(memberInfo));
            }

            var index = members.IndexOf(memberInfo);

            if (index == -1)
            {
                throw new ArgumentException($"Assembly \"{Assembly}\" does not contains \"{memberInfo}\"", nameof(memberInfo));
            }

            return new(memberInfo.MemberType, index);
        }

        public IDSharpMemberReference GetReference(IDSharpMemberInfo memberInfo)
        {
            if (_references.TryGetValue(memberInfo, out var reference))
            {
                return reference;
            }

            for (int i = 0; i < MemberReferences.Count; i++)
            {
                var currentReference = MemberReferences[i];

                if (DSharpReferenceEqualityComparer.Equals(currentReference, memberInfo))
                {
                    _references.Add(memberInfo, currentReference);
                    return currentReference;
                }
            }

            reference = CreateReferenceAndToken(memberInfo, out _);

            return reference;
        }

        public IDSharpMemberReference CreateReferenceAndToken(IDSharpMemberInfo memberInfo, out DSharpMetadataToken token)
        {
            var reference = DSharpAssemblyReferencesBuilder.CreateReference(this, memberInfo);
            token = CreateToken(DSharpMetadataTokenMode.Reference, _references.Count, memberInfo);
            _references.Add(memberInfo, reference);

            return reference;
        }
        public DSharpMetadataToken CreateToken(DSharpMetadataTokenMode mode, int index, IDSharpMemberInfo memberInfo, bool isExtra = false)
        {
            DSharpMetadataToken token = new(memberInfo.MemberType, mode, false, index, isExtra);
            _memberTokens.Add(memberInfo, token);

            return token;
        }

        #endregion

        #region Static

        private static readonly ReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>> _emptyMembers = new(new Dictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>());
        private static readonly ReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>> _emptyReferences = new(new Dictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>>());
        private static readonly ReadOnlyCollection<IDSharpMemberReference> _emptyMemberReferences = new([]);

        #endregion
    }
}
