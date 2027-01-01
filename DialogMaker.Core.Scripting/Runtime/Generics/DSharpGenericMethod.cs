using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericMethod(IDSharpGenericMemberRegistration registration, IDSharpMethodInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericCallableMember<IDSharpMethodInfo>(registration, genericTemplate, newDeclaringType), IDSharpMethodInfo, IDSharpMethodReference
    {
        public DSharpMethodType MethodType => GenericTemplate.MethodType;
        public bool IsVirtual => GenericTemplate.IsVirtual;
        public bool IsAbstract => GenericTemplate.IsAbstract;
        public bool IsSealed => GenericTemplate.IsSealed;
        public bool IsExtern => GenericTemplate.IsExtern;
        public IDSharpMethodBytecode? Bytecode
        {
            get
            {
                if (GenericTemplate.Bytecode == null)
                {
                    return null;
                }

                field ??= new DSharpGenericBytecode(_genericDeclaringType, GenericTemplate.Bytecode);

                return field;
            }
        }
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
        int IDSharpMethodReference.GenericParametersCount => GenericParameters.Count;

        private readonly IDSharpGenericType _genericDeclaringType = newDeclaringType;

        #region Controls

        public Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder assemblyBuilder, IDSharpType[] genericParameters)
        {
            throw new NotImplementedException();
        }

        public override string ToString() => DSharpMembersStringFormatter.MethodToString(this);

        protected override void WriteAsReference(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteMethod(assembly, this, stream);

        #endregion
    }
}
