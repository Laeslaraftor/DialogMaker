using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyOperatorInfo(IDSharpAssembly assembly, DSharpOperatorFormattedInfo operatorInfo)
        : DSharpOperatorInfo(assembly, operatorInfo.CallableInfo)
    {
        public override DSharpOperatorType Type { get; } = operatorInfo.OperatorType;
        public override DSharpBinaryOperator? BinaryOperator { get; } = operatorInfo.BinaryOperator;
        public override DSharpUnaryOperator? UnaryOperator { get; } = operatorInfo.UnaryOperator;
        public override IDSharpMethodInfo Method => GetMember(operatorInfo.MethodToken, ref field);
    }
}
