using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpType(IDSharpAssembly assembly, DSharpMemberFormattedInfo memberInfo)
        : DSharpMemberInfo(assembly, memberInfo), IDSharpType
    {
        public abstract bool IsGeneric { get; }
        public abstract string? Namespace { get; }
        public abstract DSharpObjectType ObjectType { get; }
        public abstract bool IsAbstract { get; }
        public abstract bool IsSealed { get; }
        public abstract IDSharpMethodInfo? Finalizer { get; }
        public abstract IDSharpMethodInfo? Initializer { get; }
        public abstract IDSharpMethodInfo? StaticInitializer { get; }
        public abstract IDSharpMethodInfo? StaticConstructor { get; }
        public abstract IDSharpType? GenericTemplate { get; }
        public abstract DSharpGenericTypeAttributes GenericAttributes { get; }
        public abstract DSharpAttributeUsageFlags AttributeUsageFlags { get; }
        public abstract IReadOnlyList<IDSharpType> GenericTypes { get; }
        public abstract IReadOnlyList<IDSharpType> GenericParameters { get; }
        public abstract IReadOnlyList<IDSharpType> BaseTypes { get; }
        public abstract IReadOnlyList<IDSharpType> ChildrenTypes { get; }
        public abstract IReadOnlyList<IDSharpMethodInfo> Constructors { get; }
        public abstract IReadOnlyList<IDSharpMethodInfo> Methods { get; }
        public abstract IReadOnlyList<IDSharpPropertyInfo> Properties { get; }
        public abstract IReadOnlyList<IDSharpFieldInfo> Fields { get; }
        public abstract IReadOnlyList<IDSharpEventInfo> Events { get; }
        public abstract IReadOnlyList<IDSharpIndexerInfo> Indexers { get; }
        public abstract IReadOnlyList<IDSharpOperatorInfo> CastOperators { get; }
        public abstract IReadOnlyList<IDSharpOperatorInfo> Operators { get; }

        #region Controls

        IDSharpType[] IDSharpType.GetBaseTypes() => [.. BaseTypes];
        IDSharpType[] IDSharpType.GetChildrenTypes() => [.. ChildrenTypes];
        IDSharpMethodInfo[] IDSharpType.GetConstructors(Predicate<IDSharpMethodInfo> predicate) => [.. Constructors.Where(c => predicate(c))];
        IDSharpEventInfo[] IDSharpType.GetEvents(Predicate<IDSharpEventInfo> predicate) => [.. Events.Where(c => predicate(c))];
        IDSharpFieldInfo[] IDSharpType.GetFields(Predicate<IDSharpFieldInfo> predicate) => [.. Fields.Where(c => predicate(c))];
        IDSharpType[] IDSharpType.GetGenericParameters() => [.. GenericParameters];
        IDSharpType[] IDSharpType.GetGenericTypes() => [.. GenericTypes];
        IDSharpIndexerInfo[] IDSharpType.GetIndexers(Predicate<IDSharpIndexerInfo> predicate) => [.. Indexers.Where(c => predicate(c))];
        IDSharpMethodInfo[] IDSharpType.GetMethods(Predicate<IDSharpMethodInfo> predicate) => [.. Methods.Where(c => predicate(c))];
        IDSharpOperatorInfo[] IDSharpType.GetCastOperators() => [.. CastOperators];
        IDSharpOperatorInfo[] IDSharpType.GetOperators() => [.. Operators];
        IDSharpPropertyInfo[] IDSharpType.GetProperties(Predicate<IDSharpPropertyInfo> predicate) => [.. Properties.Where(c => predicate(c))];
        IDSharpType IDSharpTypeProvider.GetType(DSharpCompilerContext context, params object?[] parameters)
        {
            return this;
        }

        public override string ToString()
        {
            return this.FullName;
        }

        #endregion
    }
}
