using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpPropertyInfo(IDSharpAssembly assembly, DSharpMemberFormattedInfo memberInfo)
        : DSharpMemberInfo(assembly, memberInfo), IDSharpPropertyInfo
    {
        public abstract IDSharpType PropertyType { get; }
        public abstract IDSharpMethodInfo? Getter { get; }
        public abstract IDSharpMethodInfo? Setter { get; }
        public abstract DSharpAccessModifier? GetterAccess { get; }
        public abstract DSharpAccessModifier? SetterAccess { get; }
        public abstract bool CanRead { get; }
        public abstract bool CanWrite { get; }
        public abstract IDSharpPropertyInfo? OverrideProperty { get; }
        public abstract bool IsVirtual { get; }
        public abstract bool IsAbstract { get; }
        public abstract bool IsSealed { get; }
        public abstract IReadOnlyList<IDSharpPropertyInfo> ImplementedProperties { get; }

        IDSharpOverridableMember? IDSharpOverridableMember.OverridenMember => OverrideProperty;
    }
}
