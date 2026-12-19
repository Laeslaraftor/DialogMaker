using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpTypeContainedMemberReferenceFormattedData(DSharpMetadataTokenType MemberType,
                                                                           string Name,
                                                                           IDSharpTypeReference? DeclaringTypeReference);
}
