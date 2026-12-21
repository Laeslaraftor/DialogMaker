using DialogMaker.Core.Scripting.Compiler;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericType : DSharpGenericMember<IDSharpType>, IDSharpGenericType
    {
        public DSharpGenericType(IDSharpAssembly assembly, IDSharpType genericTemplate, IReadOnlyList<IDSharpType> genericParameters, IDSharpGenericType? newDeclaringType)
            : base(assembly, genericTemplate, newDeclaringType)
        {
            GenericParameters = genericParameters;

            BaseTypes = new(this, genericTemplate.ChildrenTypes, static (t, m) => CreateGenericTypeIfNeed(t, m));
            ChildrenTypes = new(this, genericTemplate.ChildrenTypes, static (t, m) => new(t.Assembly, m, _emptyGenericParameters, t));
            Constructors = new(this, genericTemplate.Constructors, static (t, m) => new(t.Assembly, m, t));
            Methods = new(this, genericTemplate.Methods, static (t, m) => new(t.Assembly, m, t));
            Properties = new(this, genericTemplate.Properties, static (t, m) => new(t.Assembly, m, t));
            Fields = new(this, genericTemplate.Fields, static (t, m) => new(t.Assembly, m, t));
            Indexers = new(this, genericTemplate.Indexers, static (t, m) => new(t.Assembly, m, t));
            Events = new(this, genericTemplate.Events, static (t, m) => new(t.Assembly, m, t));
            CastOperators = new(this, genericTemplate.CastOperators, static (t, m) => new(t.Assembly, m, t));
            Operators = new(this, genericTemplate.Operators, static (t, m) => new(t.Assembly, m, t));
        }

        public bool IsGeneric => false;
        public string? Namespace => GenericTemplate.Namespace;
        public DSharpObjectType ObjectType => GenericTemplate.ObjectType;
        public bool IsAbstract => GenericTemplate.IsAbstract;
        public bool IsSealed => GenericTemplate.IsSealed;
        public DSharpGenericTypeAttributes GenericAttributes => GenericTemplate.GenericAttributes;
        public DSharpAttributeUsageFlags AttributeUsageFlags => GenericTemplate.AttributeUsageFlags;
        public IDSharpMethodInfo? Finalizer
        {
            get
            {
                if (GenericTemplate.Finalizer == null)
                {
                    return null;
                }

                return Methods[GenericTemplate.Finalizer];
            }
        }
        public IDSharpMethodInfo? Initializer
        {
            get
            {
                if (GenericTemplate.Initializer == null)
                {
                    return null;
                }

                return Methods[GenericTemplate.Initializer];
            }
        }
        public IDSharpMethodInfo? StaticInitializer
        {
            get
            {
                if (GenericTemplate.StaticInitializer == null)
                {
                    return null;
                }

                return Methods[GenericTemplate.StaticInitializer];
            }
        }
        public IDSharpMethodInfo? StaticConstructor
        {
            get
            {
                if (GenericTemplate.StaticConstructor == null)
                {
                    return null;
                }

                return Methods[GenericTemplate.StaticConstructor];
            }
        }
        public IReadOnlyList<IDSharpType> GenericTypes => GenericTemplate.GenericTypes;
        public IReadOnlyList<IDSharpType> GenericParameters { get; }
        public DSharpGenericMembersDictionary<IDSharpType, IDSharpType> BaseTypes { get; }
        public DSharpGenericMembersDictionary<IDSharpType, DSharpGenericType> ChildrenTypes { get; }
        public DSharpGenericMembersDictionary<IDSharpMethodInfo, DSharpGenericMethod> Constructors { get; }
        public DSharpGenericMembersDictionary<IDSharpMethodInfo, DSharpGenericMethod> Methods { get; }
        public DSharpGenericMembersDictionary<IDSharpPropertyInfo, DSharpGenericProperty> Properties { get; }
        public DSharpGenericMembersDictionary<IDSharpFieldInfo, DSharpGenericField> Fields { get; }
        public DSharpGenericMembersDictionary<IDSharpIndexerInfo, DSharpGenericIndexer> Indexers { get; }
        public DSharpGenericMembersDictionary<IDSharpEventInfo, DSharpGenericEvent> Events { get; }
        public DSharpGenericMembersDictionary<IDSharpOperatorInfo, DSharpGenericOperator> CastOperators { get; }
        public DSharpGenericMembersDictionary<IDSharpOperatorInfo, DSharpGenericOperator> Operators { get; }

        #region IDSharpType

        IReadOnlyList<IDSharpType> IDSharpType.BaseTypes => BaseTypes.Values;
        IReadOnlyList<IDSharpType> IDSharpType.ChildrenTypes => ChildrenTypes.Values;
        IReadOnlyList<IDSharpMethodInfo> IDSharpType.Constructors => Constructors.Values;
        IReadOnlyList<IDSharpMethodInfo> IDSharpType.Methods => Methods.Values;
        IReadOnlyList<IDSharpPropertyInfo> IDSharpType.Properties => Properties.Values;
        IReadOnlyList<IDSharpFieldInfo> IDSharpType.Fields => Fields.Values;
        IReadOnlyList<IDSharpEventInfo> IDSharpType.Events => Events.Values;
        IReadOnlyList<IDSharpIndexerInfo> IDSharpType.Indexers => Indexers.Values;
        IReadOnlyList<IDSharpOperatorInfo> IDSharpType.CastOperators => CastOperators.Values;
        IReadOnlyList<IDSharpOperatorInfo> IDSharpType.Operators => Operators.Values;

        #endregion

        #region Controls

        public IDSharpMemberInfo GetGenericMember(IDSharpMemberInfo memberInfo)
        {
            return memberInfo.MemberType switch
            {
                DSharpMetadataTokenType.TypeDefinition => ChildrenTypes[(IDSharpType)memberInfo],
                DSharpMetadataTokenType.Field => Fields[(IDSharpFieldInfo)memberInfo],
                DSharpMetadataTokenType.Method => GetMethodOrConstructor(memberInfo),
                DSharpMetadataTokenType.Property => Properties[(IDSharpPropertyInfo)memberInfo],
                DSharpMetadataTokenType.Indexer => Indexers[(IDSharpIndexerInfo)memberInfo],
                DSharpMetadataTokenType.Operator => GetOperator(memberInfo),
                DSharpMetadataTokenType.Event => Events[(IDSharpEventInfo)memberInfo],
                _ => throw new ArgumentException($"Invalid member \"{memberInfo}\"")
            };
        }

        public IDSharpType GetType(DSharpCompilerContext context, params object?[] parameters)
        {
            return this;
        }

        private DSharpGenericOperator GetOperator(IDSharpMemberInfo memberInfo)
        {
            if (memberInfo is not IDSharpOperatorInfo operatorInfo)
            {
                throw new ArgumentException($"Member \"{memberInfo}\" is not a operator");
            }
            if (operatorInfo.Type == DSharpOperatorType.Explicit ||
                operatorInfo.Type == DSharpOperatorType.Implicit)
            {
                return CastOperators[operatorInfo];
            }

            return Operators[operatorInfo];
        }
        private DSharpGenericMethod GetMethodOrConstructor(IDSharpMemberInfo memberInfo)
        {
            if (memberInfo is not IDSharpMethodInfo methodInfo)
            {
                throw new ArgumentException($"Member \"{memberInfo}\" is not a method", nameof(memberInfo));
            }
            if (methodInfo.MethodType == DSharpMethodType.Constructor)
            {
                return Constructors[methodInfo];
            }

            return Methods[methodInfo];
        }

        #endregion

        #region Static

        private static readonly ReadOnlyCollection<IDSharpType> _emptyGenericParameters = new([]);

        private static IDSharpType CreateGenericTypeIfNeed(IDSharpGenericType genericType, IDSharpType type)
        {
            if (type.GenericTemplate == null)
            {
                return type;
            }

            IDSharpType[]? newTypes = null;
            var genericParameters = type.GenericParameters;
            var settedIndex = -1;

            for (int i = 0; i < genericParameters.Count; i++)
            {
                if (genericType.TryGetReplacedType(genericParameters[i], out var newType))
                {
                    settedIndex = i;
                    newTypes = new IDSharpType[genericParameters.Count];
                    newTypes[i] = newType;
                    break;
                }
            }

            if (newTypes != null)
            {
                for (int i = 0; i < genericParameters.Count; i++)
                {
                    if (settedIndex == i)
                    {
                        continue;
                    }

                    newTypes[i] = genericType.GetReplacedOrOriginal(genericParameters[i]);
                }

                return genericType.Assembly.MakeGenericType(type.GenericTemplate, new ArrayReadOnlyList<IDSharpType>(newTypes));
            }

            return type;
        }

        #endregion
    }
}
