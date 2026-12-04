using DialogMaker.Core.Scripting.Compiler.Builders;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpMethodInfo : DSharpMemberInfo, IDSharpMethodInfo
    {
        public IDSharpType? ReturnType => throw new NotImplementedException();

        public bool IsVirtual => throw new NotImplementedException();

        public bool IsSealed => throw new NotImplementedException();

        public DSharpMethodType MethodType => throw new NotImplementedException();

        public IDSharpMethodInfo? OverrideMethod => throw new NotImplementedException();

        public bool IsAbstract => throw new NotImplementedException();

        public bool IsExtern => throw new NotImplementedException();

        public IDSharpMethodBytecode? Bytecode => throw new NotImplementedException();

        public int ParametersCount => throw new NotImplementedException();

        public int GenericParametersCount => throw new NotImplementedException();

        public IDSharpCallableMember? OverridenCallable => throw new NotImplementedException();

        public bool CanBeCalledDirectly => throw new NotImplementedException();

        public IDSharpOverridableMember? OverridenMember => throw new NotImplementedException();

        public IReadOnlyList<IDSharpParameterInfo> Parameters => throw new NotImplementedException();

        public IReadOnlyList<IDSharpType> GenericParameters => throw new NotImplementedException();

        public void CopyBytecodeTo(DSharpBytecodeBuilder builder)
        {
            throw new NotImplementedException();
        }

        public IDSharpType[] GetGenericParameters()
        {
            throw new NotImplementedException();
        }

        public IDSharpMethodInfo[] GetImplementedMethods()
        {
            throw new NotImplementedException();
        }

        public IEnumerable<IDSharpMethodInfo> GetMethods()
        {
            throw new NotImplementedException();
        }

        public IDSharpParameterInfo[] GetParameters()
        {
            throw new NotImplementedException();
        }

        public Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder assemblyBuilder, IDSharpType[] genericParameters)
        {
            throw new NotImplementedException();
        }
    }
}
