using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpLocalTypeReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpType type)
        : DSharpLocalMemberReferenceBuilder(referencesProvider, type), IDSharpTypeReference
    {
        public string? Namespace => type.Namespace;
        public int GenericTypesCount => type.GenericTypes.Count;
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters
        {
            get
            {
                if (type.GenericParameters.Count == 0)
                {
                    return null;
                }

                field ??= new DSharpTypeReferenceBuildersList(ReferencesProvider, type.GenericParameters);

                return field;
            }
        }
    }
}
