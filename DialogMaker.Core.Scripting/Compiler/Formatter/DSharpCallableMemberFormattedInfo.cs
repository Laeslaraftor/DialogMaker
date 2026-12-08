using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw callable member formatted information
    /// </summary>
    /// <param name="MemberInfo">Formatted information about callable member as default member</param>
    /// <param name="ReturnTypeToken">Metadata token of returning value type</param>
    /// <param name="OverridenCallableToken">Metadata token of member that was overriden by current</param>
    /// <param name="Parameters">Member calling parameter</param>
    /// <param name="GenericParameters">Array of metadata tokens of generic types</param>
    /// <param name="Methods">Array of metadata tokens of methods that represents current callable member</param>
    public record struct DSharpCallableMemberFormattedInfo(DSharpMemberFormattedInfo MemberInfo,
                                                           DSharpMetadataToken? ReturnTypeToken,
                                                           DSharpMetadataToken? OverridenCallableToken,
                                                           IDSharpParameterInfo[] Parameters,
                                                           DSharpMetadataToken[] GenericParameters,
                                                           DSharpMetadataToken[] Methods);
}
