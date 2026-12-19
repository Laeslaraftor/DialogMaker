using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpIndexerReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpIndexerInfo indexerInfo)
        : DSharpParameterizedMemberReferenceBuilder<IDSharpIndexerInfo>(builder, indexerInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Indexer;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.WriteParameterized(this, stream);
    }
}
