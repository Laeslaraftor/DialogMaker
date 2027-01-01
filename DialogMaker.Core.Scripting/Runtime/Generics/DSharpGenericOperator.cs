using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericOperator(IDSharpGenericMemberRegistration registration, IDSharpOperatorInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericCallableMember<IDSharpOperatorInfo>(registration, genericTemplate, newDeclaringType), IDSharpOperatorInfo, IDSharpOperatorReference
    {
        public DSharpOperatorType Type => GenericTemplate.Type;
        public DSharpBinaryOperator? BinaryOperator => GenericTemplate.BinaryOperator;
        public DSharpUnaryOperator? UnaryOperator => GenericTemplate.UnaryOperator;
        public IDSharpMethodInfo Method => GetGenericMember(GenericTemplate.Method);
        public new IDSharpType ReturnType => base.ReturnType
            ?? throw new InvalidOperationException($"Operator \"{this}\" does not have return type, so it invalid");

        DSharpOperatorType IDSharpOperatorReference.OperatorType => Type;

        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.OperatorToString(this);

        protected override void WriteAsReference(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteOperator(assembly, this, stream);

        #endregion
    }
}
