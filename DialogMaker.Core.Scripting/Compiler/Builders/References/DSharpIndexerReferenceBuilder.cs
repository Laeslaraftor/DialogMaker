using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpIndexerReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpIndexerInfo indexerInfo)
        : DSharpParameterizedMemberReferenceBuilder<IDSharpIndexerInfo>(builder, indexerInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Indexer;
    }
}
