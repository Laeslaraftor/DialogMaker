using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw member formatted information
    /// </summary>
    /// <param name="MetadataType">Type of member that describes current data</param>
    /// <param name="Access">Member access modifier</param>
    /// <param name="Name">Member name</param>
    /// <param name="Flags">Member flags</param>
    /// <param name="DeclaringTypeToken">Metadata token of type that contains described member</param>
    /// <param name="Attributes">Attributes that attached to current member</param>
    public record struct DSharpMemberFormattedInfo(DSharpMetadataTokenType MetadataType, 
                                                   DSharpAccessModifier Access, 
                                                   string Name, 
                                                   DSharpMemberFlags Flags, 
                                                   DSharpMetadataToken? DeclaringTypeToken,
                                                   DSharpAttributeData[] Attributes);
}
