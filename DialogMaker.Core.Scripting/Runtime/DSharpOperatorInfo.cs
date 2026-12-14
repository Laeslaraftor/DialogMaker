using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpOperatorInfo(IDSharpAssembly assembly, DSharpCallableMemberFormattedInfo callableInfo)
        : DSharpCallableMember(assembly, callableInfo), IDSharpOperatorInfo
    {
        public abstract DSharpOperatorType Type { get; }
        public abstract DSharpBinaryOperator? BinaryOperator { get; }
        public abstract DSharpUnaryOperator? UnaryOperator { get; }
        public abstract IDSharpMethodInfo Method { get; }
        public override bool CanBeCalledDirectly => true;
        public new IDSharpType ReturnType => base.ReturnType
            ?? throw new DSharpException($"Operator \"{this}\" does not have return type which makes it invalid");

        #region Controls

        public override IEnumerable<IDSharpMethodInfo> GetMethods()
        {
            yield return Method;
        }

        #endregion
    }
}
