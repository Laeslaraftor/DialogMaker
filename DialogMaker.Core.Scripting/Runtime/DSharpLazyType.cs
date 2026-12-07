using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyType(IDSharpAssembly assembly, DSharpTypeFormattedInfo typeInfo)
        : DSharpType(assembly, typeInfo.MemberInfo)
    {
        public override bool IsGeneric { get; } = typeInfo.IsGeneric;
        public override string? Namespace { get; } = typeInfo.Namespace;
        public override DSharpObjectType ObjectType { get; } = typeInfo.ObjectType;
        public override bool IsAbstract { get; } = typeInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Abstract);
        public override bool IsSealed { get; } = typeInfo.VirtualFlags.HasFlag(DSharpVirtualMemberFlags.Sealed);
        public override IDSharpMethodInfo? Finalizer => GetMember(typeInfo.FinalizerToken, ref field);
        public override IDSharpMethodInfo? Initializer => GetMember(typeInfo.InitializerToken, ref field);
        public override IDSharpMethodInfo? StaticInitializer => GetMember(typeInfo.StaticInitializerToken, ref field);
        public override IDSharpMethodInfo? StaticConstructor => GetMember(typeInfo.StaticConstructorToken, ref field);
        public override IDSharpType? GenericTemplate => GetMember(typeInfo.GenericTemplateToken, ref field);
        public override DSharpGenericTypeAttributes GenericAttributes { get; } = typeInfo.GenericAttributes;
        public override DSharpAttributeUsageFlags AttributeUsageFlags { get; } = typeInfo.AttributeUsageFlags;
        public override IReadOnlyList<IDSharpType> GenericTypes => GetMembers(typeInfo.GenericTypes, ref field);
        public override IReadOnlyList<IDSharpType> GenericParameters => GetMembers(typeInfo.GenericParameters, ref field);
        public override IReadOnlyList<IDSharpType> BaseTypes => GetMembers(typeInfo.BaseTypes, ref field);
        public override IReadOnlyList<IDSharpType> ChildrenTypes => GetMembers(typeInfo.ChildrenTypes, ref field);
        public override IReadOnlyList<IDSharpMethodInfo> Constructors => GetMembers(typeInfo.Constructors, ref field);
        public override IReadOnlyList<IDSharpMethodInfo> Methods => GetMembers(typeInfo.Methods, ref field);
        public override IReadOnlyList<IDSharpPropertyInfo> Properties => GetMembers(typeInfo.Properties, ref field);
        public override IReadOnlyList<IDSharpFieldInfo> Fields => GetMembers(typeInfo.Fields, ref field);
        public override IReadOnlyList<IDSharpEventInfo> Events => GetMembers(typeInfo.Events, ref field);
        public override IReadOnlyList<IDSharpIndexerInfo> Indexers => GetMembers(typeInfo.Indexers, ref field);
        public override IReadOnlyList<IDSharpOperatorInfo> CastOperators => GetMembers(typeInfo.CastOperators, ref field);
        public override IReadOnlyList<IDSharpOperatorInfo> Operators => GetMembers(typeInfo.Operators, ref field);
    }
}
