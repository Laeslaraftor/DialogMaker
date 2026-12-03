using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpEventReferenceBuilder(IDSharpEventInfo eventInfo)
        : DSharpMemberReferenceBuilder<IDSharpEventInfo>(eventInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Event;
    }
}
