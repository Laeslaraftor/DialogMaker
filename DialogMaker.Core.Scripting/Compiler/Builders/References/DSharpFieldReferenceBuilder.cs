using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpFieldReferenceBuilder(IDSharpFieldInfo fieldInfo) 
        : DSharpMemberReferenceBuilder<IDSharpFieldInfo>(fieldInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Field;
    }
}
