using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpIndexerReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpIndexerInfo indexerInfo)
        : DSharpParameterizedMemberReferenceBuilder<IDSharpIndexerInfo>(referencesProvider, indexerInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Indexer;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.WriteParameterized(ReferencesProvider.Owner, this, stream);
    }
}
