using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw operator formatted information
    /// </summary>
    /// <param name="CallableInfo">Callable operator information</param>
    /// <param name="OperatorType">Type of operator</param>
    /// <param name="BinaryOperator">Binary operator type</param>
    /// <param name="UnaryOperator">Unary operator type</param>
    /// <param name="MethodToken">Metadata token of method that represents current operator</param>
    public record struct DSharpOperatorFormattedInfo(DSharpCallableMemberFormattedInfo CallableInfo,
                                                     DSharpOperatorType OperatorType,
                                                     DSharpBinaryOperator? BinaryOperator,
                                                     DSharpUnaryOperator? UnaryOperator,
                                                     DSharpMetadataToken MethodToken);
}
