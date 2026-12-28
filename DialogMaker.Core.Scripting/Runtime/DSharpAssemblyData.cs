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

        IDSharpAssembly IDSharpReferencesProvider.Owner => Assembly;

        private readonly Dictionary<IDSharpMemberInfo, IDSharpMemberReference> _references = [];

        #region Controls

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

            reference = DSharpAssemblyReferencesBuilder.CreateReference(this, memberInfo);
            _references.Add(memberInfo, reference);

            return reference;
        }

        #endregion

        #region Static

        private static readonly ReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>> _emptyMembers = new(new Dictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>());
        private static readonly ReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>> _emptyReferences = new(new Dictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>>());
        private static readonly ReadOnlyCollection<IDSharpMemberReference> _emptyMemberReferences = new([]);

        #endregion
    }
}
