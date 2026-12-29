using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpTypeReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpType type)
        : DSharpMemberReferenceBuilder<IDSharpType>(referencesProvider, type), IDSharpTypeReference
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.TypeDefinition;
        public string? Namespace => Member.Namespace;
        public int GenericTypesCount => Member.GenericTypes.Count;
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters
        {
            get
            {
                if (Member.GenericParameters.Count == 0)
                {
                    return null;
                }

                field ??= new DSharpTypeReferenceBuildersList(ReferencesProvider, Member.GenericParameters);

                return field;
            }
        }

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.WriteType(ReferencesProvider.Owner, this, stream);
    }
}
