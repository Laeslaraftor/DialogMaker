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
        public abstract new IDSharpType? GenericTemplate { get; }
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
        public IReadOnlyList<IDSharpMemberInfo> this[DSharpMetadataTokenType memberType]
        {
            get
            {
                var membersLists = _membersLists;

                if (membersLists == null)
                {
                    membersLists = new IReadOnlyList<IDSharpMemberInfo>[DSharpMetadataTokenTypeHelper.Values.Length];
                    _membersLists = membersLists;
                }

                int index = (int)memberType;
                var members = membersLists[index];

                if (members == null)
                {
                    members = GetMembersList(this, memberType);
                    membersLists[index] = members;
                }

                return members;
            }
        }

        private IReadOnlyList<IDSharpMemberInfo>[]? _membersLists;

        #region Controls

        IDSharpType IDSharpTypeProvider.GetType(DSharpCompilerContext context, params object?[] parameters)
        {
            return this;
        }

        public override string ToString()
        {
            return this.FullName;
        }

        #endregion

        #region Static

        internal static IReadOnlyList<IDSharpMemberInfo> GetMembersList(IDSharpType type, DSharpMetadataTokenType tokenType)
        {
            return tokenType switch
            {
                DSharpMetadataTokenType.TypeDefinition => type.ChildrenTypes,
                DSharpMetadataTokenType.Field => type.Fields,
                DSharpMetadataTokenType.Method => new CombinedReadOnlyList<IDSharpMemberInfo>(type.Methods, type.Constructors),
                DSharpMetadataTokenType.Property => type.Properties,
                DSharpMetadataTokenType.Indexer => type.Indexers,
                DSharpMetadataTokenType.Operator => new CombinedReadOnlyList<IDSharpMemberInfo>(type.Operators, type.CastOperators),
                DSharpMetadataTokenType.Event => type.Events,
                _ => throw new ArgumentException($"Invalid token type \"{tokenType}\"", nameof(tokenType))
            };
        }

        #endregion
    }
}
