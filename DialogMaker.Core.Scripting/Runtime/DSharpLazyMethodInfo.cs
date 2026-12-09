using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyMethodInfo(IDSharpAssembly assembly, DSharpMethodFormattedInfo methodInfo) 
        : DSharpMethodInfo(assembly, methodInfo.CallableInfo)
    {
        public override DSharpMethodType MethodType { get; } = methodInfo.MethodType;
        public override IDSharpMethodInfo? OverrideMethod => OverridenCallable as IDSharpMethodInfo;
        public override bool IsVirtual { get; } = methodInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Virtual);
        public override bool IsAbstract { get; } = methodInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Abstract);
        public override bool IsSealed { get; } = methodInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Sealed);
        public override bool IsExtern { get; } = methodInfo.IsExtern;
        public override IDSharpMethodBytecode? Bytecode
        {
            get
            {
                if (methodInfo.Bytecode == null)
                {
                    return null;
                }

                field ??= new DSharpBytecode(this, methodInfo.Bytecode);
                return field;
            }
        }
        public override IReadOnlyList<IDSharpMethodInfo> ImplementedMethods => GetMembers(methodInfo.ImplementedMethodTokens, ref field);


        #region Controls

        public override Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder assemblyBuilder, IDSharpType[] genericParameters)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}
