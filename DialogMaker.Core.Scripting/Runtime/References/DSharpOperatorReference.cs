using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpOperatorReference(IDSharpAssembly assembly, DSharpOperatorReferenceFormattedData data)
                : DSharpParameterizedMemberReference(assembly, data.ParameterizedData), IDSharpOperatorReference
    {
        public DSharpOperatorType OperatorType { get; } = data.Type;
        public DSharpBinaryOperator? BinaryOperator { get; } = data.BinaryOperator;
        public DSharpUnaryOperator? UnaryOperator { get; } = data.UnaryOperator;

        #region Controls

        public override void Write(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteOperator(assembly, this, stream);

        public override string ToString()
        {
            string? extraOperator = null;

            if (BinaryOperator != null)
            {
                extraOperator = " " + BinaryOperator.Value.ToString().ToLower();
            }
            else if (UnaryOperator != null)
            {
                extraOperator = " " + UnaryOperator.Value.ToString().ToLower();
            }

            return $"{OperatorType.ToString().ToLower()}{extraOperator} {base.ToString()}";
        }

        #endregion
    }
}
