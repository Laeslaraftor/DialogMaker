using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericIndexer(IDSharpGenericMemberRegistration registration, IDSharpIndexerInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericCallableMember<IDSharpIndexerInfo>(registration, genericTemplate, newDeclaringType), IDSharpIndexerInfo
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
        public IReadOnlyList<IDSharpPropertyInfo> ImplementedProperties
        {
            get
            {
                field ??= new DSharpGenericImplementedMembersList<IDSharpPropertyInfo>(this, GenericTemplate.ImplementedProperties);
                return field;
            }
        }
        public IDSharpPropertyInfo? OverrideProperty => GenericTemplate.OverrideProperty;
        public IDSharpOverridableMember? OverridenMember => GenericTemplate.OverridenMember;

        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.IndexerToString(this);

        protected override void WriteAsReference(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteParameterized(assembly, this, stream);

        #endregion
    }
}
