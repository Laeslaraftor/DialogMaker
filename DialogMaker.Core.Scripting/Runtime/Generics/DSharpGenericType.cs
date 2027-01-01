using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericType : DSharpGenericMember<IDSharpType>, IDSharpGenericType, IDSharpTypeReference
    {
        public DSharpGenericType(IDSharpGenericMemberRegistration registration, IDSharpType genericTemplate, IReadOnlyList<IDSharpType> genericParameters, IDSharpGenericType? newDeclaringType)
            : base(registration, genericTemplate, newDeclaringType)
        {
            GenericParameters = genericParameters;

            BaseTypes = new(registration, this, genericTemplate.BaseTypes, static (r, t, m) => CreateGenericTypeIfNeed(t, m));
            ChildrenTypes = new(registration, this, genericTemplate.ChildrenTypes, static (r, t, m) => new(r, m, _emptyGenericParameters, t));
            Constructors = new(registration, this, genericTemplate.Constructors, static (r, t, m) => new(r, m, t));
            Methods = new(registration, this, genericTemplate.Methods, static (r, t, m) => new(r, m, t));
            Properties = new(registration, this, genericTemplate.Properties, static (r, t, m) => new(r, m, t));
            Fields = new(registration, this, genericTemplate.Fields, static (r, t, m) => new(r, m, t));
            Indexers = new(registration, this, genericTemplate.Indexers, static (r, t, m) => new(r, m, t));
            Events = new(registration, this, genericTemplate.Events, static (r, t, m) => new(r, m, t));
            CastOperators = new(registration, this, genericTemplate.CastOperators, static (r, t, m) => new(r, m, t));
            Operators = new(registration, this, genericTemplate.Operators, static (r, t, m) => new(r, m, t));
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

                return Constructors[GenericTemplate.StaticConstructor];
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
                    members = DSharpType.GetMembersList(this, memberType);
                    membersLists[index] = members;
                }

                return members;
            }
        }

        int IDSharpTypeReference.GenericTypesCount => GenericTypes.Count;
        IDSharpTypeReference? IDSharpTypeReference.GenericTemplate
        {
            get
            {
                if (GenericTemplate == null)
                {
                    return null;
                }
                else if (GenericTemplate is IDSharpTypeReference reference)
                {
                    return reference;
                }

                return Assembly.MembersInfoProvider.GetReference<IDSharpTypeReference>(GenericTemplate);
            }
        }
        IReadOnlyList<IDSharpTypeReference>? IDSharpTypeReference.GenericParameters
        {
            get
            {
                field ??= new DSharpGenericParameterReferencesList(Assembly, GenericParameters);
                return field;
            }
        }
        int IDSharpTypeReference.GenericIndex => -1;

        private IReadOnlyList<IDSharpMemberInfo>[]? _membersLists;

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
            memberInfo = memberInfo.GenericTemplate ?? memberInfo;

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

        public override string ToString() => DSharpMembersStringFormatter.TypeToString(this);

        protected override void WriteAsReference(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteType(assembly, this, stream);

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
            if (type.TryMakeGeneric(genericType, out var result))
            {
                return result;
            }

            return type;
        }

        #endregion
    }
}
