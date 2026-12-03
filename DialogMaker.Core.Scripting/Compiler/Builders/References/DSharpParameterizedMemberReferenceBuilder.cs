using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal abstract class DSharpParameterizedMemberReferenceBuilder<T>(DSharpAssemblyReferencesBuilder builder, T memberInfo)
        : DSharpMemberReferenceBuilder<T>(builder, memberInfo), IDSharpParameterizedMemberReference
        where T : IDSharpCallableMember
    {
        public IReadOnlyList<IDSharpParameterReference> Parameters
        {
            get
            {
                field ??= new DSharpParameterReferenceBuildersList(Builder, Member.Parameters);
                return field;
            }
        }
    }
}
