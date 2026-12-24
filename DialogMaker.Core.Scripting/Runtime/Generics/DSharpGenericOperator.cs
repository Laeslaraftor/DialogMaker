namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericOperator(IDSharpGenericMemberRegistration registration, IDSharpOperatorInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericCallableMember<IDSharpOperatorInfo>(registration, genericTemplate, newDeclaringType), IDSharpOperatorInfo
    {
        public DSharpOperatorType Type => GenericTemplate.Type;
        public DSharpBinaryOperator? BinaryOperator => GenericTemplate.BinaryOperator;
        public DSharpUnaryOperator? UnaryOperator => GenericTemplate.UnaryOperator;
        public IDSharpMethodInfo Method => GetGenericMember(GenericTemplate.Method);
        public new IDSharpType ReturnType => base.ReturnType
            ?? throw new InvalidOperationException($"Operator \"{this}\" does not have return type, so it invalid");

        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.OperatorToString(this);

        #endregion
    }
}
