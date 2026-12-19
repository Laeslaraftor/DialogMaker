using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpEventReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpEventInfo eventInfo)
        : DSharpMemberReferenceBuilder<IDSharpEventInfo>(builder, eventInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Event;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.Write(this, stream);
    }
}
