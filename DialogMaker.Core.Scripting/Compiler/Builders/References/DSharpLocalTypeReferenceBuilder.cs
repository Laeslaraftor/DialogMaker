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
        public int GenericIndex
        {
            get
            {
                if (type.IsGeneric)
                {
                    var index = -1;

                    if (type.DeclaringType != null)
                    {
                        index = type.DeclaringType.GenericTypes.IndexOf(type);
                    }
                    if (index == -1)
                    {
                        index = type.Assembly.MembersInfoProvider.GetMemberInfo(type).Index;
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
    }
}
