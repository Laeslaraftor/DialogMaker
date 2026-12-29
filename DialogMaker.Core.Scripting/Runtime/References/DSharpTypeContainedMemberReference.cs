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
                var assembly = CurrentAssembly.Resolve();
                _member = ResolveMember(assembly)
                    ?? throw new DSharpException($"Unable to resolve member \"{this}\" at \"{assembly}\"");
            }

            return _member;
        }
        public virtual void Write(Stream stream) => DSharpReferenceFormatter.Write(CurrentAssembly, this, stream);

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
                var delcaringType = (IDSharpType)declaringTypeReference.Resolve();

                foreach (var memberInfo in delcaringType[MemberType])
                {
                    if (DSharpReferenceEqualityComparer.Equals(this, memberInfo))
                    {
                        return memberInfo;
                    }
                }
            }

            DSharpReferenceEqualityComparer.TryFindEquals(assembly, this, out var member);
            return member;
        }

        #endregion
    }
}
