using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal class DSharpTypeContainedMemberReference(IDSharpAssembly assembly, DSharpTypeContainedMemberReferenceFormattedData data) 
        : IDSharpTypeContainedMemberReference
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public DSharpMetadataTokenType MemberType { get; } = data.MemberType;
        public string AssemblyName { get; } = data.AssemblyName;
        public string Name { get; } = data.Name;
        public IDSharpTypeReference? DeclaringTypeReference { get; } = data.DeclaringTypeReference;

        private IDSharpMemberInfo? _member;

        #region Controls

        public IDSharpMemberInfo Resolve()
        {
            if (_member == null &&
                !DSharpReferenceEqualityComparer.TryFindEquals(Assembly, this, out _member))
            {
                throw new DSharpException($"Unable to resolve member \"{this}\" at \"{Assembly}\"");
            }

            return _member;
        }
        public virtual void Write(Stream stream) => DSharpReferenceFormatter.Write(this, stream);

        public override string ToString()
        {
            if (DeclaringTypeReference != null)
            {
                return $"{DeclaringTypeReference}.{Name}";
            }

            return Name;
        }

        #endregion
    }
}
