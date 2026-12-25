using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;
using DialogMaker.Core.Scripting.Runtime;
using DialogMaker.Core.Scripting.Runtime.Generics;
using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// D# assembly builder
    /// </summary>
    /// <param name="name">Name of building assembly</param>
    /// <param name="references">Referenced assemblies</param>
    public class DSharpAssemblyBuilder(string name, IList<IDSharpAssembly> references)
        : IDSharpAssembly, IDSharpAssemblyMembersInfoProvider
    {
        public string Name { get; } = name;
        public ReadOnlyCollection<IDSharpAssembly> References { get; } = new(references);
        public ReadOnlyCollection<DSharpTypeBuilder> Types
        {
            get
            {
                field ??= new(_types);
                return field;
            }
        }
        public ReadOnlyCollection<DSharpFieldBuilder> GlobalVariables
        {
            get
            {
                field ??= new(_globalVariables);
                return field;
            }
        }
        public ReadOnlyCollection<DSharpMethodBuilder> GlobalFunctions
        {
            get
            {
                field ??= new(_globalFunctions);
                return field;
            }
        }
        public DSharpAssemblyReferencesBuilder ReferencesBuilder
        {
            get
            {
                field ??= new(this);
                return field;
            }
        }
        IReadOnlyCollection<IDSharpType> IDSharpAssembly.Types => Types;
        IDSharpAssemblyMembersInfoProvider IDSharpAssembly.MembersInfoProvider => this;
        IReadOnlyList<IDSharpAssembly> IDSharpAssembly.Dependencies => References;
        IReadOnlyList<IDSharpMemberReference> IDSharpAssembly.MemberReferences => [.. ReferencesBuilder.Select(i => i.Reference)];
        public IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>> Members
        {
            get
            {
                field ??= new MembersDictionary(this);
                return field;
            }
        }

        private DSharpExternalMembersRegistration ExternalMembersRegistration
        {
            get
            {
                field ??= new(this);
                return field;
            }
        }

        #region Build-in types

        public DSharpTypeToken Int32Token
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Int32);
                return field;
            }
        }
        public DSharpTypeToken UInt32Token
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.UInt32);
                return field;
            }
        }
        public DSharpTypeToken Int64Token
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Int64);
                return field;
            }
        }
        public DSharpTypeToken UInt64Token
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.UInt64);
                return field;
            }
        }
        public DSharpTypeToken ShortToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Int16);
                return field;
            }
        }
        public DSharpTypeToken UShortToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.UInt16);
                return field;
            }
        }
        public DSharpTypeToken ByteToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Byte);
                return field;
            }
        }
        public DSharpTypeToken SByteToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.SByte);
                return field;
            }
        }
        public DSharpTypeToken NIntToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.IntPtr);
                return field;
            }
        }
        public DSharpTypeToken NUIntToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.UIntPtr);
                return field;
            }
        }
        public DSharpTypeToken DecimalToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Decimal);
                return field;
            }
        }
        public DSharpTypeToken DoubleToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Double);
                return field;
            }
        }
        public DSharpTypeToken SingleToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Single);
                return field;
            }
        }
        public DSharpTypeToken StringToken
        {
            get
            {
                field ??= GetTypeToken(StringType);
                return field;
            }
        }
        public DSharpTypeToken CharToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Char);
                return field;
            }
        }
        public DSharpTypeToken BoolToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Boolean);
                return field;
            }
        }
        public DSharpTypeToken ObjectToken
        {
            get
            {
                field ??= GetTypeToken(ObjectTypeInfo.Type);
                return field;
            }
        }
        public DSharpTypeToken EnumToken
        {
            get
            {
                field ??= GetTypeToken(EnumType);
                return field;
            }
        }
        public DSharpTypeToken ExceptionToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Extra.Exception);
                return field;
            }
        }
        public DSharpTypeToken TypeToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Extra.Type);
                return field;
            }
        }
        public DSharpTypeToken VoidToken
        {
            get
            {
                field ??= GetTypeToken(VoidType);
                return field;
            }
        }
        public DSharpTypeToken ArrayBaseToken
        {
            get
            {
                field ??= GetTypeToken(ArrayBaseType.Type);
                return field;
            }
        }
        public DSharpTypeToken IEnumeratorToken
        {
            get
            {
                field ??= GetTypeToken(IEnumeratorType);
                return field;
            }
        }
        public DSharpTypeToken TypedIEnumeratorToken
        {
            get
            {
                field ??= GetTypeToken(TypedIEnumeratorType);
                return field;
            }
        }
        public DSharpTypeToken IEnumerableToken
        {
            get
            {
                field ??= GetTypeToken(IEnumerableType);
                return field;
            }
        }
        public DSharpTypeToken TypedIEnumerableToken
        {
            get
            {
                field ??= GetTypeToken(TypedIEnumerableType);
                return field;
            }
        }
        public DSharpTypeToken NullToken
        {
            get
            {
                field ??= GetTypeToken(DSharpBuildInTypes.Null);
                return field;
            }
        }
        public DSharpTypeToken NullableToken
        {
            get
            {
                field ??= GetTypeToken(NullableType);
                return field;
            }
        }
        public DSharpTypeToken RuntimeHelperToken
        {
            get
            {
                field ??= GetTypeToken(RuntimeHelperType.Type);
                return field;
            }
        }
        public DSharpTypeToken SpanToken
        {
            get
            {
                field ??= GetTypeToken(SpanType);
                return field;
            }
        }
        public DSharpTypeToken IDisposableToken
        {
            get
            {
                field ??= GetTypeToken(IDisposableType);
                return field;
            }
        }
        public DSharpTypeToken PointerToken
        {
            get
            {
                field ??= GetTypeToken(PointerType);
                return field;
            }
        }
        public DSharpTypeToken TypedPointerToken
        {
            get
            {
                field ??= GetTypeToken(TypedPointerType);
                return field;
            }
        }
        public DSharpTypeToken DelegateTypeToken
        {
            get
            {
                field ??= GetTypeToken(DelegateType);
                return field;
            }
        }
        public DSharpTypeToken ActionTypeToken
        {
            get
            {
                field ??= GetTypeToken(ActionType);
                return field;
            }
        }
        public DSharpTypeToken FuncTypeToken
        {
            get
            {
                field ??= GetTypeToken(FuncType);
                return field;
            }
        }
        public DSharpTypeToken DelegateInvocationInfoTypeToken
        {
            get
            {
                field ??= GetTypeToken(DelegateInvocationInfoType);
                return field;
            }
        }
        public DSharpTypeToken AttributeTypeToken
        {
            get
            {
                field ??= GetTypeToken(AttributeType);
                return field;
            }
        }
        public DSharpTypeToken ConstructorAsMethodAttributeTypeToken
        {
            get
            {
                field ??= GetTypeToken(ConstructorAsMethodAttributeType);
                return field;
            }
        }
        public IDSharpType StringType => StringTypeInfo.Type;
        public IDSharpType Int32Type
        {
            get
            {
                field ??= (IDSharpType)GetType(Int32Token);
                return field;
            }
        }
        public IDSharpType UInt32Type
        {
            get
            {
                field ??= (IDSharpType)GetType(UInt32Token);
                return field;
            }
        }
        public IDSharpType Int64Type
        {
            get
            {
                field ??= (IDSharpType)GetType(Int64Token);
                return field;
            }
        }
        public IDSharpType UInt64Type
        {
            get
            {
                field ??= (IDSharpType)GetType(UInt64Token);
                return field;
            }
        }
        public IDSharpType ShortType
        {
            get
            {
                field ??= (IDSharpType)GetType(ShortToken);
                return field;
            }
        }
        public IDSharpType UShortType
        {
            get
            {
                field ??= (IDSharpType)GetType(UShortToken);
                return field;
            }
        }
        public IDSharpType ByteType
        {
            get
            {
                field ??= (IDSharpType)GetType(ByteToken);
                return field;
            }
        }
        public IDSharpType SByteType
        {
            get
            {
                field ??= (IDSharpType)GetType(SByteToken);
                return field;
            }
        }
        public IDSharpType DecimalType
        {
            get
            {
                field ??= (IDSharpType)GetType(DecimalToken);
                return field;
            }
        }
        public IDSharpType DoubleType
        {
            get
            {
                field ??= (IDSharpType)GetType(DoubleToken);
                return field;
            }
        }
        public IDSharpType SingleType
        {
            get
            {
                field ??= (IDSharpType)GetType(SingleToken);
                return field;
            }
        }
        public IDSharpType NIntType
        {
            get
            {
                field ??= (IDSharpType)GetType(NIntToken);
                return field;
            }
        }
        public IDSharpType NUIntType
        {
            get
            {
                field ??= (IDSharpType)GetType(NUIntToken);
                return field;
            }
        }
        public IDSharpType CharType
        {
            get
            {
                field ??= (IDSharpType)GetType(CharToken);
                return field;
            }
        }
        public IDSharpType BoolType
        {
            get
            {
                field ??= (IDSharpType)GetType(BoolToken);
                return field;
            }
        }
        public IDSharpType ObjectType
        {
            get
            {
                field ??= ObjectTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType EnumType
        {
            get
            {
                field ??= EnumTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType ExceptionType
        {
            get
            {
                field ??= (IDSharpType)GetType(ExceptionToken);
                return field;
            }
        }
        public IDSharpType TypeType
        {
            get
            {
                field ??= (IDSharpType)GetType(TypeToken);
                return field;
            }
        }
        public IDSharpType VoidType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Void);
                return field;
            }
        }
        public IDSharpType NullType
        {
            get
            {
                field ??= (IDSharpType)GetType(NullToken);
                return field;
            }
        }
        public IDSharpType NullableType
        {
            get
            {
                field ??= NullableTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType SpanType
        {
            get
            {
                field ??= SpanTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType IDisposableType
        {
            get
            {
                field ??= IDisposableTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType PointerType
        {
            get
            {
                field ??= PointerTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType TypedPointerType
        {
            get
            {
                field ??= TypedPointerTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType IEnumeratorType
        {
            get
            {
                field ??= IEnumeratorTypeInfo.Type;
                return field;
            }
        }
        public IDSharpType TypedIEnumeratorType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.TypedIEnumerator);
                return field;
            }
        }
        public IDSharpType IEnumerableType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.IEnumerable);
                return field;
            }
        }
        public IDSharpType TypedIEnumerableType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.TypedIEnumerable);
                return field;
            }
        }
        public IDSharpType DelegateType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.Delegate);
                return field;
            }
        }
        public IDSharpType ActionType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.Action);
                return field;
            }
        }
        public IDSharpType FuncType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.Func);
                return field;
            }
        }
        public IDSharpType DelegateInvocationInfoType
        {
            get
            {
                field ??= DelegateInvocationInfo.Type;
                return field;
            }
        }
        public IDSharpType AttributeType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.Attribute);
                return field;
            }
        }
        public IDSharpType ConstructorAsMethodAttributeType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Extra.ConstructorAsMethodAttribute);
                return field;
            }
        }
        public DSharpArrayType ArrayBaseType
        {
            get
            {
                field ??= DSharpArrayType.Create(this);
                return field;
            }
        }
        public DSharpIEnumeratorType IEnumeratorTypeInfo
        {
            get
            {
                field ??= DSharpIEnumeratorType.Create(this);
                return field;
            }
        }
        public DSharpRuntimeHelperType RuntimeHelperType
        {
            get
            {
                field ??= DSharpRuntimeHelperType.Create(this);
                return field;
            }
        }
        public DSharpObjectTypeInfo ObjectTypeInfo
        {
            get
            {
                field ??= DSharpObjectTypeInfo.Create(this);
                return field;
            }
        }
        public DSharpStringType StringTypeInfo
        {
            get
            {
                field ??= DSharpStringType.Create(this);
                return field;
            }
        }
        public DSharpSpanType SpanTypeInfo
        {
            get
            {
                field ??= DSharpSpanType.Create(this);
                return field;
            }
        }
        public DSharpIDisposableType IDisposableTypeInfo
        {
            get
            {
                field ??= DSharpIDisposableType.Create(this);
                return field;
            }
        }
        public DSharpEnumType EnumTypeInfo
        {
            get
            {
                field ??= DSharpEnumType.Create(this);
                return field;
            }
        }
        public DSharpNullableType NullableTypeInfo
        {
            get
            {
                field ??= DSharpNullableType.Create(this);
                return field;
            }
        }
        public DSharpPointerType PointerTypeInfo
        {
            get
            {
                field ??= DSharpPointerType.Create(this, false);
                return field;
            }
        }
        public DSharpPointerType TypedPointerTypeInfo
        {
            get
            {
                field ??= DSharpPointerType.Create(this, true);
                return field;
            }
        }
        public DSharpDelegateType DelegateTypeInfo
        {
            get
            {
                field ??= DSharpDelegateType.Create(DelegateType);
                return field;
            }
        }
        public DSharpCustomDelegateType ActionTypeInfo
        {
            get
            {
                field ??= DSharpCustomDelegateType.Create(ActionType);
                return field;
            }
        }
        public DSharpCustomDelegateType FuncTypeInfo
        {
            get
            {
                field ??= DSharpCustomDelegateType.Create(FuncType);
                return field;
            }
        }
        public DSharpDelegateInvocationInfo DelegateInvocationInfo
        {
            get
            {
                field ??= DSharpDelegateInvocationInfo.Create(this);
                return field;
            }
        }

        #endregion

        private readonly CommonList<DSharpTypeBuilder, IDSharpMemberInfo> _types = [];
        private readonly CommonList<DSharpFieldBuilder, IDSharpMemberInfo> _fields = [];
        private readonly CommonList<DSharpPropertyBuilder, IDSharpMemberInfo> _properties = [];
        private readonly CommonList<DSharpIndexerBuilder, IDSharpMemberInfo> _indexers = [];
        private readonly CommonList<DSharpMethodBuilder, IDSharpMemberInfo> _methods = [];
        private readonly CommonList<DSharpOperatorBuilder, IDSharpMemberInfo> _operators = [];
        private readonly CommonList<DSharpEventBuilder, IDSharpMemberInfo> _events = [];

        private readonly List<DSharpFieldBuilder> _globalVariables = [];
        private readonly List<DSharpMethodBuilder> _globalFunctions = [];
        private readonly Dictionary<int, DSharpCustomDelegateType> _actionTypes = [];
        private readonly Dictionary<int, DSharpCustomDelegateType> _funcTypes = [];
        private readonly Dictionary<IDSharpType, Dictionary<IDSharpMemberInfo, IDSharpMemberInfo>> _typesReplacedMembers = [];

        #region Controls

        internal T CreateMember<T>(Func<T> fabric)
            where T : IDSharpMemberInfo
        {
            var member = fabric();
            var membersList = GetMembersList(member.MemberType);
            membersList.Add(member);

            return member;
        }
        internal bool RemoveMember(DSharpMemberInfoBuilder member)
        {
            var membersList = GetMembersList(member.MemberType);
            ReferencesBuilder.RemoveReference(member);

            if (member is DSharpTypeBuilder typeBuilder)
            {
                _types.Remove(typeBuilder);

                foreach (var type in _types)
                {
                    type.RemoveBaseType(typeBuilder);
                }
            }

            return membersList.Remove(member);
        }
        internal DSharpTypeBuilder CreateType(string name, bool isGeneric, IDSharpType? parent)
        {
            if (isGeneric && parent == null)
            {
                throw new ArgumentException("Parent type should be specified for generic type");
            }

            return CreateMember<DSharpTypeBuilder>(() => new(this, isGeneric, parent, name));
        }

        public bool RemoveGlobalVariable(DSharpFieldBuilder variable)
        {
            if (_globalVariables.Remove(variable))
            {
                return RemoveMember(variable);
            }

            return false;
        }
        public bool RemoveGlobalFunction(DSharpMethodBuilder function)
        {
            if (_globalFunctions.Remove(function))
            {
                return RemoveMember(function);
            }

            return false;
        }
        public bool RemoveType(DSharpTypeBuilder type) => RemoveMember(type);
        public DSharpTypeBuilder CreateType(string name, IDSharpType? parent = null)
        {
            if (parent is DSharpTypeBuilder typeBuilder)
            {
                return typeBuilder.CreateChildType(name);
            }

            return CreateType(name, false, parent);
        }
        public DSharpFieldBuilder CreateGlobalVariable(string name)
        {
            return CreateMember<DSharpFieldBuilder>(() => new(this, null, name));
        }
        public DSharpMethodBuilder CreateGlobalFunction(string name)
        {
            return CreateMember<DSharpMethodBuilder>(() => new(this, null, name));
        }
        public IDSharpType FillGeneric(IDSharpType genericType, params IEnumerable<IDSharpType> genericParameters)
        {
            return FillGeneric(genericType, out _, genericParameters);
        }
        public IDSharpType FillGeneric(IDSharpType genericType, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers, params IEnumerable<IDSharpType> genericParameters)
        {
            return FillGeneric(genericType, null, out totalReplacedMembers, genericParameters);
        }
        public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType genericParameter)
        {
            return FillGeneric(genericType, genericParameter, out _);
        }
        public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType genericParameter, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers)
        {
            return FillGeneric(genericType, null, out totalReplacedMembers, genericParameter);
        }
        public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType? parent, params IEnumerable<IDSharpType> genericParameters)
        {
            return FillGeneric(genericType, parent, out _, genericParameters);
        }
        public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType? parent, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers, params IEnumerable<IDSharpType> genericParameters)
        {
            return FillGeneric(genericType, parent, null, out totalReplacedMembers, genericParameters);
        }
        public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType? parent, IDictionary<IDSharpMemberInfo, IDSharpMemberInfo>? extraReplacedMembers, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers, params IEnumerable<IDSharpType> genericParameters)
        {
            if (genericType.GenericTemplate != null)
            {
                genericType = genericType.GenericTemplate;
            }

            if (this.TryFindGenericImplementationType(genericType, out var result, genericParameters))
            {
                _typesReplacedMembers.TryGetValue(result, out totalReplacedMembers!);
                totalReplacedMembers ??= [];

                return result;
            }

            var genericsCount = genericParameters.Count();
            var genericTypes = genericType.GenericTypes;

            if (genericTypes.Count != genericsCount)
            {
                throw new ArgumentException($"Generic parameters count must match to amount of generic types in filling type. Required types {genericTypes.Count} for \"{genericType}\", got {genericsCount}.", nameof(genericParameters));
            }

            Dictionary<IDSharpType, IDSharpType> replacedTypes = [];
            int i = 0;

            foreach (var parameter in genericParameters)
            {
                var genericTypeParameter = genericTypes[i];

                if (!genericTypeParameter.CanReplaceGenericType(parameter))
                {
                    throw new ArgumentException($"Generic type {genericTypeParameter} can not be replaced by {parameter}");
                }

                replacedTypes.Add(genericTypeParameter, parameter);
                i++;
            }

            if (extraReplacedMembers != null)
            {
                foreach (var info in extraReplacedMembers)
                {
                    if (info.Key is IDSharpType typeKey &&
                        info.Value is IDSharpType typeValue)
                    {
                        replacedTypes.TryAdd(typeKey, typeValue);
                    }
                }
            }

            return ReplaceTypes(genericType, parent, replacedTypes, out totalReplacedMembers);
        }
        public IDSharpType ReplaceTypes<T>(IDSharpType genericType, IDSharpType? parent, IDictionary<T, T> replacedTypes)
            where T : IDSharpType
        {
            return ReplaceTypes(genericType, parent, replacedTypes, out _);
        }
        public IDSharpType ReplaceTypes<T>(IDSharpType genericType, IDSharpType? parent, IDictionary<T, T> replacedTypes, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers)
            where T : IDSharpType
        {
            Dictionary<IDSharpType, IDSharpType> types = [];

            foreach (var info in replacedTypes)
            {
                types.Add(info.Key, info.Value);
            }

            return ReplaceTypes(genericType, parent, types, out totalReplacedMembers);
        }
        public IDSharpType ReplaceTypes(IDSharpType genericType, IDSharpType? parent, IDictionary<IDSharpType, IDSharpType> replacedTypes)
        {
            return ReplaceTypes(genericType, parent, replacedTypes, out _);
        }
        public IDSharpType ReplaceTypes(IDSharpType genericType, IDSharpType? parent, IDictionary<IDSharpType, IDSharpType> replacedTypes, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers)
        {
            totalReplacedMembers = [];
            List<IDSharpType> parameters;

            if (genericType.GenericTemplate != null)
            {
                parameters = [with(genericType.GenericParameters.Count)];

                for (int p = 0; p < genericType.GenericParameters.Count; p++)
                {
                    if (!replacedTypes.TryGetValue(genericType.GenericParameters[p], out var replaced))
                    {
                        replaced = genericType.GenericParameters[p];
                    }

                    parameters.Add(replaced);
                }
            }
            else
            {
                parameters = [.. genericType.GenericTypes.Select(t => replacedTypes[t])];
            }

            return MakeGenericType(genericType, parameters);
            totalReplacedMembers = [];
            var replacedMembers = totalReplacedMembers;
            DSharpAssemblyBuilder assemblyBuilder = this;

            if (genericType.Assembly is DSharpAssemblyBuilder genericTypeAssemblyBuilder)
            {
                assemblyBuilder = genericTypeAssemblyBuilder;
            }
            if (genericType is DSharpTypeBuilder genericTypeBuilder &&
                genericTypeBuilder.SetupHandler != null)
            {
                genericTypeBuilder.SetupHandler();
                genericTypeBuilder.SetupHandler = null;
            }

            var newType = assemblyBuilder.CreateType(genericType.Name, parent);
            newType.Access = genericType.Access;
            newType.IsStatic = genericType.IsStatic;
            newType.IsAbstract = genericType.IsAbstract;
            newType.ObjectType = genericType.ObjectType;
            newType.IsSealed = genericType.IsSealed;
            newType.Namespace = genericType.Namespace;
            newType.GenericTemplate = genericType.GenericTemplate ?? genericType;
            newType.Attributes.AddRange(genericType.Attributes);

            if (parent != null)
            {
                replacedTypes.TryAdd(genericType, newType);
            }

            int i = 0;
            var genericTypes = genericType.GenericTemplate == null ? genericType.GenericTypes : genericType.GenericParameters;

            try
            {
                foreach (var parameter in genericTypes)
                {
                    if (replacedTypes.TryGetValue(parameter, out var replacedGenericType))
                    {
                        if (!parameter.CanReplaceGenericType(replacedGenericType))
                        {
                            throw new ArgumentException($"Generic type {parameter} can not be replaced by {replacedGenericType}");
                        }
                    }
                    else if (!parameter.TryFillRecursive(this, replacedTypes, null, out replacedGenericType))
                    {
                        throw new InvalidOperationException($"Type for replacing generic type \"{parameter}\" in \"{genericType}\" not provided");
                    }

                    newType.GenericParameters.Add(GetTypeToken(replacedGenericType));
                    replacedMembers.Add(parameter, replacedGenericType);
                    i++;
                }
                foreach (var genericTypeBaseType in genericType.BaseTypes)
                {
                    var currentBaseType = ReplaceGenericParameters(genericTypeBaseType, replacedTypes);
                    newType.AddBaseType(GetTypeToken(currentBaseType));
                }
                foreach (var field in genericType.Fields)
                {
                    var newField = newType.CreateField(field.Name);
                    newField.IsReadOnly = field.IsReadOnly;
                    newField.RawValue = field.RawValue;
                    newField.OriginalField = field;

                    SetupMember(newField, field);
                    replacedMembers.Add(field, newField);
                }
                foreach (var property in genericType.Properties)
                {
                    var newProperty = newType.CreateProperty(property.Name);
                    SetupProperty(newProperty, property);

                    replacedMembers.Add(property, newProperty);
                }
                foreach (var @event in genericType.Events)
                {
                    var newEvent = newType.CreateEvent(@event.Name);
                    SetupMember(newEvent, @event);

                    newEvent.EventType = GetTypeToken(ReplaceGenericParameters(@event.EventType, replacedTypes));
                    newEvent.OriginalEvent = @event;

                    ProcessMethod(newEvent.AddMethod, @event.AddMethod);
                    ProcessMethod(newEvent.RemoveMethod, @event.RemoveMethod);
                    SetupImplementations(@event.ImplementedEvents, newEvent.AddImplementedEvent);

                    replacedMembers.Add(@event, newEvent);
                }
                foreach (var indexer in genericType.Indexers)
                {
                    var newIndexer = newType.CreateIndexer();
                    SetupProperty(newIndexer, indexer);
                    SetupParameters(newIndexer.Parameters, indexer.Parameters);

                    replacedMembers.Add(newIndexer, indexer);
                }
                foreach (var @operator in genericType.CastOperators)
                {
                    DSharpOperatorBuilder newOperator;

                    if (@operator.Type == DSharpOperatorType.Implicit)
                    {
                        newOperator = newType.CreateImplicitOperator();
                    }
                    else
                    {
                        newOperator = newType.CreateExplicitOperator();
                    }

                    SetupOperator(newOperator, @operator);

                    replacedMembers.Add(newOperator, newOperator);
                }
                foreach (var @operator in genericType.Operators)
                {
                    DSharpOperatorBuilder newOperator;

                    if (@operator.BinaryOperator != null)
                    {
                        newOperator = newType.CreateOperator(@operator.BinaryOperator.Value);
                    }
                    else
                    {
                        newOperator = newType.CreateOperator(@operator.UnaryOperator.GetValueOrDefault());
                    }

                    SetupOperator(newOperator, @operator);

                    replacedMembers.Add(newOperator, newOperator);
                }
                foreach (var method in genericType.Methods)
                {
                    if (method.MethodType != DSharpMethodType.Default)
                    {
                        continue;
                    }

                    var newMethod = newType.CreateMethod(method.Name);
                    ProcessMethod(newMethod, method);
                }
                foreach (var constructor in genericType.Constructors)
                {
                    if (replacedMembers.ContainsKey(constructor))
                    {
                        continue;
                    }

                    var newConstructor = newType.CreateConstructor();
                    ProcessMethod(newConstructor, constructor);
                }
                foreach (var childType in genericType.ChildrenTypes)
                {
                    ReplaceTypes(childType, newType, replacedTypes, out var childReplacedMembers);

                    foreach (var info in childReplacedMembers)
                    {
                        replacedMembers.TryAdd(info.Key, info.Value);
                    }
                }

                if (genericType.Finalizer != null)
                {
                    var newFinalizer = newType.CreateFinalizer();
                    ProcessMethod(newFinalizer, genericType.Finalizer);
                }
                if (genericType.Initializer != null)
                {
                    var newInitializer = newType.CreateInitializer(false);
                    ProcessMethod(newInitializer, genericType.Initializer);
                }
                if (genericType.StaticInitializer != null)
                {
                    var newStaticInitializer = newType.CreateInitializer(true);
                    ProcessMethod(newStaticInitializer, genericType.StaticInitializer);
                }
            }
            catch
            {
                assemblyBuilder.RemoveType(newType);
                throw;
            }

            void SetupImplementations<T>(IEnumerable<T> implementations, Action<T> addImplementation)
                where T : IDSharpMemberInfo
            {
                foreach (var implementation in implementations)
                {
                    if (implementation.DeclaringType == null)
                    {
                        continue;
                    }

                    var replacedType = ReplaceGenericParameters(implementation.DeclaringType, replacedTypes);

                    if (replacedType == implementation.DeclaringType)
                    {
                        addImplementation(implementation);
                        continue;
                    }

                    bool IsSame(IDSharpMemberInfo member)
                    {
                        return implementation.Name == member.Name &&
                               implementation.Access == member.Access;
                    }
                    bool TypesEquals(IDSharpType oldType, IDSharpType newType)
                    {
                        if (oldType.IsGeneric && newType.IsGeneric)
                        {
                            return oldType.CanReplaceGenericType(newType);
                        }

                        return newType.IsAssignableTo(oldType);
                    }

                    if (implementation is IDSharpIndexerInfo indexer)
                    {
                        var newIndexer = replacedType.GetIndexers(i => IsSame(i) && TypesEquals(indexer.PropertyType, i.PropertyType) &&
                                                                       i.GetterAccess == indexer.GetterAccess &&
                                                                       i.SetterAccess == indexer.SetterAccess &&
                                                                       i.Parameters.Select(p => p.Type).IsAssignableTo(indexer.Parameters.Select(p => p.Type))).FirstOrDefault();

                        if (newIndexer == null)
                        {
                            throw new InvalidOperationException($"Unable to find new generic indexer implementation for \"{implementation}\"");
                        }

                        addImplementation((T)newIndexer);
                    }
                    else if (implementation is IDSharpPropertyInfo property)
                    {
                        var newProperty = replacedType.GetProperties(p => IsSame(p) && TypesEquals(property.PropertyType, p.PropertyType) &&
                                                                          p.GetterAccess == property.GetterAccess &&
                                                                          p.SetterAccess == property.SetterAccess).FirstOrDefault();

                        if (newProperty == null)
                        {
                            throw new InvalidOperationException($"Unable to find new generic property implementation for \"{implementation}\"");
                        }

                        addImplementation((T)newProperty);
                    }
                    else if (implementation is IDSharpEventInfo @event)
                    {
                        var newEvent = replacedType.GetEvents(p => IsSame(p) && TypesEquals(@event.EventType, p.EventType)).FirstOrDefault();

                        if (newEvent == null)
                        {
                            throw new InvalidOperationException($"Unable to find new generic event implementation for \"{implementation}\"");
                        }

                        addImplementation((T)newEvent);
                    }
                    else if (implementation is IDSharpMethodInfo method)
                    {
                        var newMethod = replacedType.GetMethods(m => IsSame(m) &&
                                                                     m.Parameters.Select(p => p.Type).IsAssignableTo(method.Parameters.Select(p => p.Type)) &&
                                                                     m.GenericParameters.IsAssignableTo(method.GenericParameters)).FirstOrDefault()
                            ?? throw new InvalidOperationException($"Unable to find new generic method implementation for \"{implementation}\"");
                        addImplementation((T)newMethod);
                    }
                }
            }
            void SetupMember(DSharpMemberInfoBuilder newMember, IDSharpMemberInfo member)
            {
                newMember.Access = member.Access;
                newMember.IsStatic = member.IsStatic;
                newMember.IsUnsafe = member.IsUnsafe;

                newMember.Attributes.AddRange(member.Attributes);
            }
            void SetupOperator(DSharpOperatorBuilder newOperator, IDSharpOperatorInfo @operator)
            {
                SetupMember(newOperator, @operator);

                newOperator.Type = @operator.Type;
                newOperator.BinaryOperator = @operator.BinaryOperator;
                newOperator.UnaryOperator = @operator.UnaryOperator;
                newOperator.OriginalOperator = @operator;

                ProcessMethod(newOperator.Method, @operator.Method);

                foreach (var parameter in @operator.Parameters)
                {
                    var newParameterType = ReplaceGenericParameters(parameter.Type, replacedTypes);
                    DSharpMethodBuilderParameter newParameter = new(this)
                    {
                        Mode = parameter.Mode,
                        Name = parameter.Name,
                        Type = GetTypeToken(newParameterType)
                    };
                    newOperator.Parameters.Add(newParameter);
                }
            }
            void SetupProperty(DSharpPropertyBuilder newProperty, IDSharpPropertyInfo property)
            {
                SetupMember(newProperty, property);

                newProperty.IsSealed = property.IsSealed;
                newProperty.IsAbstract = property.IsAbstract;
                newProperty.IsVirtual = property.IsVirtual;
                newProperty.PropertyType = GetTypeToken(ReplaceGenericParameters(property.PropertyType, replacedTypes));
                newProperty.OverrideProperty = property.OverrideProperty;
                newProperty.OriginalProperty = property;
                newProperty.CanRead = property.CanRead;
                newProperty.CanWrite = property.CanWrite;
                newProperty.GetterAccess = property.Getter?.Access ?? DSharpAccessModifier.Public;
                newProperty.SetterAccess = property.Setter?.Access ?? DSharpAccessModifier.Public;

                if (property.Getter != null)
                {
                    var getter = newProperty.CreateGetter();
                    ProcessMethod(getter, property.Getter);
                }
                if (property.Setter != null)
                {
                    var setter = newProperty.CreateSetter();
                    ProcessMethod(setter, property.Setter);
                }

                SetupImplementations(property.ImplementedProperties, newProperty.AddImplementedProperty);
            }
            void SetupParameters(IList<DSharpMethodBuilderParameter> newParameters, IReadOnlyList<IDSharpParameterInfo> parameters)
            {
                foreach (var parameter in parameters)
                {
                    newParameters.Add(new(this, parameter)
                    {
                        Type = GetTypeToken(ReplaceGenericParameters(parameter.Type, replacedTypes))
                    });
                }
            }
            void ProcessMethod(DSharpMethodBuilder newMethod, IDSharpMethodInfo method)
            {
                SetupMember(newMethod, method);

                newMethod.IsAbstract = method.IsAbstract;
                newMethod.IsVirtual = method.IsVirtual;
                newMethod.IsExtern = method.IsExtern;
                newMethod.OriginalMethod = method;

                if (method.ReturnType != null)
                {
                    var newReturnType = ReplaceGenericParameters(method.ReturnType, replacedTypes);
                    newMethod.ReturnType = GetTypeToken(newReturnType);
                }
                if (newMethod.MethodType != DSharpMethodType.Getter &&
                    newMethod.MethodType != DSharpMethodType.Setter)
                {
                    var genericParameters = method.GenericParameters;

                    foreach (var genericParameter in genericParameters)
                    {
                        var newGenericParameter = newMethod.CreateGenericParameter(genericParameter.Name);
                        newGenericParameter.GenericAttributes = genericParameter.GenericAttributes;

                        replacedMembers.Add(genericParameter, newGenericParameter);
                        replacedTypes.Add(genericParameter, newGenericParameter);
                    }
                    foreach (var genericParameter in genericParameters)
                    {
                        if (!replacedTypes.TryGetValue(genericParameter, out var newGenericParameter) ||
                            newGenericParameter is not DSharpTypeBuilder parameterBuilder)
                        {
                            continue;
                        }
                        foreach (var baseType in genericParameter.BaseTypes)
                        {
                            var replacedType = ReplaceGenericParameters(baseType, replacedTypes);
                            parameterBuilder.AddBaseType(replacedType);
                        }
                    }

                    SetupParameters(newMethod.Parameters, method.Parameters);
                    SetupImplementations(method.ImplementedMethods, newMethod.AddImplementedMethod);
                }

                newMethod.OverrideMethod = method.OverrideMethod;

                replacedMembers.TryAdd(method, newMethod);
            }

            replacedMembers.TryAdd(genericType, newType);

            foreach (var info in replacedTypes)
            {
                replacedMembers.TryAdd(info.Key, info.Value);
            }

            newType._templatedMembers = new ReadOnlyDictionary<IDSharpMemberInfo, IDSharpMemberInfo>(replacedMembers);
            newType._replacedTypes = new(replacedTypes);
            _typesReplacedMembers.TryAdd(newType, totalReplacedMembers);

            return newType;
        }
        public IDSharpType ReplaceGenericParameters(IDSharpType genericType, IReadOnlyDictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers)
        {
            Dictionary<IDSharpType, IDSharpType> replacedTypes = [];

            foreach (var info in replacedMembers)
            {
                if (info.Key is IDSharpType sourceType &&
                    info.Value is IDSharpType destinationType)
                {
                    replacedTypes.Add(sourceType, destinationType);
                }
            }

            return ReplaceGenericParameters(genericType, replacedTypes);
        }
        public IDSharpType ReplaceGenericParameters(IDSharpType genericType, IDictionary<IDSharpType, IDSharpType> replacedTypes)
        {
            if (replacedTypes.Count == 0)
            {
                return genericType;
            }
            if (replacedTypes.TryGetValue(genericType, out var directReplacedType))
            {
                return directReplacedType;
            }

            IDSharpType[] baseTypeGenericParameters = [.. genericType.GenericParameters];
            IDSharpType[] baseTypeGenericTypes = [.. genericType.GenericTypes];

            bool ReplaceTypes(IDSharpType[] types)
            {
                bool replaced = false;

                for (int i = 0; i < types.Length; i++)
                {
                    var parameter = types[i];

                    if (replacedTypes.TryGetValue(parameter, out var replacedType))
                    {
                        types[i] = replacedType;
                        replaced = true;
                    }
                }

                return replaced;
            }

            IDSharpType[] newTypes;

            if (baseTypeGenericParameters.Length > 0)
            {
                newTypes = baseTypeGenericParameters;

                if (!ReplaceTypes(baseTypeGenericParameters))
                {
                    return genericType;
                }
            }
            else if (baseTypeGenericTypes.Length > 0)
            {
                newTypes = baseTypeGenericTypes;

                if (!ReplaceTypes(baseTypeGenericTypes))
                {
                    return genericType;
                }
            }
            else
            {
                return genericType;
            }

            return FillGeneric(genericType, newTypes);
        }
        public IDSharpType CreateArray(IDSharpType elementType)
        {
            return FillGeneric(ArrayBaseType.Type, elementType);
        }
        public IDSharpType CreateSpan(IDSharpType elementType)
        {
            return FillGeneric(SpanTypeInfo.Type, elementType);
        }
        public IDSharpType CreateNullable(IDSharpType type)
        {
            if (type.IsValueType())
            {
                if (type.GenericTemplate == NullableType)
                {
                    return type;
                }

                return FillGeneric(NullableType, type);
            }

            return type;
        }
        public IDSharpType CreatePointer(IDSharpType elementType)
        {
            if (elementType == VoidType)
            {
                return PointerType;
            }

            return FillGeneric(TypedPointerTypeInfo.Type, elementType);
        }

        public IDSharpType MakeGenericType(IDSharpType genericType, params IReadOnlyList<IDSharpType> parameters)
        {
            genericType = genericType.GenericTemplate ?? genericType;

            if (genericType.GenericTypes.Count != parameters.Count)
            {
                throw new ArgumentException($"Generic parameters count not match to generic types count at \"{genericType}\"", nameof(parameters));
            }

            if (_genericTypes.TryGetValue(genericType, out var alreadyCreatedTypes))
            {
                var type = alreadyCreatedTypes.FirstOrDefault(t => t.GenericParameters.SequenceEqual(parameters));

                if (type != null)
                {
                    return type;
                }
            }
            else
            {
                alreadyCreatedTypes = [];
                _genericTypes.Add(genericType, alreadyCreatedTypes);
            }

            DSharpGenericType result = new(ExternalMembersRegistration, genericType, parameters, null);
            alreadyCreatedTypes.Add(result);

            return result;
        }

        private readonly Dictionary<IDSharpType, List<IDSharpType>> _genericTypes = [];

        #endregion

        #region Type searching

        public DSharpCustomDelegateType GetActionType(int parametersCount)
        {
            if (!_actionTypes.TryGetValue(parametersCount, out var type))
            {
                if (0 >= parametersCount)
                {
                    return ActionTypeInfo;
                }
                else
                {
                    type = DSharpCustomDelegateType.Create(GetType(DSharpBuildInTypes.Extra.GetAction(parametersCount)));

                }
                _actionTypes.Add(parametersCount, type);
            }

            return type;
        }
        public DSharpCustomDelegateType GetFuncType(int parametersCount)
        {
            if (0 >= parametersCount)
            {
                return FuncTypeInfo;
            }

            if (!_funcTypes.TryGetValue(parametersCount, out var type))
            {
                type = DSharpCustomDelegateType.Create(GetType(DSharpBuildInTypes.Extra.GetFunc(parametersCount)));
                _funcTypes.Add(parametersCount, type);
            }

            return type;
        }

        public DSharpTypeToken GetTypeToken(string fullName)
        {
            if (TryGetTypeToken(fullName, out var token))
            {
                return token;
            }

            throw new ArgumentException($"Unknown type: {fullName}", nameof(fullName));
        }
        public DSharpTypeToken GetTypeToken(IDSharpMemberInfo type)
        {
            return ReferencesBuilder.GetReference(type).ReferenceToken;
        }
        public bool TryGetStandardType(string name, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            if (DSharpBuildInTypes.TryGetTypeInfo(name, out var info) &&
                TryGetTypeToken(info.FullName, out result))
            {
                return true;
            }

            result = null;

            return false;
        }
        public bool TryGetTypeToken(string fullName, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            result = null;
            var type = _types.List.FirstOrDefault(t => t.FullName == fullName);

            if (type != null)
            {
                result = type.GetReference().ReferenceToken;
                return true;
            }

            int referenceIndex = 0;

            foreach (var reference in References)
            {
                if (reference.TryGetType(fullName, out var referencedType))
                {
                    result = ReferencesBuilder.GetReference(referencedType).ReferenceToken;
                    return true;
                }

                referenceIndex++;
            }

            return false;
        }
        public bool TryGetTypeToken(string? @namespace, string name, List<DSharpTypeToken>? genericTypeTokens, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            result = null;
            List<IDSharpType>? genericTypes = null;
            int genericTypesCount = 0;
            var currentFullName = name;
            IDSharpType? foundAssignableTemplate = null;

            if (@namespace != null)
            {
                currentFullName = $"{@namespace}.{name}";
            }

            if (genericTypeTokens != null && genericTypeTokens.Count > 0)
            {
                genericTypes = [];

                foreach (var token in genericTypeTokens)
                {
                    genericTypes.Add((IDSharpType)GetType(token));
                }

                genericTypesCount = genericTypes.Count;
            }

            bool? IsValid(IDSharpType type)
            {
                var fullName = GetFullName(type);

                if (fullName != currentFullName)
                {
                    return false;
                }

                if (type.GenericTemplate != null)
                {
                    var genericParameters = type.GenericParameters;

                    if (genericParameters.Count == 0 && genericTypesCount == 0)
                    {
                        return true;
                    }
                    if (genericParameters.Count != genericTypesCount)
                    {
                        return false;
                    }

                    return genericParameters.SequenceEqual(genericTypes!);
                }

                var typeGenerics = type.GenericTypes;

                if (typeGenerics.Count == 0 && genericTypesCount == 0)
                {
                    return true;
                }
                if (typeGenerics.Count != genericTypesCount)
                {
                    return false;
                }
                if (typeGenerics.SequenceEqual(genericTypes!))
                {
                    return true;
                }

                for (int i = 0; i < typeGenerics.Count; i++)
                {
                    if (!typeGenerics[i].CanReplaceGenericType(genericTypes![i]))
                    {
                        throw new ArgumentException($"\"{genericTypes[i]}\" can not replace generic type in \"{type}\" at {i} index");
                    }
                }

                return null;
            }
            string GetFullName(IDSharpType type)
            {
                string name = string.Empty;
                var declaringType = type;

                while (declaringType != null)
                {
                    if (string.IsNullOrEmpty(name))
                    {
                        name = declaringType.Name;
                    }
                    else
                    {
                        name = $"{declaringType.Name}.{name}";
                    }

                    if (declaringType.DeclaringType == null)
                    {
                        break;
                    }

                    declaringType = declaringType.DeclaringType;
                }

                if (declaringType?.Namespace != null)
                {
                    name = $"{declaringType.Namespace}.{name}";
                }

                return name;
            }
            DSharpTypeToken? Check(IEnumerable<IDSharpType> types)
            {
                foreach (var type in types)
                {
                    var validateResult = IsValid(type);

                    if (validateResult == false)
                    {
                        continue;
                    }
                    if (validateResult == null)
                    {
                        foundAssignableTemplate = type;
                        continue;
                    }

                    return GetTypeToken(type);
                }

                return null;
            }

            result = Check(_types);

            if (result == null)
            {
                foreach (var reference in References)
                {
                    result = Check(reference.Types);

                    if (result != null)
                    {
                        break;
                    }
                }
            }

            if (result != null)
            {
                return true;
            }
            else if (foundAssignableTemplate != null)
            {
                var newType = FillGeneric(foundAssignableTemplate, genericTypes!);
                result = GetTypeToken(newType);
                return true;
            }

            return false;
        }
        public IDSharpType GetType(string fullName)
        {
            if (!TryGetType(fullName, out var type))
            {
                throw new ArgumentException($"Unknown type: {fullName}", nameof(fullName));
            }

            return type;
        }
        public IDSharpType GetType(DSharpLiteralType literalType)
        {
            return literalType switch
            {
                DSharpLiteralType.Null => NullType,
                DSharpLiteralType.String => StringType,
                DSharpLiteralType.Char => CharType,
                DSharpLiteralType.Bool => BoolType,
                DSharpLiteralType.Int => Int32Type,
                DSharpLiteralType.UInt => UInt32Type,
                DSharpLiteralType.Long => Int64Type,
                DSharpLiteralType.ULong => UInt64Type,
                DSharpLiteralType.Short => ShortType,
                DSharpLiteralType.UShort => UShortType,
                DSharpLiteralType.Byte => ByteType,
                DSharpLiteralType.SByte => SByteType,
                DSharpLiteralType.NInt => NIntType,
                DSharpLiteralType.NUInt => NUIntType,
                DSharpLiteralType.Decimal => DecimalType,
                DSharpLiteralType.Double => DoubleType,
                DSharpLiteralType.Float => SingleType,
                _ => throw new ArgumentException($"Invalid literal type: {literalType}", nameof(literalType))
            };
        }
        public IDSharpType? GetTypeOrDefault(string fullName)
        {
            if (TryGetType(fullName, out var type))
            {
                return type;
            }

            return null;
        }
        public IDSharpMemberInfo? GetTypeOrDefault(DSharpTypeToken? token)
        {
            if (token == null)
            {
                return null;
            }

            return GetType(token);
        }
        public IDSharpMemberInfo GetType(DSharpTypeToken token)
        {
            return token.Resolve();
        }
        public IDSharpMemberInfo GetType(DSharpMetadataToken metadata)
        {
            if (metadata.Mode == DSharpMetadataTokenMode.Local)
            {
                if (metadata.IsGeneric)
                {
                    return ExternalMembersRegistration[metadata];
                }

                return Members[metadata.Type][metadata.Index];
            }

            return ReferencesBuilder.GetReference(metadata.Index).Reference.Resolve();
        }
        public IDSharpType GetType(TypeInfoNode typeInfo)
        {
            return GetType(typeInfo.GetFullName(true, false));
        }
        public IDSharpFieldInfo[] GetGlobalVariables() => [.. _globalVariables];
        public IDSharpMethodInfo[] GetGlobalFunctions() => [.. GlobalFunctions];
        public List<IDSharpType> GetTypes(string fullName)
        {
            List<IDSharpType> result = [.. Types.Where(t => t.FullName == fullName)];

            foreach (var reference in References)
            {
                var types = reference.Types.Where(t => t.FullName == fullName);
                result.AddRange(types);
            }

            return result;
        }
        public List<IDSharpType> GetTypes(string? @namespace, string name)
        {
            List<IDSharpType> result = [.. Types.Where(t => t.Namespace == @namespace &&
                                                            t.Name == name)];

            foreach (var reference in References)
            {
                var types = reference.Types.Where(t => t.Namespace == @namespace &&
                                                       t.Name == name);
                result.AddRange(types);
            }

            return result;
        }
        public bool TryGetType(string fullName, [NotNullWhen(true)] out IDSharpType? result)
        {
            result = _types.List.Union(_genericTypes.SelectMany(static p => p.Value)).FirstOrDefault(t => t.FullName == fullName);

            if (result != null)
            {
                return true;
            }

            foreach (var assembly in References)
            {
                result = assembly.Types.FirstOrDefault(t => t.FullName == fullName);

                if (result != null)
                {
                    return true;
                }
            }

            return false;
        }

        public DSharpAssemblyMemberInfo GetMemberInfo(IDSharpMemberInfo memberInfo)
        {
            var memberType = memberInfo.MemberType;
            var members = GetMembersList(memberType);

            return new(memberType, members.IndexOf(memberInfo));
        }
        public IDSharpMemberInfo GetMember(DSharpAssemblyMemberInfo assemblyMemberInfo)
        {
            return GetMembersList(assemblyMemberInfo.MemberType)[assemblyMemberInfo.Index];
        }

        private IList<IDSharpMemberInfo> GetMembersList(DSharpMetadataTokenType type)
        {
            return type switch
            {
                DSharpMetadataTokenType.TypeDefinition => _types,
                DSharpMetadataTokenType.Field => _fields,
                DSharpMetadataTokenType.Method => _methods,
                DSharpMetadataTokenType.Property => _properties,
                DSharpMetadataTokenType.Indexer => _indexers,
                DSharpMetadataTokenType.Operator => _operators,
                DSharpMetadataTokenType.Event => _events,
                _ => throw new ArgumentException($"Unknown member type: {type}", nameof(type))
            };
        }

        public DSharpMetadataToken CreateToken(IDSharpMemberInfo memberInfo)
        {
            return ReferencesBuilder.GetReference(memberInfo).ReferenceToken;
        }

        #endregion

        #region Constants

        public const string VarName = "var";

        #endregion

        #region Classes

        private class MembersDictionary(DSharpAssemblyBuilder builder)
            : IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>
        {
            public IReadOnlyList<IDSharpMemberInfo> this[DSharpMetadataTokenType key] => GetMembersList(key);
            public IEnumerable<DSharpMetadataTokenType> Keys => DSharpMetadataTokenTypeHelper.Values.Skip(1);
            public IEnumerable<IReadOnlyList<IDSharpMemberInfo>> Values => Keys.Select(k => GetMembersList(k));
            public int Count => DSharpMetadataTokenTypeHelper.Values.Length - 1;

            private readonly Dictionary<DSharpMetadataTokenType, ReadOnlyCollection<IDSharpMemberInfo>> _memberCollections = [];

            #region Controls

            public bool ContainsKey(DSharpMetadataTokenType key) => key != DSharpMetadataTokenType.Invalid &&
                                                                    DSharpMetadataTokenTypeHelper.Values.Contains(key);
#pragma warning disable CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
            public bool TryGetValue(DSharpMetadataTokenType key, [NotNullWhen(true)] out IReadOnlyList<IDSharpMemberInfo>? value)
#pragma warning restore CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
            {
                if (key == DSharpMetadataTokenType.Invalid)
                {
                    value = null;
                    return false;
                }

                value = GetMembersList(key);

                return true;
            }

            private ReadOnlyCollection<IDSharpMemberInfo> GetMembersList(DSharpMetadataTokenType type)
            {
                if (!_memberCollections.TryGetValue(type, out var members))
                {
                    members = new(builder.GetMembersList(type));
                    _memberCollections.Add(type, members);
                }

                return members;
            }

            #endregion

            #region Enumerable

            public IEnumerator<KeyValuePair<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>> GetEnumerator()
            {
                for (int i = 1; i < DSharpMetadataTokenTypeHelper.Values.Length; i++)
                {
                    var type = DSharpMetadataTokenTypeHelper.Values[i];
                    yield return new(type, GetMembersList(type));
                }
            }
            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            #endregion
        }

        #endregion
    }
}
