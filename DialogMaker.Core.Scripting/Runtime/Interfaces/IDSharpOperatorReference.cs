namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# operator
    /// </summary>
    public interface IDSharpOperatorReference : IDSharpParameterizedMemberReference
    {
        /// <summary>
        /// Referenced operation type
        /// </summary>
        public DSharpOperatorType OperatorType { get; }
        /// <summary>
        /// Referenced binary operator type. Not null when <see cref="OperatorType"/> is <see cref="DSharpOperatorType.Binary"/>
        /// </summary>
        public DSharpBinaryOperator? BinaryOperator { get; }
        /// <summary>
        /// Referenced binary operator type. Not null when <see cref="OperatorType"/> is <see cref="DSharpOperatorType.Unary"/>
        /// </summary>
        public DSharpUnaryOperator? UnaryOperator { get; }
    }
}
