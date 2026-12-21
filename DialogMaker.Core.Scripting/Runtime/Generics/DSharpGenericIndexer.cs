namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericIndexer(IDSharpAssembly assembly, IDSharpIndexerInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericCallableMember<IDSharpIndexerInfo>(assembly, genericTemplate, newDeclaringType), IDSharpIndexerInfo
    {
        public IDSharpType PropertyType => this.GetReplacedOrOriginal(GenericTemplate.PropertyType);
        public IDSharpMethodInfo? Getter => throw new NotImplementedException();
        public IDSharpMethodInfo? Setter => throw new NotImplementedException();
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
