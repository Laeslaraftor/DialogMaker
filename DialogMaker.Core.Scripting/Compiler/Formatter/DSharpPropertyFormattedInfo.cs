using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw property formatted information
    /// </summary>
    /// <param name="MemberInfo">Raw information about property as member</param>
    /// <param name="PropertyTypeToken">Token of value type that stored by property</param>
    /// <param name="OverridenPropertyToken">Token of property that was overriden by current</param>
    /// <param name="GetterMethodToken">Token of getter method</param>
    /// <param name="SetterMethodToken">Token of setter method</param>
    /// <param name="GetterAccessModifier">Access modifier for getter method</param>
    /// <param name="SetterAccessModifier">Access modifier for setter method</param>
    /// <param name="ReadWriteFlags">Flags that sets read/write access to property</param>
    /// <param name="VirtualFlags">Property virual flags</param>
    /// <param name="ImplementedPropertyTokens">Tokens of properties that was implemented by current</param>
    public record struct DSharpPropertyFormattedInfo(DSharpMemberFormattedInfo MemberInfo,
                                                     DSharpMetadataToken PropertyTypeToken,
                                                     DSharpMetadataToken? OverridenPropertyToken,
                                                     DSharpMetadataToken? GetterMethodToken,
                                                     DSharpMetadataToken? SetterMethodToken,
                                                     DSharpAccessModifier? GetterAccessModifier,
                                                     DSharpAccessModifier? SetterAccessModifier,
                                                     DSharpReadWriteFlags ReadWriteFlags,
                                                     DSharpVirtualMemberFlags VirtualFlags,
                                                     DSharpMetadataToken[] ImplementedPropertyTokens);
}
