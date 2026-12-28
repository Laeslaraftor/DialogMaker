using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal abstract class DSharpParameterizedMemberReferenceBuilder<T>(IDSharpReferencesProvider referencesProvider, T memberInfo)
        : DSharpMemberReferenceBuilder<T>(referencesProvider, memberInfo), IDSharpParameterizedMemberReference
        where T : IDSharpCallableMember
    {
        public IReadOnlyList<IDSharpParameterReference> Parameters
        {
            get
            {
                field ??= new DSharpParameterReferenceBuildersList(ReferencesProvider, Member.Parameters);
                return field;
            }
        }
    }
}
