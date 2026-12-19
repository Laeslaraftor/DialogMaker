using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpParameterizedMemberReferenceFormattedData(DSharpTypeContainedMemberReferenceFormattedData Member,
                                                                           IReadOnlyList<IDSharpParameterReference> Parameters);
}
