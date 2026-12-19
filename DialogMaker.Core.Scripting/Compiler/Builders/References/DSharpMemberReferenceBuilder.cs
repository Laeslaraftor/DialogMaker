using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal abstract class DSharpMemberReferenceBuilder<T>(DSharpAssemblyReferencesBuilder builder, T memberInfo)
        : IDSharpTypeContainedMemberReference
        where T : IDSharpMemberInfo
    {
        public DSharpAssemblyReferencesBuilder Builder { get; } = builder;
        public bool IsLocal => Member.Assembly == Builder.Owner;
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

        public void Write(Stream stream)
        {
            if (IsLocal)
            {
                throw new InvalidOperationException($"Local reference for \"{Member}\" cannot be wrote");
            }

            WriteImpl(stream);
        }

        protected abstract void WriteImpl(Stream stream);

        #endregion
    }
}
