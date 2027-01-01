using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal class DSharpTypeContainedMemberReference(IDSharpAssembly currentAssembly, DSharpTypeContainedMemberReferenceFormattedData data)
        : IDSharpTypeContainedMemberReference
    {
        public DSharpMetadataTokenType MemberType { get; } = data.MemberType;
        public IDSharpAssemblyDescription Assembly { get; } = data.Assembly;
        public string Name { get; } = data.Name;
        public IDSharpTypeReference? DeclaringTypeReference { get; } = data.DeclaringTypeReference;

        protected readonly IDSharpAssembly CurrentAssembly = currentAssembly;

        private IDSharpMemberInfo? _member;

        #region Controls

        public IDSharpMemberInfo Resolve()
        {
            if (_member == null)
            {
                var assembly = Assembly.Resolve();
                _member = ResolveMember(assembly)
                    ?? throw new DSharpException($"Unable to resolve member \"{this}\" at \"{assembly}\"");
            }

            return _member;
        }
        public virtual void Write(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.Write(assembly, this, stream);

        public override string ToString()
        {
            if (DeclaringTypeReference != null)
            {
                return $"{DeclaringTypeReference}.{Name}";
            }

            return Name;
        }

        protected virtual IDSharpMemberInfo? ResolveMember(IDSharpAssembly assembly)
        {
            var declaringTypeReference = DeclaringTypeReference;

            if (declaringTypeReference != null)
            {
                var declaringTypeMember = declaringTypeReference.Resolve();

                if (declaringTypeMember is IDSharpType declaringType)
                {
                    var declaringTypeMembers = declaringType[MemberType];

                    for (int i = 0; i < declaringTypeMembers.Count; i++)
                    {
                        var memberInfo = declaringTypeMembers[i];

                        if (DSharpReferenceEqualityComparer.Equals(this, memberInfo))
                        {
                            return memberInfo;
                        }
                    }
                }
            }

            DSharpReferenceEqualityComparer.TryFindEquals(assembly, this, out var member);
            return member;
        }

        #endregion
    }
}
