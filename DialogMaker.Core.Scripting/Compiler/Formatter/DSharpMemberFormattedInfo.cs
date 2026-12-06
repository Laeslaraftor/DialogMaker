using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpMemberFormattedInfo(DSharpMetadataTokenType MetadataType, 
                                                     DSharpAccessModifier Access, 
                                                     string Name, 
                                                     DSharpMemberFlags Flags, 
                                                     DSharpAttributeData[] Attributes);
}
