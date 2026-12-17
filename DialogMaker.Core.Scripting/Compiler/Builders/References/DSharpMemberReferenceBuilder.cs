using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal abstract class DSharpMemberReferenceBuilder<T>(DSharpAssemblyReferencesBuilder builder, T memberInfo)
        : IDSharpTypeContainedMemberReference
        where T : IDSharpMemberInfo
    {
        public DSharpAssemblyReferencesBuilder Builder { get; } = builder;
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

                field ??= Builder.GetReference(declaringType).Reference as IDSharpTypeReference;

                return field;
            }
        }

        #region Controls

        public IDSharpMemberInfo Resolve() => Member;

        public virtual void Write(Stream stream)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}
