using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpOperatorReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpOperatorInfo operatorInfo)
        : DSharpParameterizedMemberReferenceBuilder<IDSharpOperatorInfo>(referencesProvider, operatorInfo), IDSharpOperatorReference
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Operator;
        public DSharpOperatorType OperatorType => Member.Type;
        public DSharpBinaryOperator? BinaryOperator => Member.BinaryOperator;
        public DSharpUnaryOperator? UnaryOperator => Member.UnaryOperator;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.WriteOperator(ReferencesProvider.Owner, this, stream);
    }
}
