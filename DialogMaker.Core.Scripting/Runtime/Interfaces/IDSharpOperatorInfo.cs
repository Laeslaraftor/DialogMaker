namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# operator
    /// </summary>
    public interface IDSharpOperatorInfo : IDSharpMemberInfo, IDSharpCallableMember
    {
        /// <summary>
        /// Type of operator
        /// </summary>
        public DSharpOperatorType Type { get; }
        /// <summary>
        /// Binary operator that implements by this operator
        /// </summary>
        public DSharpBinaryOperator? BinaryOperator { get; }
        /// <summary>
        /// Unary operator that implements by this operator
        /// </summary>
        public DSharpUnaryOperator? UnaryOperator { get; }
        /// <summary>
        /// Operator method
        /// </summary>
        public IDSharpMethodInfo Method { get; }
        /// <summary>
        /// Type that returns by current operator
        /// </summary>
        public new IDSharpType ReturnType { get; }

        /// <summary>
        /// Get parameters of this operator
        /// </summary>
        /// <returns>Array of parameters</returns>
        public new IDSharpParameterInfo[] GetParameters();
    }
}
