using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpCallableMember(IDSharpAssembly assembly, DSharpCallableMemberFormattedInfo callableInfo)
        : DSharpMemberInfo(assembly, callableInfo.MemberInfo), IDSharpCallableMember, IDSharpOverridableMember
    {
        public IDSharpType? ReturnType => GetMember(callableInfo.ReturnTypeToken, ref field);
        public IDSharpCallableMember? OverridenCallable => GetMember(callableInfo.OverridenCallableToken, ref field);
        public abstract bool CanBeCalledDirectly { get; }
        public IReadOnlyList<IDSharpParameterInfo> Parameters
        {
            get
            {
                field ??= [.. callableInfo.Parameters];
                return field;
            }
        }
        public IReadOnlyList<IDSharpType> GenericParameters => GetMembers(callableInfo.GenericParameters, ref field);

        int IDSharpCallableMember.ParametersCount => Parameters.Count;
        int IDSharpCallableMember.GenericParametersCount => GenericParameters.Count;
        IDSharpOverridableMember? IDSharpOverridableMember.OverridenMember => OverridenCallable as IDSharpOverridableMember;

        private IReadOnlyList<IDSharpMethodInfo> Methods => GetMembers(callableInfo.Methods, ref field);


        #region Controls

        public virtual IEnumerable<IDSharpMethodInfo> GetMethods() => Methods;

        IDSharpParameterInfo[] IDSharpCallableMember.GetParameters() => [.. Parameters];
        IDSharpType[] IDSharpCallableMember.GetGenericParameters() => [.. GenericParameters];

        #endregion
    }
}
