using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyPropertyInfo(IDSharpAssembly assembly, DSharpPropertyFormattedInfo propertyInfo)
        : DSharpPropertyInfo(assembly, propertyInfo.MemberInfo)
    {
        public override IDSharpType PropertyType => GetMember(propertyInfo.PropertyTypeToken, ref field);
        public override IDSharpMethodInfo? Getter => GetMember(propertyInfo.GetterMethodToken, ref field);
        public override IDSharpMethodInfo? Setter => GetMember(propertyInfo.SetterMethodToken, ref field);
        public override DSharpAccessModifier? GetterAccess { get; } = propertyInfo.GetterAccessModifier;
        public override DSharpAccessModifier? SetterAccess { get; } = propertyInfo.SetterAccessModifier;
        public override bool CanRead { get; } = propertyInfo.ReadWriteFlags.HasFlag(DSharpReadWriteFlags.Read);
        public override bool CanWrite { get; } = propertyInfo.ReadWriteFlags.HasFlag(DSharpReadWriteFlags.Write);
        public override IDSharpPropertyInfo? OverrideProperty => GetMember(propertyInfo.OverridenPropertyToken, ref field);
        public override bool IsVirtual { get; } = propertyInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Virtual);
        public override bool IsAbstract { get; } = propertyInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Abstract);
        public override bool IsSealed { get; } = propertyInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Sealed);
        public override IReadOnlyList<IDSharpPropertyInfo> ImplementedProperties => GetMembers(propertyInfo.ImplementedPropertyTokens, ref field);
    }
}
