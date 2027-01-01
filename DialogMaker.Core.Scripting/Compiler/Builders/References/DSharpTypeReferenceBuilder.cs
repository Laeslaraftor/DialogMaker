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
        public int GenericIndex
        {
            get
            {
                if (Member.IsGeneric)
                {
                    var index = -1;

                    if (Member.DeclaringType != null)
                    {
                        index = Member.DeclaringType.GenericTypes.IndexOf(Member);
                    }
                    if (index == -1)
                    {
                        index = Member.Assembly.MembersInfoProvider.GetMemberInfo(Member).Index;
                    }

                    return index;
                }

                return -1;
            }
        }
        public IDSharpTypeReference? GenericTemplate
        {
            get
            {
                if (Member.GenericTemplate == null)
                {
                    return null;
                }

                field ??= (IDSharpTypeReference)ReferencesProvider.GetReference(Member.GenericTemplate);

                return field;
            }
        }

        protected override void WriteImpl(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteType(assembly, this, stream);
    }
}
