using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyIndexerInfo(IDSharpAssembly assembly, DSharpIndexerFormattedInfo indexerInfo) 
        : DSharpIndexerInfo(assembly, indexerInfo.PropertyInfo.MemberInfo)
    {
        public override IDSharpType PropertyType => GetMember(indexerInfo.PropertyInfo.PropertyTypeToken, ref field);
        public override IDSharpMethodInfo? Getter => GetMember(indexerInfo.PropertyInfo.GetterMethodToken, ref field);
        public override IDSharpMethodInfo? Setter => GetMember(indexerInfo.PropertyInfo.SetterMethodToken, ref field);
        public override DSharpAccessModifier? GetterAccess { get; } = indexerInfo.PropertyInfo.GetterAccessModifier;
        public override DSharpAccessModifier? SetterAccess { get; } = indexerInfo.PropertyInfo.SetterAccessModifier;
        public override bool CanRead { get; } = indexerInfo.PropertyInfo.ReadWriteFlags.HasFlag(DSharpReadWriteFlags.Read);
        public override bool CanWrite { get; } = indexerInfo.PropertyInfo.ReadWriteFlags.HasFlag(DSharpReadWriteFlags.Write);
        public override IDSharpPropertyInfo? OverrideProperty => GetMember(indexerInfo.PropertyInfo.OverridenPropertyToken, ref field);
        public override bool IsVirtual { get; } = indexerInfo.PropertyInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Virtual);
        public override bool IsAbstract { get; } = indexerInfo.PropertyInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Abstract);
        public override bool IsSealed { get; } = indexerInfo.PropertyInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Sealed);
        public override IReadOnlyList<IDSharpPropertyInfo> ImplementedProperties => GetMembers(indexerInfo.PropertyInfo.ImplementedPropertyTokens, ref field);
        public override IReadOnlyList<IDSharpParameterInfo> Parameters
        {
            get
            {
                field ??= [.. indexerInfo.CallableInfo.Parameters];
                return field;
            }
        }
    }
}
