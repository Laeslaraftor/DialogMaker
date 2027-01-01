using DialogMaker.Core.Scripting.Runtime.Executor.Bytecode;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo
{
    /// <summary>
    /// Runtime types provides. It builds and stores runtime information about D# types
    /// </summary>
    /// <param name="assembly">Assembly that contains providing types information</param>
    /// <param name="memoryManager">Memory manager for allocating memory for runtime information</param>
    public unsafe class DSharpRuntimeInformationProvider(IDSharpAssembly assembly, DSharpVmMemoryManager memoryManager) : DSharpDisposable
    {
        /// <summary>
        /// Assembly that contains providing types information
        /// </summary>
        public IDSharpAssembly Assembly { get; } = assembly;
        /// <summary>
        /// Information about runtime helper type
        /// </summary>
        public DSharpRuntimeHelperType RuntimeHelperType { get; } = DSharpRuntimeHelperType.Create(assembly);
        /// <summary>
        /// D# virtual machine
        /// </summary>
        public DSharpVm? Vm { get; set; }
        /// <summary>
        /// Enable types initialization
        /// </summary>
        public bool InitializeTypes { get; set; } = true;
        public DSharpRuntimeTypeInfo* Object
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Object);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* String
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.String);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Byte
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Byte);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* SByte
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.SByte);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Int16
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Int16);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* UInt16
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.UInt16);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Int32
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Int32);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* UInt32
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.UInt32);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Int64
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Int64);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* UInt64
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.UInt64);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Single
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Single);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Double
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Double);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Decimal
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Decimal);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* IntPtr
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.IntPtr);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* UIntPtr
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.UIntPtr);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Char
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Char);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Boolean
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Boolean);
                }

                return field;
            }
        }
        public DSharpRuntimeTypeInfo* Exception
        {
            get
            {
                if (field == null)
                {
                    field = GetRuntimeInfo(DSharpBuildInTypes.Extra.Exception);
                }

                return field;
            }
        }

        private readonly Dictionary<IDSharpAssembly, CachedRuntimeInformation> _cachedInformation = [];
        private readonly Dictionary<nint, IDSharpMemberInfo> _runtimeInformationMembers = [];
        private readonly DSharpVmMemoryManager _memoryManager = memoryManager;
        private readonly DSharpRuntimeTypeInfo*[] _literalTypes = new DSharpRuntimeTypeInfo*[DSharpLiteralTypeHelper.Values.Length];

        #region Controls

        /// <summary>
        /// Get runtime type info for literal
        /// </summary>
        /// <param name="type">Literal type for getting it runtime type</param>
        /// <returns>Runtime type info</returns>
        /// <exception cref="ArgumentException">Invalid literal type</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeTypeInfo* GetRuntimeInfo(DSharpLiteralType type)
        {
            var runtimeType = _literalTypes[(int)type];

            if (runtimeType == null)
            {
                runtimeType = type switch
                {
                    DSharpLiteralType.Bool => Boolean,
                    DSharpLiteralType.Byte => Byte,
                    DSharpLiteralType.SByte => SByte,
                    DSharpLiteralType.Char => Char,
                    DSharpLiteralType.Short => Int16,
                    DSharpLiteralType.UShort => UInt16,
                    DSharpLiteralType.Int => Int32,
                    DSharpLiteralType.UInt => UInt32,
                    DSharpLiteralType.Long => Int64,
                    DSharpLiteralType.ULong => UInt64,
                    DSharpLiteralType.NInt => IntPtr,
                    DSharpLiteralType.NUInt => UIntPtr,
                    DSharpLiteralType.Float => Single,
                    DSharpLiteralType.Double => Double,
                    DSharpLiteralType.Decimal => Decimal,
                    DSharpLiteralType.String => String,
                    _ => throw new ArgumentException($"Invalid literal type: {type}", nameof(type))
                };

                _literalTypes[(int)type] = runtimeType;
            }

            return runtimeType;
        }
        /// <summary>
        /// Get runtime information about specified type
        /// </summary>
        /// <param name="type">Type for getting runtime information</param>
        /// <returns>Runtime information about specified type</returns>
        /// <exception cref="ObjectDisposedException"></exception>
        public DSharpRuntimeTypeInfo* GetRuntimeInfo(IDSharpType type)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);

            if (!TryGetType(type, out var typeReference))
            {
                var pointer = (DSharpRuntimeTypeInfo**)_memoryManager.Allocate(DSharpMemoryBlockType.TypeInformation, sizeof(nint));
                AddType(type, pointer);

                typeReference = CreateTypeInfo(type, pointer);
                *pointer = typeReference;

                _runtimeInformationMembers.Add((nint)typeReference, type);

                Initialize(typeReference);
            }

            return typeReference;
        }
        /// <summary>
        /// Get runtime information about specified type
        /// </summary>
        /// <param name="assembly">Assembly that contains reference to which points provided metadata token</param>
        /// <param name="metadataToken">Metadata token of type for getting runtime information</param>
        /// <returns>Runtime information about specified type</returns>
        /// <exception cref="ObjectDisposedException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeTypeInfo* GetRuntimeInfo(IDSharpAssembly assembly, DSharpMetadataToken metadataToken)
        {
            var member = assembly.GetType(metadataToken);

            if (member is not IDSharpType type)
            {
                throw new InvalidOperationException($"Assembly \"{Assembly}\" return unexpected member \"{member}\" with token \"{metadataToken}\" when was required type");
            }

            return GetRuntimeInfo(type);
        }
        /// <summary>
        /// Get runtime information about specified type
        /// </summary>
        /// <param name="buildInTypeInfo">Information about build-in type</param>
        /// <returns>Runtime information about specified type</returns>
        /// <exception cref="ObjectDisposedException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeTypeInfo* GetRuntimeInfo(DSharpBuildInTypeInfo buildInTypeInfo)
        {
            var type = Assembly.GetType(buildInTypeInfo);
            return GetRuntimeInfo(type);
        }
        /// <summary>
        /// Get runtime bytecode for specified method
        /// </summary>
        /// <param name="runtimeMethodInfo">Method for finding and parsing bytecode</param>
        /// <returns>Runtime bytecode</returns>
        /// <exception cref="InvalidOperationException">Unable to get bytecode for extern method</exception>
        public DSharpRuntimeBytecode* GetRuntimeBytecode(DSharpRuntimeMethodInfo* runtimeMethodInfo)
        {
            if (runtimeMethodInfo->ParsedBytecode != null)
            {
                return runtimeMethodInfo->ParsedBytecode;
            }
            if (runtimeMethodInfo->IsExtern)
            {
                throw new InvalidOperationException("Unable to get bytecode for extern method");
            }

            var methodInfo = (IDSharpMethodInfo)_runtimeInformationMembers[(nint)runtimeMethodInfo];
            runtimeMethodInfo->ParsedBytecode = DSharpRuntimeBytecode.Parse(_memoryManager, this, methodInfo, runtimeMethodInfo);

            return runtimeMethodInfo->ParsedBytecode;
        }
        /// <summary>
        /// Get runtime information about provided method
        /// </summary>
        /// <param name="methodInfo">Method for which need to get runtime information</param>
        /// <returns>Runtime information about provided method</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeMethodInfo* GetMethod(IDSharpMethodInfo methodInfo)
        {
            var cachedInfo = GetCachedRuntimeInfo(methodInfo);
            var result = GetMember(methodInfo, cachedInfo.Methods, static t => t.AsPointer()->Methods, false);

            if (result == null)
            {
                result = GetMember(methodInfo, cachedInfo.Methods, static t => t.AsPointer()->Constructors);
            }

            return result;
        }
        /// <summary>
        /// Get runtime information about method in provided assembly with specified metadata token
        /// </summary>
        /// <param name="assembly">Assembly that contains required method</param>
        /// <param name="metadataToken">Metadata token for searching required method</param>
        /// <returns>Runtime information about provided method</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeMethodInfo* GetMethod(IDSharpAssembly assembly, DSharpMetadataToken metadataToken)
        {
            return GetMethod(assembly.GetMember<IDSharpMethodInfo>(metadataToken));
        }
        /// <summary>
        /// Get runtime information about provided property
        /// </summary>
        /// <param name="propertyInfo">Property for which need to get runtime information</param>
        /// <returns>Runtime information about provided property</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimePropertyInfo* GetProperty(IDSharpPropertyInfo propertyInfo)
        {
            var cachedInfo = GetCachedRuntimeInfo(propertyInfo);
            return GetMember(propertyInfo, cachedInfo.Properties, static t => t.AsPointer()->Properties);
        }
        /// <summary>
        /// Get runtime information about provided property
        /// </summary>
        /// <param name="assembly">Assembly that contains required property</param>
        /// <param name="metadataToken">Metadata token for searching required property</param>
        /// <returns>Runtime information about provided property</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimePropertyInfo* GetProperty(IDSharpAssembly assembly, DSharpMetadataToken metadataToken)
        {
            return GetProperty(assembly.GetMember<IDSharpPropertyInfo>(metadataToken));
        }
        /// <summary>
        /// Get runtime information about provided field
        /// </summary>
        /// <param name="fieldInfo">Field for which need to get runtime information</param>
        /// <returns>Runtime information about provided field</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeFieldInfo* GetField(IDSharpFieldInfo fieldInfo)
        {
            var cachedInfo = GetCachedRuntimeInfo(fieldInfo);
            return GetMember(fieldInfo, cachedInfo.Fields, static t => t.AsPointer()->Fields);
        }
        /// <summary>
        /// Get runtime information about provided field
        /// </summary>
        /// <param name="assembly">Assembly that contains required field</param>
        /// <param name="metadataToken">Metadata token for searching required field</param>
        /// <returns>Runtime information about provided field</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpRuntimeFieldInfo* GetField(IDSharpAssembly assembly, DSharpMetadataToken metadataToken)
        {
            return GetField(assembly.GetMember<IDSharpFieldInfo>(metadataToken));
        }
        /// <summary>
        /// Get runtime information for provided member.
        /// Runtime information available for types, fields, properties and methods
        /// </summary>
        /// <param name="memberInfo">Member for which need to get runtime information</param>
        /// <returns>Runtime information about provided member</returns>
        /// <exception cref="ArgumentException">Member not supports runtime information</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpMetadataToken* GetMember(IDSharpMemberInfo memberInfo)
        {
            return memberInfo.MetadataToken.Type switch
            {
                DSharpMetadataTokenType.TypeDefinition => (DSharpMetadataToken*)GetRuntimeInfo((IDSharpType)memberInfo),
                DSharpMetadataTokenType.Field => (DSharpMetadataToken*)GetField((IDSharpFieldInfo)memberInfo),
                DSharpMetadataTokenType.Method => (DSharpMetadataToken*)GetMethod((IDSharpMethodInfo)memberInfo),
                DSharpMetadataTokenType.Property => (DSharpMetadataToken*)GetProperty((IDSharpPropertyInfo)memberInfo),
                DSharpMetadataTokenType.Indexer => (DSharpMetadataToken*)GetProperty((IDSharpPropertyInfo)memberInfo),
                _ => throw new ArgumentException($"Member \"{memberInfo}\" not supports runtime information", nameof(memberInfo))
            };
        }
        /// <summary>
        /// Get runtime information for provided member.
        /// Runtime information available for types, fields, properties and methods
        /// </summary>
        /// <param name="assembly">Assembly that contains required member</param>
        /// <param name="metadataToken">Metadata token for searching required member</param>
        /// <returns>Runtime information about provided member</returns>
        /// <exception cref="ArgumentException">Member not supports runtime information</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DSharpMetadataToken* GetMember(IDSharpAssembly assembly, DSharpMetadataToken metadataToken)
        {
            return GetMember(assembly.GetType(metadataToken));
        }
        /// <summary>
        /// Get member by runtime information about it
        /// </summary>
        /// <param name="runtimeInformation">Runtime information about member</param>
        /// <returns>Member for which purposed provided runtime information</returns>
        /// <exception cref="ArgumentException">Unable to find member for runtime information</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDSharpMemberInfo GetManagedMember(void* runtimeInformation)
        {
            if (_runtimeInformationMembers.TryGetValue((nint)runtimeInformation, out var memberInfo))
            {
                return memberInfo;
            }

            throw new ArgumentException("Unable to find member for runtime information", nameof(runtimeInformation));
        }
        /// <summary>
        /// Get member by runtime information about it
        /// </summary>
        /// <param name="runtimeInformation">Runtime information about member</param>
        /// <returns>Member for which purposed provided runtime information</returns>
        /// <exception cref="ArgumentException">Member not match to required type</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T GetManagedMember<T>(void* runtimeInformation)
            where T : IDSharpMemberInfo
        {
            var memberInfo = GetManagedMember(runtimeInformation);

            if (memberInfo is T typedMember)
            {
                return typedMember;
            }

            throw new ArgumentException($"Member \"{memberInfo}\" not match to required type", nameof(runtimeInformation));
        }

        private T* GetMember<T>(IDSharpMemberInfo member, Dictionary<DSharpMetadataToken, Pointer<T>> members, Func<Pointer<DSharpRuntimeTypeInfo>, UnmanagedArray<T>> membersSelector, bool throwOnNotFound = true)
            where T : unmanaged
        {
            var metadataToken = member.MetadataToken;

            if (members.TryGetValue(metadataToken, out var memberPointer))
            {
                return memberPointer;
            }

            if (member is IDSharpType typeMember)
            {
                throw new ArgumentException($"Specified metadata token return invalid member: \"{member}\"");
            }
            if (member.DeclaringType == null)
            {
                throw new NotSupportedException($"Members without declaring type not supported: {member}");
            }

            var typeInfo = GetRuntimeInfo(member.DeclaringType);
            var unmanagedMembers = membersSelector(typeInfo);

            for (int i = 0; i < unmanagedMembers.Length; i++)
            {
                var tokenPointer = (DSharpMetadataToken*)unmanagedMembers.GetItemReference(i);

                if (*tokenPointer == metadataToken)
                {
                    return (T*)tokenPointer;
                }
            }

            if (throwOnNotFound)
            {
                throw new InvalidOperationException($"Unable to find \"{member}\" in \"{member.DeclaringType}\"");
            }

            return null;
        }
        private DSharpRuntimeTypeInfo* CreateTypeInfo(IDSharpType type, DSharpRuntimeTypeInfo** reference)
        {
            var constructors = type.Constructors;
            var genericParameters = type.GenericParameters;
            var genericTypes = type.GenericTypes;
            IReadOnlyList<IDSharpType> generics;
            IReadOnlyList<IDSharpType> interfaces = [.. type.GetInterfaces()];
            IDSharpType? baseType = type.BaseTypes.FirstOrDefault(t => t.ObjectType == DSharpObjectType.Class) ?? type.Assembly.ObjectType;

            if (type == type.Assembly.ObjectType)
            {
                baseType = null;
            }

            List<IDSharpFieldInfo> allFields = [.. type.GetAllFields(true), .. type.GetAllFields(false)];
            List<IDSharpFieldInfo> fields = [];
            List<IDSharpPropertyInfo> properties = [];
            List<IDSharpMethodInfo> methods = [];
            Dictionary<IDSharpMemberInfo, int> memberInfoSize = [];
            Pointer<DSharpRuntimeTypeInfo>[] runtimeGenericParameters;
            Pointer<DSharpRuntimeTypeInfo>[] runtimeInterfaces;
            Dictionary<IDSharpMethodInfo, IDSharpMethodInfo> overridenMethods = [];
            Dictionary<IDSharpPropertyInfo, IDSharpPropertyInfo> overridenProperties = [];

            if (genericParameters.Count > 0)
            {
                generics = genericParameters;
            }
            else if (genericTypes.Count > 0)
            {
                generics = genericTypes;
            }
            else
            {
                generics = [];
            }

            foreach (var constructor in constructors)
            {
                var size = DSharpRuntimeMethodInfo.GetSize(constructor);
                memberInfoSize.Add(constructor, size);
            }

            void AddMembers(IDSharpType type)
            {
                foreach (var field in type.Fields)
                {
                    fields.Add(field);
                    var size = DSharpRuntimeFieldInfo.GetSize(field);
                    memberInfoSize.Add(field, size);
                }
                foreach (var property in type.Properties.Union(type.Indexers))
                {
                    HandleProperty(property);
                }
                foreach (var method in type.Methods)
                {
                    methods.Add(method);
                    var size = DSharpRuntimeMethodInfo.GetSize(method);
                    memberInfoSize.Add(method, size);

                    foreach (var declaration in method.ImplementedMethods)
                    {
                        overridenMethods.Add(declaration, method);
                    }

                    AddOverridenMethod(method);
                }
            }
            void AddOverridenMethod(IDSharpMethodInfo method)
            {
                var overrideMethod = method.OverrideMethod;

                while (overrideMethod != null)
                {
                    overridenMethods.Add(overrideMethod, method);

                    foreach (var declaration in overrideMethod.ImplementedMethods)
                    {
                        overridenMethods.TryAdd(declaration, method);
                    }

                    overrideMethod = overrideMethod.OverrideMethod;
                }
            }
            void HandleProperty(IDSharpPropertyInfo property)
            {
                properties.Add(property);
                var size = DSharpRuntimePropertyInfo.GetSize(property);
                memberInfoSize.Add(property, size);

                foreach (var declaration in property.ImplementedProperties)
                {
                    overridenProperties.Add(declaration, property);
                }

                AddOverridenProperty(property);
            }
            void AddOverridenProperty(IDSharpPropertyInfo property)
            {
                var overrideProperty = property.OverrideProperty;

                while (overrideProperty != null)
                {
                    overridenProperties.Add(overrideProperty, property);

                    foreach (var declaration in overrideProperty.ImplementedProperties)
                    {
                        overridenProperties.TryAdd(declaration, property);
                    }

                    overrideProperty = overrideProperty.OverrideProperty;
                }
            }

            AddMembers(type);

            var layout = DSharpTypeLayout.Create(type);
            int infoSize = layout.StaticSize +
                           generics.Count * sizeof(Pointer<DSharpRuntimeTypeInfo>) +
                           interfaces.Count * sizeof(Pointer<DSharpRuntimeTypeInfo>) +
                           overridenMethods.Count * sizeof(UnmanagedPair<Pointer<DSharpRuntimeMethodInfo>, Pointer<DSharpRuntimeMethodInfo>>) +
                           overridenProperties.Count * sizeof(UnmanagedPair<Pointer<DSharpRuntimePropertyInfo>, Pointer<DSharpRuntimePropertyInfo>>) +
                           memberInfoSize.Values.Sum() +
                           type.Name.Length * sizeof(char) +
                           ((type.Namespace?.Length ?? 0) * sizeof(char));

            var info = _memoryManager.Allocate<DSharpRuntimeTypeInfo>(DSharpMemoryBlockType.TypeInformation, infoSize);
            *reference = info;
            infoSize += sizeof(DSharpRuntimeTypeInfo);
            MemoryBuilder builder = new((nint)info, infoSize);
            builder.Allocate(sizeof(DSharpRuntimeTypeInfo));

            info->MetadataToken = type.MetadataToken;
            info->ObjectType = type.ObjectType;
            info->Size = layout.InstanceSize;
            info->IsGeneric = type.IsGeneric;
            info->Name = builder.AllocateString(type.Name);
            info->Namespace = builder.AllocateString(type.Namespace);
            info->Constructors = builder.AllocateArray<DSharpRuntimeMethodInfo>(constructors.Count);
            info->Methods = builder.AllocateArray<DSharpRuntimeMethodInfo>(methods.Count);
            info->Properties = builder.AllocateArray<DSharpRuntimePropertyInfo>(properties.Count);
            info->Fields = builder.AllocateArray<DSharpRuntimeFieldInfo>(fields.Count);
            info->OverridenMethods = builder.AllocateDictionary<Pointer<DSharpRuntimeMethodInfo>, Pointer<DSharpRuntimeMethodInfo>>(overridenMethods.Count);
            info->OverridenProperties = builder.AllocateDictionary<Pointer<DSharpRuntimePropertyInfo>, Pointer<DSharpRuntimePropertyInfo>>(overridenProperties.Count);
            info->StaticFieldsData = builder.AllocateArray<byte>(layout.StaticSize);
            info->IsStaticInitializerCalled = false;
            info->StaticFieldsData.Clear();

            if (DSharpBuildInTypes.TryGetValueTypeIndex(type, out var valueTypeIndex))
            {
                info->BuildInValueTypeIndex = valueTypeIndex;
            }
            else
            {
                info->BuildInValueTypeIndex = -1;
            }
            if (DSharpBuildInTypes.TryGetInfo(type, out var buildInTypeInfo))
            {
                info->ConverterInfo = new()
                {
                    ConvertingType = buildInTypeInfo.LiteralType.GetValueOrDefault(),
                    Converter = buildInTypeInfo.Converter
                };
            }
            else
            {
                info->ConverterInfo = new()
                {
                    ConvertingType = DSharpLiteralType.Null
                };
            }

            // Console.WriteLine($"Creating runtime type info: {type}");

            for (int i = 0; i < constructors.Count; i++)
            {
                CreateMethodInfo(info, constructors[i], info->Constructors.GetItemReference(i), ref builder);
            }
            for (int i = 0; i < methods.Count; i++)
            {
                CreateMethodInfo(info, methods[i], info->Methods.GetItemReference(i), ref builder);
            }
            for (int i = 0; i < properties.Count; i++)
            {
                CreatePropertyInfo(info, properties[i], info->Properties.GetItemReference(i), ref builder);
            }

            runtimeGenericParameters = CreateTypes(generics);
            runtimeInterfaces = CreateTypes(interfaces);

            info->GenericParameters = builder.AllocateArray(runtimeGenericParameters);
            info->BaseType = baseType != null ? GetRuntimeInfo(baseType) : null;
            info->DeclaringType = type.DeclaringType != null ? GetRuntimeInfo(type.DeclaringType) : null;
            info->Interfaces = builder.AllocateArray(runtimeInterfaces);

            int fieldOffset = 0;

            for (int i = 0; i < fields.Count; i++)
            {
                var field = fields[i];
                var fieldInfo = info->Fields.GetItemReference(i);
                CreateFieldInfo(info, fields[i], fieldInfo, ref builder);
                int offset;

                if (fieldInfo->IsStatic)
                {
                    offset = layout.StaticFieldOffsets[field];
                }
                else
                {
                    offset = fieldOffset + layout.InstanceFieldOffsets[field];
                }

                fieldInfo->Offset = offset;
            }
            for (int i = 0; i < properties.Count; i++)
            {
                var property = properties[i];
                var propertyInfo = info->Properties.GetItemReference(i);
                var implementations = property.ImplementedProperties;
                var implementedProperties = builder.AllocateArray<Pointer<DSharpRuntimePropertyInfo>>(implementations.Count);

                propertyInfo->PropertyType = GetRuntimeInfo(property.PropertyType);
                propertyInfo->ImplementedProperties = implementedProperties;

                for (int m = 0; m < implementations.Count; m++)
                {
                    implementedProperties[m] = GetProperty(implementations[m]);
                }
                if (property.OverrideProperty != null)
                {
                    propertyInfo->Overrides = GetProperty(property.OverrideProperty);
                }
            }
            for (int i = 0; i < methods.Count; i++)
            {
                var method = methods[i];
                var methodInfo = info->Methods.GetItemReference(i);
                var methodParameters = method.Parameters;
                var methodGenericParameters = method.GenericParameters;

                methodInfo->ReturnType = method.ReturnType == null ? null : GetRuntimeInfo(method.ReturnType);
                methodInfo->ParametersType = DSharpRuntimeParameterInfo.Create(this, methodParameters, ref builder);
                methodInfo->GenericTypes = builder.AllocateArray(methodGenericParameters, t => (nint)GetRuntimeInfo(t));

                if (method.OverrideMethod != null)
                {
                    methodInfo->Overrides = GetMethod(method.OverrideMethod);
                }
            }
            for (int i = 0; i < constructors.Count; i++)
            {
                var constructor = constructors[i];
                var constructorInfo = info->Constructors.GetItemReference(i);
                var constructorParameters = constructor.Parameters;

                constructorInfo->ReturnType = constructor.ReturnType == null ? null : GetRuntimeInfo(constructor.ReturnType);
                constructorInfo->ParametersType = DSharpRuntimeParameterInfo.Create(this, constructorParameters, ref builder);
            }

            foreach (var pair in overridenMethods)
            {
                info->OverridenMethods.Add(GetMethod(pair.Key), GetMethod(pair.Value), true);
            }
            foreach (var pair in overridenProperties)
            {
                info->OverridenProperties.Add(GetProperty(pair.Key), GetProperty(pair.Value), true);
            }

            return info;
        }
        private void CreateMethodInfo(DSharpRuntimeTypeInfo* type, IDSharpMethodInfo method, DSharpRuntimeMethodInfo* info, ref MemoryBuilder builder)
        {
            info->MetadataToken = method.MetadataToken;
            info->Name = builder.AllocateString(method.Name);
            info->Access = method.Access;
            info->IsAbstract = method.IsAbstract;
            info->IsVirtual = method.IsVirtual;
            info->IsStatic = method.IsStatic;
            info->IsExtern = method.IsExtern;
            info->IsSealed = method.IsSealed;
            info->DeclaringType = type;
            info->MethodType = method.MethodType;
            info->ParsedBytecode = null;
            info->HasBytecode = method.Bytecode != null;

            if (method.MethodType == DSharpMethodType.Initializer)
            {
                if (method.IsStatic)
                {
                    type->StaticInitializer = info;
                }
                else
                {
                    type->Initializer = info;
                }
            }
            else if (method.MethodType == DSharpMethodType.Finalizer)
            {
                type->Finalizer = info;
            }

            AddMethod(method, info);
        }
        private void CreatePropertyInfo(DSharpRuntimeTypeInfo* type, IDSharpPropertyInfo property, DSharpRuntimePropertyInfo* info, ref MemoryBuilder builder)
        {
            info->MetadataToken = property.MetadataToken;
            info->Name = builder.AllocateString(property.Name);
            info->Access = property.Access;
            info->IsAbstract = property.IsAbstract;
            info->IsVirtual = property.IsVirtual;
            info->IsStatic = property.IsStatic;
            info->IsSealed = property.IsSealed;
            info->DeclaringType = type;

            if (property.Getter != null && type->TryGetMethod(property.Getter.MetadataToken, out var getter))
            {
                info->Getter = getter;
                info->GetterParametersCount = (uint)property.Getter.Parameters.Count;
            }
            if (property.Setter != null && type->TryGetMethod(property.Setter.MetadataToken, out var setter))
            {
                info->Setter = setter;
                info->SetterParametersCount = (uint)property.Setter.Parameters.Count;
            }

            AddProperty(property, info);
        }
        private void CreateFieldInfo(DSharpRuntimeTypeInfo* type, IDSharpFieldInfo field, DSharpRuntimeFieldInfo* info, ref MemoryBuilder builder)
        {
            info->MetadataToken = field.MetadataToken;
            info->Name = builder.AllocateString(field.Name);
            info->Access = field.Access;
            info->IsStatic = field.IsStatic;
            info->DeclaringType = type;
            info->FieldType = GetRuntimeInfo(field.FieldType);

            AddField(field, info);
        }

        private void Initialize(DSharpRuntimeTypeInfo* type)
        {
            if (type->IsStaticInitializerCalled)
            {
                return;
            }
            if (Vm == null)
            {
                if (InitializeTypes)
                {
                    throw new InvalidOperationException($"Unable to initialize \"{type->ToString()}\" because virtual machine not provided");
                }

                return;
            }

            static void WaitThread(DSharpThread thread)
            {
                thread.Wait();
                thread.LastException?.Throw();
            }

            var vm = Vm;
            var thread = vm.CreateThread();

            if (type->StaticInitializer != null && !type->IsStaticInitializerCalled)
            {
                type->IsStaticInitializerCalled = true;
                thread.Start(null, default, default, type->StaticInitializer);
                WaitThread(thread);
            }
            else
            {
                type->IsStaticInitializerCalled = true;
            }

            DSharpRuntimeMethodInfo* staticConstructor = null;

            for (int i = 0; i < type->Constructors.Length; i++)
            {
                var constructor = type->Constructors.GetItemReference(i);

                if (constructor->IsStatic)
                {
                    staticConstructor = constructor;
                    break;
                }
            }

            if (staticConstructor != null)
            {
                thread.Start(null, default, default, staticConstructor);
                WaitThread(thread);
            }
        }
        private Pointer<DSharpRuntimeTypeInfo>[] CreateTypes(IReadOnlyList<IDSharpType> types)
        {
            if (types.Count == 0)
            {
                return [];
            }

            var result = new Pointer<DSharpRuntimeTypeInfo>[types.Count];

            for (int i = 0; i < types.Count; i++)
            {
                result[i] = GetRuntimeInfo(types[i]);
            }

            return result;
        }

        private void AddType(IDSharpType type, DSharpRuntimeTypeInfo** runtimeTypeInfo)
        {
            GetCachedRuntimeInfo(type).Types.Add(type.MetadataToken, runtimeTypeInfo);
        }
        private bool TryGetType(IDSharpType type, out DSharpRuntimeTypeInfo* result)
        {
            var cachedInfo = GetCachedRuntimeInfo(type);

            if (cachedInfo.Types.TryGetValue(type.MetadataToken, out var pointer))
            {
                result = *pointer.AsPointer();
                return true;
            }

            result = null;
            return false;
        }
        private void AddMethod(IDSharpMethodInfo methodInfo, DSharpRuntimeMethodInfo* runtimeMethodInfo)
        {
            GetCachedRuntimeInfo(methodInfo).Methods.Add(methodInfo.MetadataToken, runtimeMethodInfo);
            _runtimeInformationMembers.Add((nint)runtimeMethodInfo, methodInfo);
        }
        private void AddField(IDSharpFieldInfo fieldInfo, DSharpRuntimeFieldInfo* runtimeFieldInfo)
        {
            GetCachedRuntimeInfo(fieldInfo).Fields.Add(fieldInfo.MetadataToken, runtimeFieldInfo);
            _runtimeInformationMembers.Add((nint)runtimeFieldInfo, fieldInfo);
        }
        private void AddProperty(IDSharpPropertyInfo propertyInfo, DSharpRuntimePropertyInfo* runtimePropertyInfo)
        {
            GetCachedRuntimeInfo(propertyInfo).Properties.Add(propertyInfo.MetadataToken, runtimePropertyInfo);
            _runtimeInformationMembers.Add((nint)runtimePropertyInfo, propertyInfo);
        }

        private CachedRuntimeInformation GetCachedRuntimeInfo(IDSharpMemberInfo memberInfo)
        {
            IDSharpAssembly assembly;

            if (memberInfo.GenericTemplate != null)
            {
                assembly = memberInfo.GenericTemplate.Assembly;
            }
            else
            {
                assembly = memberInfo.Assembly;
            }

            if (!_cachedInformation.TryGetValue(assembly, out var cachedInfo))
            {
                cachedInfo = new(_memoryManager, assembly);
                _cachedInformation.Add(assembly, cachedInfo);
            }

            return cachedInfo;
        }

        #endregion

        #region Disposing

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            foreach (var cachedInfo in _cachedInformation.Values)
            {
                cachedInfo.Dispose();
            }

            _cachedInformation.Clear();
            _runtimeInformationMembers.Clear();
        }

        #endregion

        #region Classes

        private class CachedRuntimeInformation(DSharpVmMemoryManager memoryManager, IDSharpAssembly assembly) : DSharpDisposable
        {
            public readonly IDSharpAssembly Assembly = assembly;
            public readonly Dictionary<DSharpMetadataToken, Pointer<Pointer<DSharpRuntimeTypeInfo>>> Types = [];
            public readonly Dictionary<DSharpMetadataToken, Pointer<DSharpRuntimeMethodInfo>> Methods = [];
            public readonly Dictionary<DSharpMetadataToken, Pointer<DSharpRuntimePropertyInfo>> Properties = [];
            public readonly Dictionary<DSharpMetadataToken, Pointer<DSharpRuntimeFieldInfo>> Fields = [];

            private readonly DSharpVmMemoryManager _memoryManager = memoryManager;

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);

                if (!_memoryManager.IsDisposed)
                {
                    foreach (var typeReference in Types.Values)
                    {
                        var typeInfo = (DSharpRuntimeTypeInfo*)*typeReference.AsPointer();

                        for (int i = 0; i < typeInfo->Methods.Length; i++)
                        {
                            var method = typeInfo->Methods[i];

                            if (method.ParsedBytecode != null)
                            {
                                _memoryManager.Free(method.ParsedBytecode);
                            }
                        }

                        _memoryManager.Free(typeInfo);
                        _memoryManager.Free(typeReference);
                    }
                }

                Types.Clear();
                Methods.Clear();
                Properties.Clear();
                Fields.Clear();
            }
        }

        #endregion
    }
}
