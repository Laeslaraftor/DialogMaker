using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal abstract class DSharpMemberReferenceBuilder<T>(IDSharpReferencesProvider referencesProvider, T memberInfo)
        : IDSharpTypeContainedMemberReference
        where T : IDSharpMemberInfo
    {
        public IDSharpReferencesProvider ReferencesProvider { get; } = referencesProvider;
        public IDSharpAssemblyDescription Assembly => Member.Assembly;
        public bool IsLocal => Member.Assembly == ReferencesProvider.Owner;
        public T Member { get; } = memberInfo;
        public string Name => Member.Name;
        public abstract DSharpMetadataTokenType MemberType { get; }
        public IDSharpTypeReference? DeclaringTypeReference
        {
            get
            {
                var declaringType = Member.DeclaringType;

                if (declaringType == null)
                {
                    return null;
                }

                field ??= ReferencesProvider.GetReference(declaringType) as IDSharpTypeReference;

                return field;
            }
        }

        #region Controls

        public IDSharpMemberInfo Resolve() => Member;

        public void Write(IDSharpAssembly assembly, Stream stream)
        {
            if (IsLocal)
            {
                throw new InvalidOperationException($"Local reference for \"{Member}\" cannot be wrote");
            }

            WriteImpl(assembly, stream);
        }

        protected abstract void WriteImpl(IDSharpAssembly assembly, Stream stream);

        #endregion
    }
}
