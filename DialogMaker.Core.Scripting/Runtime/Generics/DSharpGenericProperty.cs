namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal class DSharpGenericProperty(IDSharpAssembly assembly, IDSharpPropertyInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<IDSharpPropertyInfo>(assembly, genericTemplate, newDeclaringType), IDSharpPropertyInfo
    {
        public IDSharpType PropertyType => this.GetReplacedOrOriginal(GenericTemplate.PropertyType);
        public IDSharpMethodInfo? Getter => GetGenericMemberOrDefault(GenericTemplate.Getter);
        public IDSharpMethodInfo? Setter => GetGenericMemberOrDefault(GenericTemplate.Setter);
        public DSharpAccessModifier? GetterAccess => GenericTemplate.GetterAccess;
        public DSharpAccessModifier? SetterAccess => GenericTemplate.SetterAccess;
        public bool CanRead => GenericTemplate.CanRead;
        public bool CanWrite => GenericTemplate.CanWrite;
        public bool IsVirtual => GenericTemplate.IsVirtual;
        public bool IsAbstract => GenericTemplate.IsAbstract;
        public bool IsSealed => GenericTemplate.IsSealed;
        public IReadOnlyList<IDSharpPropertyInfo> ImplementedProperties => throw new NotImplementedException();
        public IDSharpPropertyInfo? OverrideProperty => GenericTemplate.OverrideProperty;
        public IDSharpOverridableMember? OverridenMember => GenericTemplate.OverridenMember;
    }
}
