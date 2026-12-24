using DialogMaker.Core.Scripting.Compiler.Builders;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericMethod(IDSharpGenericMemberRegistration registration, IDSharpMethodInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericCallableMember<IDSharpMethodInfo>(registration, genericTemplate, newDeclaringType), IDSharpMethodInfo
    {
        public DSharpMethodType MethodType => GenericTemplate.MethodType;
        public bool IsVirtual => GenericTemplate.IsVirtual;
        public bool IsAbstract => GenericTemplate.IsAbstract;
        public bool IsSealed => GenericTemplate.IsSealed;
        public bool IsExtern => GenericTemplate.IsExtern;
        public IDSharpMethodBytecode? Bytecode => throw new NotImplementedException();
        public IReadOnlyList<IDSharpMethodInfo> ImplementedMethods
        {
            get
            {
                field ??= new DSharpGenericImplementedMembersList<IDSharpMethodInfo>(this, GenericTemplate.ImplementedMethods);
                return field;
            }
        }
        public IDSharpMethodInfo? OverrideMethod => GenericTemplate.OverrideMethod;
        public IDSharpOverridableMember? OverridenMember => GenericTemplate.OverridenMember;

        #region Controls

        public Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder assemblyBuilder, IDSharpType[] genericParameters)
        {
            throw new NotImplementedException();
        }

        public override string ToString() => DSharpMembersStringFormatter.MethodToString(this);

        #endregion
    }
}
