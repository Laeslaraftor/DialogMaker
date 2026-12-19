using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpOperatorReferenceFormattedData(DSharpParameterizedMemberReferenceFormattedData ParameterizedData,
                                                                DSharpOperatorType Type,
                                                                DSharpBinaryOperator? BinaryOperator,
                                                                DSharpUnaryOperator? UnaryOperator);
}
