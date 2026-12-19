using DialogMaker.Core.Scripting.Compiler;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericType(IDSharpAssembly assembly, IDSharpType genericTemplate, IReadOnlyList<IDSharpType> genericParameters, IDSharpType? newDeclaringType)
        : DSharpGenericMember<IDSharpType>(assembly, genericTemplate, newDeclaringType), IDSharpType
    {
        public bool IsGeneric => false;
        public string? Namespace => GenericTemplate.Namespace;
        public DSharpObjectType ObjectType => GenericTemplate.ObjectType;
        public bool IsAbstract => GenericTemplate.IsAbstract;
        public bool IsSealed => GenericTemplate.IsSealed;
        public DSharpGenericTypeAttributes GenericAttributes => GenericTemplate.GenericAttributes;
        public DSharpAttributeUsageFlags AttributeUsageFlags => GenericTemplate.AttributeUsageFlags;
        public IDSharpMethodInfo? Finalizer => throw new NotImplementedException();
        public IDSharpMethodInfo? Initializer => throw new NotImplementedException();
        public IDSharpMethodInfo? StaticInitializer => throw new NotImplementedException();
        public IDSharpMethodInfo? StaticConstructor => throw new NotImplementedException();
        public IReadOnlyList<IDSharpType> GenericTypes => GenericTemplate.GenericTypes;
        public IReadOnlyList<IDSharpType> GenericParameters { get; } = genericParameters;
        public IReadOnlyList<IDSharpType> BaseTypes => throw new NotImplementedException();
        public IReadOnlyList<IDSharpType> ChildrenTypes => throw new NotImplementedException();
        public IReadOnlyList<IDSharpMethodInfo> Constructors => throw new NotImplementedException();
        public IReadOnlyList<IDSharpMethodInfo> Methods => throw new NotImplementedException();
        public IReadOnlyList<IDSharpPropertyInfo> Properties => throw new NotImplementedException();
        public IReadOnlyList<IDSharpFieldInfo> Fields => throw new NotImplementedException();
        public IReadOnlyList<IDSharpEventInfo> Events => throw new NotImplementedException();
        public IReadOnlyList<IDSharpIndexerInfo> Indexers => throw new NotImplementedException();
        public IReadOnlyList<IDSharpOperatorInfo> CastOperators => throw new NotImplementedException();
        public IReadOnlyList<IDSharpOperatorInfo> Operators => throw new NotImplementedException();

        #region Controls

        public IDSharpType GetType(DSharpCompilerContext context, params object?[] parameters)
        {
            return this;
        }

        #endregion
    }
}
