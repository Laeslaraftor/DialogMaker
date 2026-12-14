using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw event formatted information
    /// </summary>
    /// <param name="MemberInfo">Information about event as member</param>
    /// <param name="EventTypeToken">Metadata token of event delegate type</param>
    /// <param name="AddMethodToken">Metadata token of subsribtion method</param>
    /// <param name="RemoveMethodToken">Metadata token of unsubsribtion method</param>
    /// <param name="HandlersFieldToken">Metadata token of field that stores event handlers</param>
    /// <param name="ImplementedEventTokens">Array of metadata tokens of events that was implemented by current</param>
    public record struct DSharpEventFormattedInfo(DSharpMemberFormattedInfo MemberInfo,
                                                  DSharpMetadataToken EventTypeToken,
                                                  DSharpMetadataToken AddMethodToken,
                                                  DSharpMetadataToken RemoveMethodToken,
                                                  DSharpMetadataToken? HandlersFieldToken,
                                                  DSharpMetadataToken[] ImplementedEventTokens);
}
