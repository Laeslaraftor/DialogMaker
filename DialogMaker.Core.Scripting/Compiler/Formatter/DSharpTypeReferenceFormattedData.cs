using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpTypeReferenceFormattedData(DSharpTypeContainedMemberReferenceFormattedData MemberData, 
                                                            string? Namespace,
                                                            int GenericTypesCount,
                                                            int GenericIndex,
                                                            IDSharpTypeReference? GenericTemplate,
                                                            IReadOnlyList<IDSharpTypeReference>? GenericParameters);
}
