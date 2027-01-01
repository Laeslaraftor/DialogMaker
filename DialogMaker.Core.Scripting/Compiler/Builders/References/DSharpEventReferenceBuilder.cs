using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpEventReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpEventInfo eventInfo)
        : DSharpMemberReferenceBuilder<IDSharpEventInfo>(referencesProvider, eventInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Event;

        protected override void WriteImpl(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.Write(assembly, this, stream);
    }
}
