using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw method formatted information
    /// </summary>
    /// <param name="CallableInfo">Raw information about method as callable</param>
    /// <param name="MethodType">Type of method</param>
    /// <param name="VirtualFlags">Method virtualization flags</param>
    /// <param name="IsExtern">Is extern method</param>
    /// <param name="ImplementedMethodTokens">Array of metadata tokens of methods that implemented by current method</param>
    /// <param name="ReplacedTypesByGenericParameters">Members tokens where key is original member and value is replaced member</param>
    /// <param name="Bytecode">Bytecode</param>
    public record struct DSharpMethodFormattedInfo(DSharpCallableMemberFormattedInfo CallableInfo,
                                                   DSharpMethodType MethodType,
                                                   DSharpVirtualMemberFlags VirtualFlags,
                                                   bool IsExtern,
                                                   DSharpMetadataToken[] ImplementedMethodTokens,
                                                   KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[] ReplacedTypesByGenericParameters,
                                                   byte[]? Bytecode);
}