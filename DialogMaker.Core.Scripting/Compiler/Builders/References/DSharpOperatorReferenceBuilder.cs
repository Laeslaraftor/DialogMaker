using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpOperatorReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpOperatorInfo operatorInfo)
        : DSharpParameterizedMemberReferenceBuilder<IDSharpOperatorInfo>(builder, operatorInfo), IDSharpOperatorReference
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Operator;
        public DSharpOperatorType OperatorType => Member.Type;
        public DSharpBinaryOperator? BinaryOperator => Member.BinaryOperator;
        public DSharpUnaryOperator? UnaryOperator => Member.UnaryOperator;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.WriteOperator(this, stream);
    }
}
