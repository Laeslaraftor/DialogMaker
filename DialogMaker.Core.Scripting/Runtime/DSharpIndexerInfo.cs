using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpIndexerInfo(IDSharpAssembly assembly, DSharpMemberFormattedInfo memberInfo)
        : DSharpPropertyInfo(assembly, memberInfo), IDSharpIndexerInfo
    {
        public abstract IReadOnlyList<IDSharpParameterInfo> Parameters { get; }
        public IReadOnlyList<IDSharpType> GenericParameters { get; } = DSharpLazyMembersReadOnlyList<IDSharpType>.Empty;

        IDSharpType? IDSharpCallableMember.ReturnType => PropertyType;
        bool IDSharpCallableMember.CanBeCalledDirectly => false;
        IDSharpCallableMember? IDSharpCallableMember.OverridenCallable => OverrideProperty as IDSharpCallableMember;

        #region Controls

        IEnumerable<IDSharpMethodInfo> IDSharpCallableMember.GetMethods()
        {
            if (Getter != null)
            {
                yield return Getter;
            }
            if (Setter != null)
            {
                yield return Setter;
            }
        }

        #endregion
    }
}
