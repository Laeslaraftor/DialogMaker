using DialogMaker.Core.Scripting.Compiler.Analyzers;
using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Lexer;
using DialogMaker.Core.Scripting.Compiler.Scopes;
using DialogMaker.Core.Scripting.Runtime;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Compiler
{
    /// <summary>
    /// Class with extension methods for expressions
    /// </summary>
    public static class DSharpCompilerHelper
    {
        extension(DSharpTypeBuilder type)
        {
            /// <summary>
            /// Implement interface on current type. 
            /// This also add specified interface into base types if it not already added
            /// </summary>
            /// <param name="interfaceType">Interface that need to be implemented</param>
            /// <param name="skipExisted">Try to find members with same names to interface declared members</param>
            /// <returns>List of implemented members</returns>
            /// <exception cref="DSharpException">Type is not interface</exception>
            /// <exception cref="DSharpException">Invalid interface member</exception>
            public List<DSharpMemberInfoBuilder> ImplementInterface(IDSharpType interfaceType, bool skipExisted = false)
            {
                if (interfaceType.ObjectType != DSharpObjectType.Interface)
                {
                    throw new ArgumentException($"Type \"{interfaceType}\" is not interface", nameof(interfaceType));
                }

                List<DSharpMemberInfoBuilder> implementedMembers = [];

                static void SetupMember(IDSharpMemberInfo interfaceMember, DSharpMemberInfoBuilder newMember)
                {
                    newMember.Name = interfaceMember.Name;
                    newMember.Access = interfaceMember.Access;
                    newMember.IsUnsafe = interfaceMember.IsUnsafe;
                }
                static void SetupEvent(IDSharpEventInfo interfaceEvent, DSharpEventBuilder newEvent)
                {
                    SetupMember(interfaceEvent, newEvent);

                    newEvent.AddImplementedEvent(newEvent);
                    newEvent.EventType = newEvent.Assembly.GetTypeToken(interfaceEvent.EventType);
                }
                static void SetupProperty(IDSharpPropertyInfo interfaceProperty, DSharpPropertyBuilder newProperty)
                {
                    SetupMember(interfaceProperty, newProperty);
                    newProperty.AddImplementedProperty(interfaceProperty);
                    newProperty.PropertyType = newProperty.Assembly.GetTypeToken(interfaceProperty.PropertyType);

                    if (interfaceProperty.GetterAccess != null)
                    {
                        var getter = newProperty.CreateGetter();
                        getter.Access = interfaceProperty.GetterAccess.Value;
                        newProperty.GetterAccess = interfaceProperty.GetterAccess;
                    }
                    if (interfaceProperty.SetterAccess != null)
                    {
                        var setter = newProperty.CreateSetter();
                        setter.Access = interfaceProperty.SetterAccess.Value;
                        newProperty.SetterAccess = interfaceProperty.SetterAccess;
                    }
                }

                foreach (var interfaceMember in interfaceType.GetAllMembers(m => m.IsDeclaration && m.DeclaringType?.ObjectType == DSharpObjectType.Interface))
                {
                    DSharpMemberInfoBuilder member;

                    if (interfaceMember is IDSharpIndexerInfo interfaceIndexer)
                    {
                        if (skipExisted)
                        {
                            var indexerParameters = interfaceIndexer.GetParameters();

                            if (type.GetIndexerOrDefault(indexerParameters) != null)
                            {
                                continue;
                            }
                        }

                        DSharpIndexerBuilder? indexer = type.CreateIndexer();
                        indexer.Parameters.Clear();
                        interfaceIndexer.CopyParametersTo(type.Assembly, indexer.Parameters, true);
                        SetupProperty(interfaceIndexer, indexer);

                        member = indexer;
                    }
                    else if (interfaceMember is IDSharpPropertyInfo interfaceProperty)
                    {
                        if (skipExisted && type.GetPropertyOrDefault(interfaceProperty.Name) != null)
                        {
                            continue;
                        }

                        DSharpPropertyBuilder? property = type.CreateProperty(interfaceProperty.Name);
                        SetupProperty(interfaceProperty, property);

                        member = property;
                    }
                    else if (interfaceMember is IDSharpEventInfo interfaceEvent)
                    {
                        if (skipExisted && type.GetPropertyOrDefault(interfaceEvent.Name) != null)
                        {
                            continue;
                        }

                        DSharpEventBuilder? @event = type.CreateEvent(interfaceEvent.Name);
                        SetupEvent(interfaceEvent, @event);

                        member = @event;
                    }
                    else if (interfaceMember is IDSharpMethodInfo interfaceMethod)
                    {
                        if (skipExisted && type.GetMethodOrDefault(interfaceMethod.Name) != null)
                        {
                            continue;
                        }

                        DSharpMethodBuilder? method = type.CreateMethod(interfaceMethod.Name);
                        method.Parameters.Clear();
                        interfaceMethod.CopyParametersTo(type.Assembly, method.Parameters, true);

                        SetupMember(interfaceMethod, method);

                        method.ReturnType = interfaceMethod.ReturnType != null ? method.Assembly.GetTypeToken(interfaceMethod.ReturnType) : null;
                        method.AddImplementedMethod(interfaceMethod);
                        Dictionary<IDSharpType, IDSharpType>? replacedGenerics = null;
                        int genericParameterIndex = 0;

                        foreach (var genericType in interfaceMethod.GetGenericParameters())
                        {
                            DSharpTypeBuilder genericParameter;

                            if (genericParameterIndex < method.GenericParameters.Count)
                            {
                                genericParameter = method.GenericParameters[genericParameterIndex];
                            }
                            else
                            {
                                genericParameter = method.CreateGenericParameter(genericType.Name);
                            }

                            genericParameter.GenericAttributes = genericType.GenericAttributes;

                            replacedGenerics ??= [];
                            replacedGenerics.Add(genericType, genericParameter);
                            genericParameterIndex++;
                        }

                        if (genericParameterIndex > method.GenericParameters.Count)
                        {
                            for (int i = 0; i < genericParameterIndex - method.GenericParameters.Count; i++)
                            {
                                method.RemoveGenericParameter(method.GenericParameters[^1]);
                            }
                        }

                        if (interfaceMethod.ReturnType != null)
                        {
                            if (replacedGenerics != null)
                            {
                                var replacedType = method.Assembly.ReplaceTypes(interfaceMethod.ReturnType, interfaceMethod.DeclaringType, replacedGenerics);
                                method.ReturnType = method.Assembly.GetTypeToken(replacedType);
                            }
                            else
                            {
                                method.ReturnType = method.Assembly.GetTypeToken(interfaceMethod.ReturnType);
                            }
                        }

                        member = method;
                    }
                    else
                    {
                        throw new DSharpException($"Invalid interface member: \"{interfaceMember}\"");
                    }

                    implementedMembers.Add(member);
                }

                if (!type.ContainsBaseType(interfaceType))
                {
                    type.AddBaseType(interfaceType);
                }

                return implementedMembers;
            }
        }
        extension(TypeNameEqualityType type)
        {
            public bool IsEquals() => type != TypeNameEqualityType.None;
            public bool IsNotEquals() => type == TypeNameEqualityType.None;
        }
        extension(DSharpTokenType token)
        {
            /// <summary>
            /// Get parameter mode from token
            /// </summary>
            /// <returns>Parameter mode</returns>
            public DSharpMethodParameterMode ToParameterType()
            {
                if (token == DSharpTokenType.Ref)
                {
                    return DSharpMethodParameterMode.Ref;
                }
                else if (token == DSharpTokenType.Out)
                {
                    return DSharpMethodParameterMode.Out;
                }

                return DSharpMethodParameterMode.Default;
            }
        }
        extension(IDSharpMemberInfo member)
        {
            /// <summary>
            /// Try get type that returns by member. If specified member is type will be returned false or method return type is null
            /// </summary>
            /// <param name="result">Type that returns by member</param>
            /// <returns>Type is not null</returns>
            public bool TryGetReturnType([NotNullWhen(true)] out IDSharpType? result)
            {
                result = null;

                if (member is IDSharpType)
                {
                    return false;
                }
                else if (member is IDSharpFieldInfo field)
                {
                    result = field.FieldType;
                }
                else if (member is IDSharpPropertyInfo property)
                {
                    result = property.PropertyType;
                }
                else if (member is IDSharpMethodInfo method)
                {
                    result = method.ReturnType;
                }
                else if (member is IDSharpEventInfo @event)
                {
                    result = @event.EventType;
                }

                return result != null;
            }
            /// <summary>
            /// Get get current member as type or member return type
            /// </summary>
            /// <param name="result">Current member as type or type that returns by current member</param>
            /// <returns>Is type successfully got</returns>
            public bool TryGetTypeOrReturnType([NotNullWhen(true)] out IDSharpType? result)
            {
                if (member is IDSharpType typeMember)
                {
                    result = typeMember;
                    return true;
                }

                return member.TryGetReturnType(out result);
            }
            /// <summary>
            /// Try get base of current member. 
            /// If current member is type then will be returned base type that is not interface.
            /// If current member is method or property then will be returned override member,
            /// and if override member not found then will be returned base type of declaring type
            /// </summary>
            /// <param name="result">Base of current member</param>
            /// <returns>Is base member found</returns>
            public bool TryGetBase([NotNullWhen(true)] out IDSharpMemberInfo? result)
            {
                result = null;

                if (member == member.Assembly.ObjectType)
                {
                    return false;
                }
                if (member is IDSharpType typeMember)
                {
                    result = typeMember.GetBaseTypes().FirstOrDefault(t => t.ObjectType != DSharpObjectType.Interface)
                        ?? member.Assembly.ObjectType;
                    return true;
                }
                if (member is IDSharpMethodInfo method)
                {
                    result = method.OverrideMethod;
                }
                else if (member is IDSharpPropertyInfo property)
                {
                    result = property.OverrideProperty;
                }
                if (result == null && member.DeclaringType is IDSharpType declaringType)
                {
                    result = declaringType.GetBaseTypes().FirstOrDefault(t => t.ObjectType != DSharpObjectType.Interface);
                }

                return result != null;
            }
            public bool SameSignatureTo(IDSharpMemberInfo otherMember, bool strict = false)
            {
                if (member.Name != otherMember.Name ||
                    member.Access != otherMember.Access)
                {
                    return false;
                }

                if (member is IDSharpType currentType && otherMember is IDSharpType otherType)
                {
                    return currentType.ObjectType == otherType.ObjectType;
                }
                else if (member is IDSharpFieldInfo currentField && otherMember is IDSharpFieldInfo otherField)
                {
                    return currentField.FieldType.IsAssignableTo(otherField.FieldType);
                }
                else if (member is IDSharpEventInfo currentEvent && otherMember is IDSharpEventInfo otherEvent)
                {
                    return currentEvent.EventType.IsAssignableTo(otherEvent.EventType);
                }
                else if (member is IDSharpPropertyInfo currentProperty && otherMember is IDSharpPropertyInfo otherProperty)
                {
                    if (strict)
                    {
                        if (currentProperty.CanRead != otherProperty.CanRead ||
                            currentProperty.CanWrite != otherProperty.CanWrite ||
                            currentProperty.Getter?.Access != otherProperty.Getter?.Access ||
                            currentProperty.Setter?.Access != otherProperty.Setter?.Access)
                        {
                            return false;
                        }
                    }
                    else
                    {
                        if ((otherProperty.CanWrite && !currentProperty.CanWrite) ||
                            (otherProperty.CanRead && !currentProperty.CanRead) ||
                            (otherProperty.CanWrite && currentProperty.SetterAccess != otherProperty.SetterAccess) ||
                            (otherProperty.CanRead && currentProperty.GetterAccess != otherProperty.GetterAccess))
                        {
                            return false;
                        }
                    }

                    return currentProperty.PropertyType.IsAssignableTo(otherProperty.PropertyType);
                }
                else if (member is IDSharpIndexerInfo currentIndexer && otherMember is IDSharpIndexerInfo otherIndexer)
                {
                    return currentIndexer.PropertyType.IsAssignableTo(otherIndexer.PropertyType) &&
                           currentIndexer.GetParameters().SequenceEqual(otherIndexer.GetParameters(), IDSharpParameterInfo.Comparer.Instance);
                }
                else if (member is IDSharpMethodInfo currentMethod && otherMember is IDSharpMethodInfo otherMethod)
                {
                    if ((currentMethod.ReturnType == null && otherMethod.ReturnType != null) ||
                        (currentMethod.ReturnType != null && otherMethod.ReturnType == null))
                    {
                        return false;
                    }

                    return ((currentMethod.ReturnType == null && otherMethod.ReturnType == null) ||
                           currentMethod.ReturnType!.IsAssignableTo(otherMethod.ReturnType!)) &&
                           currentMethod.GetParameters().SequenceEqual(otherMethod.GetParameters(), IDSharpParameterInfo.Comparer.Instance) &&
                           currentMethod.GetGenericParameters().SequenceEqual(otherMethod.GetGenericParameters());
                }

                return false;
            }

            /// <summary>
            /// Replace current member with provided replaced members
            /// </summary>
            /// <param name="assemblyBuilder">Assembly builder for replacing generic parameters</param>
            /// <param name="replacedMembers">Already replaced members</param>
            /// <returns>Replaced member</returns>
            public IDSharpMemberInfo Replace<T>(DSharpAssemblyBuilder assemblyBuilder, IReadOnlyDictionary<T, T> replacedTypes)
                where T : IDSharpType
            {
                Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers = [];

                foreach (var info in replacedTypes)
                {
                    replacedMembers.Add(info.Key, info.Value);
                }

                return member.Replace(assemblyBuilder, replacedMembers);
            }
            /// <summary>
            /// Replace current member with provided replaced members
            /// </summary>
            /// <param name="assemblyBuilder">Assembly builder for replacing generic parameters</param>
            /// <param name="replacedMembers">Already replaced members</param>
            /// <returns>Replaced member</returns>
            public IDSharpMemberInfo Replace(DSharpAssemblyBuilder assemblyBuilder, IReadOnlyDictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers)
            {
                if (replacedMembers.TryGetValue(member, out var replacedMember))
                {
                    return replacedMember;
                }

                List<IDSharpType> declaringTypes = [];
                IDSharpType? declaringType;

                if (member is IDSharpType typeMember)
                {
                    declaringType = typeMember;
                }
                else
                {
                    declaringType = member.DeclaringType;
                }

                while (declaringType != null)
                {
                    if (replacedMembers.TryGetValue(declaringType, out var replaced))
                    {
                        declaringType = (IDSharpType)replaced;
                        break;
                    }

                    var replacedType = assemblyBuilder.ReplaceGenericParameters(declaringType, replacedMembers);

                    if (replacedType != declaringType)
                    {
                        declaringType = replacedType;
                        break;
                    }

                    declaringTypes.Add(declaringType);
                    declaringType = declaringType.DeclaringType;
                }
                if (declaringType == null)
                {
                    return member;
                }

                while (declaringTypes.Count > 0)
                {
                    var searchType = declaringTypes[^1];
                    var newType = declaringType.GetChildrenTypes().FirstOrDefault(t => t.Name == searchType.Name)
                        ?? throw new InvalidOperationException($"Unable to find \"{searchType}\" in \"{declaringType}\"");
                    declaringType = newType;
                    declaringTypes.RemoveAt(declaringTypes.Count - 1);
                }

                List<IDSharpType> ReplaceParameterTypes(IEnumerable<IDSharpParameterInfo> parameters)
                {
                    List<IDSharpType> parameterTypes = [];

                    foreach (var parameter in parameters)
                    {
                        if (replacedMembers.TryGetValue(parameter.Type, out var replacedType))
                        {
                            parameterTypes.Add((IDSharpType)replacedType);
                            continue;
                        }

                        var type = assemblyBuilder.ReplaceGenericParameters(parameter.Type, replacedMembers);

                        parameterTypes.Add(type);
                    }

                    return parameterTypes;
                }

                if (member is IDSharpIndexerInfo indexer)
                {
                    var replacedParameterTypes = ReplaceParameterTypes(indexer.GetParameters());
                    return declaringType.GetIndexer(replacedParameterTypes);
                }
                else if (member is IDSharpPropertyInfo)
                {
                    return declaringType.GetProperty(member.Name);
                }
                else if (member is IDSharpFieldInfo)
                {
                    return declaringType.GetField(member.Name);
                }
                else if (member is IDSharpMethodInfo method)
                {
                    var replacedParameterTypes = ReplaceParameterTypes(method.GetParameters());

                    if (method.MethodType == DSharpMethodType.Constructor)
                    {
                        return declaringType.GetConstructors(m => m.Name == member.Name &&
                                                                  m.GetParameters().Select(p => p.Type).SequenceEqual(replacedParameterTypes)).FirstOrDefault()
                                                                  ?? throw new InvalidOperationException($"Unable to find constructor \"{method}\" in \"{declaringType}\"");
                    }

                    return declaringType.GetMethods(m => m.Name == member.Name &&
                                                         m.GetParameters().Select(p => p.Type).SequenceEqual(replacedParameterTypes)).FirstOrDefault()
                                                         ?? throw new InvalidOperationException($"Unable to find method \"{method}\" in \"{declaringType}\"");
                }

                return declaringType;
            }
        }
        extension(IDSharpEventInfo @event)
        {
            /// <summary>
            /// Get field that contains event handlers
            /// </summary>
            /// <param name="node">Node that represents access to event</param>
            /// <param name="context">Current compiler context</param>
            /// <param name="checkAccess">Check access from others types to handlers field</param>
            /// <returns>Field that contains event handlers</returns>
            /// <exception cref="DSharpCompilerException">Assignment available only field events, provided event does not have field</exception>
            /// <exception cref="DSharpCompilerException">Accessing to event field available only from declaring type</exception>
            public IDSharpFieldInfo GetHandlersField(AstNode node, DSharpCompilerContext context, bool checkAccess = true)
            {
                if (@event.HandlersField == null)
                {
                    throw new DSharpCompilerException($"Assignment available only field events, \"{@event}\" does not have field", node);
                }
                if (checkAccess && !context.CanAccessTo(@event.HandlersField))
                {
                    throw new DSharpCompilerException("Accessing to event field available only from declaring type", node);
                }

                return @event.HandlersField;
            }
        }
        extension(IDSharpType type)
        {
            /// <summary>
            /// Get all abstract members of type that must be implemented
            /// </summary>
            /// <returns>Members to implement</returns>
            public IEnumerable<IDSharpMemberInfo> GetAbstractMembersToImplement()
            {
                if (type.IsAbstract)
                {
                    foreach (var member in type.GetDeclarations(m => m is IDSharpMethodInfo method && method.IsAbstract ||
                                                                     m is IDSharpPropertyInfo property && property.IsAbstract))
                    {
                        yield return member;
                    }
                }

                foreach (var baseType in type.GetBaseTypes().Where(t => t.ObjectType != DSharpObjectType.Interface))
                {
                    foreach (var baseMember in baseType.GetAbstractMembersToImplement())
                    {
                        yield return baseMember;
                    }
                }
            }
            /// <summary>
            /// Get all members of interfaces that must be implemented
            /// </summary>
            /// <returns>Members to implement</returns>
            public IEnumerable<IDSharpMemberInfo> GetInterfaceMembersToImplement()
            {
                if (type.ObjectType != DSharpObjectType.Interface)
                {
                    yield break;
                }

                foreach (var member in type.GetDeclarations())
                {
                    yield return member;
                }
                foreach (var baseType in type.GetBaseTypes().Where(t => t.ObjectType == DSharpObjectType.Interface))
                {
                    foreach (var baseMember in baseType.GetInterfaceMembersToImplement())
                    {
                        yield return baseMember;
                    }
                }
            }
            /// <summary>
            /// Get all members of type include inherited members
            /// </summary>
            /// <param name="predicate">Predicate for members</param>
            /// <returns>All members of specified type</returns>
            public IEnumerable<IDSharpMemberInfo> GetAllMembers(Predicate<IDSharpMemberInfo>? predicate = null)
            {
                return type.GetAllMembers(true, predicate);
            }
            /// <summary>
            /// Get all members of type include inherited members
            /// </summary>
            /// <param name="includeDeclaringType">Include all members in all declaring types</param>
            /// <param name="predicate">Predicate for members</param>
            /// <returns>All members of specified type</returns>
            public IEnumerable<IDSharpMemberInfo> GetAllMembers(bool includeDeclaringType, Predicate<IDSharpMemberInfo>? predicate = null)
            {
                foreach (var member in type.GetAllLocalMembers(predicate))
                {
                    yield return member;
                }

                foreach (var baseType in type.GetBaseTypes())
                {
                    foreach (var member in baseType.GetAllLocalMembers(predicate))
                    {
                        yield return member;
                    }
                }

                if (type != type.Assembly.ObjectType)
                {
                    foreach (var member in type.Assembly.ObjectType.GetAllLocalMembers(predicate, false, true))
                    {
                        yield return member;
                    }
                }

                if (includeDeclaringType)
                {
                    var declaringType = type.DeclaringType;

                    while (declaringType != null)
                    {
                        foreach (var declaringTypeMember in declaringType.GetAllLocalMembers(predicate, false, false))
                        {
                            yield return declaringTypeMember;
                        }

                        declaringType = declaringType.DeclaringType;
                    }
                }
            }
            public IEnumerable<IDSharpMemberInfo> GetAllLocalMembers(Predicate<IDSharpMemberInfo>? predicate = null, bool constructors = true, bool indexers = true)
            {
                bool IsValid(IDSharpMemberInfo member)
                {
                    return predicate == null || predicate(member);
                }

                if (constructors)
                {
                    foreach (var member in type.GetConstructors())
                    {
                        if (IsValid(member))
                        {
                            yield return member;
                        }
                    }
                }

                foreach (var member in type.GetFields())
                {
                    if (IsValid(member))
                    {
                        yield return member;
                    }
                }
                foreach (var member in type.GetProperties())
                {
                    if (IsValid(member))
                    {
                        yield return member;
                    }
                }
                foreach (var member in type.GetEvents())
                {
                    if (IsValid(member))
                    {
                        yield return member;
                    }
                }
                foreach (var member in type.GetMethods())
                {
                    if (IsValid(member))
                    {
                        yield return member;
                    }
                }
                foreach (var member in type.GetChildrenTypes())
                {
                    if (IsValid(member))
                    {
                        yield return member;
                    }
                }

                if (indexers)
                {
                    foreach (var member in type.GetIndexers())
                    {
                        if (IsValid(member))
                        {
                            yield return member;
                        }
                    }
                }
            }
            /// <summary>
            /// Get all declared members without implementation in type
            /// </summary>
            /// <param name="predicate">Member predicate</param>
            /// <returns>All declared members without implementation</returns>
            public IEnumerable<IDSharpMemberInfo> GetDeclarations(Predicate<IDSharpMemberInfo>? predicate = null)
            {
                bool IsValid(IDSharpMemberInfo member)
                {
                    if (!member.IsDeclaration)
                    {
                        return false;
                    }

                    return predicate == null || predicate(member);
                }

                foreach (var indexer in type.GetIndexers())
                {
                    if (IsValid(indexer))
                    {
                        yield return indexer;
                    }
                }
                foreach (var property in type.GetProperties())
                {
                    if (IsValid(property))
                    {
                        yield return property;
                    }
                }
                foreach (var property in type.GetEvents())
                {
                    if (IsValid(property))
                    {
                        yield return property;
                    }
                }
                foreach (var method in type.GetMethods())
                {
                    if (IsValid(method))
                    {
                        yield return method;
                    }
                }
            }
            /// <summary>
            /// Check method on containing in current type or overriding it
            /// </summary>
            /// <param name="method">Method to check</param>
            /// <param name="includeInterfaces">Include interfaces for checking</param>
            /// <param name="result">Method that was found</param>
            /// <returns>Is method was found successfully</returns>
            public bool ContainsMethodOrOverride(IDSharpCallableMember method, bool includeInterfaces, [NotNullWhen(true)] out IDSharpMethodInfo? result)
            {
                if (method is not IDSharpMethodInfo)
                {
                    result = null;
                    return false;
                }

                IDSharpMethodInfo? Find(IDSharpType type)
                {
                    foreach (var typeMethod in type.GetMethods())
                    {
                        if (typeMethod == method ||
                            typeMethod.OverrideMethod == method)
                        {
                            return typeMethod;
                        }
                    }

                    foreach (var baseType in type.GetBaseTypes())
                    {
                        if (!includeInterfaces && baseType.ObjectType == DSharpObjectType.Interface)
                        {
                            continue;
                        }

                        var baseMethod = Find(baseType);

                        if (baseMethod != null)
                        {
                            return baseMethod;
                        }
                    }

                    return null;
                }

                result = Find(type);

                return result != null;
            }

            public bool TryFillRecursive(DSharpAssemblyBuilder assemblyBuilder, IDictionary<IDSharpType, IDSharpType> replacedTypes, [NotNullWhen(true)] out IDSharpType? filledType)
            {
                return type.TryFillRecursive(assemblyBuilder, replacedTypes, null, out filledType);
            }
            public bool TryFillRecursive(DSharpAssemblyBuilder assemblyBuilder, IDictionary<IDSharpType, IDSharpType> replacedTypes, IDSharpType[]? genericParameters, [NotNullWhen(true)] out IDSharpType? filledType)
            {
                Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers = new(replacedTypes.Count);

                foreach (var info in replacedTypes)
                {
                    replacedMembers.Add(info.Key, info.Value);
                }

                return type.TryFillRecursive(assemblyBuilder, replacedMembers, genericParameters, out filledType);
            }
            public bool TryFillRecursive(DSharpAssemblyBuilder assemblyBuilder, IDictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers, [NotNullWhen(true)] out IDSharpType? filledType)
            {
                return type.TryFillRecursive(assemblyBuilder, replacedMembers, null, out filledType);
            }
            public bool TryFillRecursive(DSharpAssemblyBuilder assemblyBuilder, IDictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers, IDSharpType[]? genericParameters, [NotNullWhen(true)] out IDSharpType? filledType)
            {
                return type.TryFillRecursive(assemblyBuilder, replacedMembers, genericParameters, out filledType, out _);
            }
            public bool TryFillRecursive(DSharpAssemblyBuilder assemblyBuilder, IDictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers, IDSharpType[]? genericParameters, [NotNullWhen(true)] out IDSharpType? filledType, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers)
            {
                if (type.IsGeneric)
                {
                    totalReplacedMembers = [];
                    filledType = null;
                    return false;
                }

                IDSharpType[] genericTypes;

                if (type.GenericTemplate == null)
                {
                    genericTypes = type.GetGenericTypes();

                    if (genericParameters != null &&
                        genericParameters.Length == genericTypes.Length)
                    {
                        for (int i = 0; i < genericTypes.Length; i++)
                        {
                            replacedMembers.TryAdd(genericTypes[i], genericParameters[i]);
                        }
                    }
                }
                else
                {
                    genericTypes = type.GetGenericParameters();
                }

                List<IDSharpType> replaced = new(genericTypes.Length);
                bool isAnyReplaced = false;

                for (int i = 0; i < genericTypes.Length; i++)
                {
                    if (genericTypes[i].TryFillRecursive(assemblyBuilder, replacedMembers, out var filledGenericType))
                    {
                        genericTypes[i] = filledGenericType;
                        isAnyReplaced = true;
                    }
                }

                foreach (var genericType in genericTypes)
                {
                    if (replacedMembers.TryGetValue(genericType, out var replacedMember) &&
                        replacedMember is IDSharpType replacedType)
                    {
                        replaced.Add(replacedType);
                        isAnyReplaced = true;
                    }
                    else
                    {
                        replaced.Add(genericType);
                    }
                }

                if (!isAnyReplaced)
                {
                    filledType = null;
                    totalReplacedMembers = [];
                    return false;
                }
                if (type.GenericTemplate != null)
                {
                    type = type.GenericTemplate;
                }

                filledType = assemblyBuilder.FillGeneric(type, null, replacedMembers, out totalReplacedMembers, replaced);
                return true;
            }
        }
        extension(IDSharpCallableMember callable)
        {
            /// <summary>
            /// Copy callable parameters to parameters list with replacing types
            /// </summary>
            /// <param name="assembly">Assembly that should contains new parameters</param>
            /// <param name="parameters">Parameters list for copying parameters</param>
            /// <param name="safeModes">Also copy parameters modes, otherwise all new parameters will be created with default mode</param>
            public void CopyParametersTo(DSharpAssemblyBuilder assembly, IList<DSharpMethodBuilderParameter> parameters, bool safeModes)
            {
                callable.CopyParametersTo<IDSharpType>(assembly, parameters, safeModes, null);
            }
            /// <summary>
            /// Copy callable parameters to parameters list with replacing types
            /// </summary>
            /// <param name="assembly">Assembly that should contains new parameters</param>
            /// <param name="parameters">Parameters list for copying parameters</param>
            /// <param name="safeModes">Also copy parameters modes, otherwise all new parameters will be created with default mode</param>
            /// <param name="replacedTypes">Types for replacing</param>
            public void CopyParametersTo<T>(DSharpAssemblyBuilder assembly, IList<DSharpMethodBuilderParameter> parameters, bool safeModes, Dictionary<T, T>? replacedTypes = null)
                where T : IDSharpType
            {
                IDSharpType GetReplacedType(IDSharpType type)
                {
                    if (replacedTypes != null)
                    {
                        return (IDSharpType)type.Replace(assembly, replacedTypes);
                    }

                    return type;
                }

                foreach (var parameter in callable.GetParameters())
                {
                    var parameterType = GetReplacedType(parameter.Type);

                    parameters.Add(new(assembly, parameter)
                    {
                        Mode = safeModes ? parameter.Mode : DSharpMethodParameterMode.Default,
                    });
                }
            }

            /// <summary>
            /// Get delegate type with same signature (parameters and return type) to current callable member.
            /// Generic parameters not supported!
            /// </summary>
            /// <param name="assembly">Assembly for creating delegate type</param>
            /// <returns>Delegate type with same signature to current callable</returns>
            public IDSharpType GetDelegateType(DSharpAssemblyBuilder assembly)
            {
                if (callable.GenericParametersCount > 0)
                {
                    throw new ArgumentException("Members with generic parameters not supported", nameof(callable));
                }

                var returnType = callable.ReturnType;

                if (callable.ParametersCount == 0)
                {
                    if (returnType != null)
                    {
                        return assembly.FillGeneric(assembly.FuncType, returnType);
                    }

                    return assembly.ActionType;
                }

                var parameters = callable.GetParameters();

                IDSharpType result;

                if (returnType == null)
                {
                    result = assembly.FillGeneric(assembly.GetActionType(parameters.Length).Type, parameters.Select(p => p.Type));
                }
                else
                {
                    result = assembly.FillGeneric(assembly.GetFuncType(parameters.Length).Type, parameters.Select(p => p.Type).Append(returnType));
                }

                return result;
            }
            /// <summary>
            /// Check method on same signature to specified delegate type.
            /// Specified delegate type should contains Invoke method
            /// </summary>
            /// <param name="delegateType">Custom delegate type for comparing signatures</param>
            /// <param name="strict">Strict generic parameters check</param>
            /// <returns>Is current method have same signature to specified delegate type</returns>
            public bool SameSignatureToDelegate(IDSharpType delegateType, bool strict = true)
            {
                var info = DSharpCustomDelegateType.Create(delegateType);
                var invokeMethod = info.InvokeMethod;

                if (invokeMethod.ParametersCount != callable.ParametersCount ||
                    invokeMethod.ReturnType != callable.ReturnType)
                {
                    return false;
                }

                var invokeParameters = info.InvokeMethod.GetParameters();
                var callableParameters = callable.GetParameters();

                for (int i = 0; i < callableParameters.Length; i++)
                {
                    var invokeParameter = invokeParameters[i];
                    var parameter = callableParameters[i];

                    if (invokeParameter.Mode != parameter.Mode && 
                        invokeParameter.Mode != DSharpMethodParameterMode.Default &&
                        invokeParameter.Mode != DSharpMethodParameterMode.This)
                    {
                        return false;
                    }

                    var invokeParameterType = invokeParameter.Type;

                    if (!strict && invokeParameterType.IsGeneric)
                    {
                        if (!invokeParameterType.CanReplaceGenericType(parameter.Type))
                        {
                            return false;
                        }

                        continue;
                    }
                    if (invokeParameter.Type != parameter.Type)
                    {
                        return false;
                    }
                }

                return true;
            }
        }
        extension(DSharpBinaryOperator @operator)
        {
            /// <summary>
            /// Check is operator logical
            /// </summary>
            /// <returns>Is operator logical</returns>
            public bool IsLogical()
            {
                return @operator == DSharpBinaryOperator.LogicalAnd ||
                       @operator == DSharpBinaryOperator.LogicalOr ||
                       @operator == DSharpBinaryOperator.LogicalEquals ||
                       @operator == DSharpBinaryOperator.LogicalNotEquals ||
                       @operator == DSharpBinaryOperator.LogicalLess ||
                       @operator == DSharpBinaryOperator.LogicalLessOrEquals ||
                       @operator == DSharpBinaryOperator.LogicalGreater ||
                       @operator == DSharpBinaryOperator.LogicalGreaterOrEquals;
            }
        }
        extension(StatementNode statement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement<T>(Func<T, StatementsEnumerationAction> handler)
            {
                statement.ForEachStatement(statement =>
                {
                    if (statement is T typedStatement)
                    {
                        return handler(typedStatement);
                    }

                    return StatementsEnumerationAction.Continue;
                });
            }
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                if (statement is BlockStatementNode blockStatement)
                {
                    blockStatement.ForEachStatement(handler);
                }
                else if (statement is TryStatementNode tryStatement)
                {
                    tryStatement.ForEachStatement(handler);
                }
                else if (statement is IfStatementNode ifStatement)
                {
                    ifStatement.ForEachStatement(handler);
                }
                else if (statement is InvokableStatementNode invokableStatement)
                {
                    invokableStatement.ForEachStatement(handler);
                }
                else if (statement is UsingVariableStatementNode usingVariableStatement)
                {
                    usingVariableStatement.ForEachStatement(handler);
                }
                else if (statement is ForStatementNode forStatement)
                {
                    forStatement.ForEachStatement(handler);
                }
                else if (statement is ForeachStatementNode foreachStatement)
                {
                    foreachStatement.ForEachStatement(handler);
                }
                else if (statement is WhileStatementNode whileStatement)
                {
                    whileStatement.ForEachStatement(handler);
                }
                else if (statement is LockStatementNode lockStatement)
                {
                    lockStatement.ForEachStatement(handler);
                }
                else if (statement is UnsafeStatementNode unsafeStatement)
                {
                    unsafeStatement.ForEachStatement(handler);
                }
            }
        }
        extension(UnsafeStatementNode forStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                forStatement.Body?.ForEachStatement(handler);
            }
        }
        extension(LockStatementNode forStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                forStatement.Body?.ForEachStatement(handler);
            }
        }
        extension(ForStatementNode forStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                forStatement.Body?.ForEachStatement(handler);
            }
        }
        extension(ForeachStatementNode foreachStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                foreachStatement.Body?.ForEachStatement(handler);
            }
        }
        extension(WhileStatementNode whileStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                whileStatement.Body?.ForEachStatement(handler);
            }
        }
        extension(UsingVariableStatementNode usingVariableStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                usingVariableStatement.Body?.ForEachStatement(handler);
            }
        }
        extension(InvokableStatementNode invokableStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                invokableStatement.Invokable?.Body?.ForEachStatement(handler);
            }
        }
        extension(IfStatementNode ifStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                ifStatement.ThenBranch?.ForEachStatement(handler);
                ifStatement.ElseBranch?.ForEachStatement(handler);
            }
        }
        extension(StatementNode statement)
        {
            /// <summary>
            /// Check all paths in current if statement for returning values
            /// </summary>
            /// <param name="assembly">Assembly builder for finding types</param>
            /// <param name="returnTypes">Buffer for writing types that returns</param>
            /// <param name="requiredReturnType">Type of value that should be returned</param>
            /// <param name="context">Compiler context</param>
            /// <returns>Is all paths returns some value</returns>
            public bool AllPathReturns(DSharpAssemblyBuilder assembly, Dictionary<ExpressionNode, IDSharpType> returnTypes, IDSharpType requiredReturnType, DSharpCompilerContext context)
            {
                bool allPathReturn = DSharpAstPathAnalyzer.AllPathReturns(statement, out var selectedStatements);

                foreach (var selectedStatement in selectedStatements)
                {
                    if (selectedStatement is not ExpressionStatementNode expressionStatement ||
                        expressionStatement.Expression == null ||
                        expressionStatement.Expression is ThrowExpressionNode)
                    {
                        continue;
                    }

                    var expression = expressionStatement.Expression;
                    IDSharpMemberInfo? expressionType;

                    try
                    {
                        expressionType = expression.GetExpressionType(assembly, context, requiredReturnType);
                    }
#if DEBUG
                    catch
                    {
                        throw;
#else
                    catch (Exception error)
                    {
                        Console.WriteLine(error);
                        return false;
#endif
                    }

                    if (expressionType == null || !expressionType.TryGetTypeOrReturnType(out var returnType))
                    {
                        return false;
                    }

                    returnTypes.Add(expression, returnType);
                }

                return allPathReturn;
            }
        }
        extension(TryStatementNode tryStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                tryStatement.TryBlock?.ForEachStatement(handler);

                foreach (var catchBlock in tryStatement.CatchBlocks)
                {
                    catchBlock?.ForEachStatement(handler);
                }

                tryStatement.FinallyBlock?.ForEachStatement(handler);
            }
        }
        extension(BlockStatementNode blockStatement)
        {
            /// <summary>
            /// Handle all statements in current block.
            /// It automatically handle other statements blocks
            /// </summary>
            /// <param name="handler">Statement handler. It should return value for continuing enumeration (true) or for stopping (false)</param>
            public void ForEachStatement(Func<StatementNode, StatementsEnumerationAction> handler)
            {
                foreach (var statement in blockStatement.Statements)
                {
                    var action = handler(statement);

                    if (action == StatementsEnumerationAction.Stop)
                    {
                        return;
                    }
                    else if (action == StatementsEnumerationAction.SkipCurrent)
                    {
                        continue;
                    }

                    statement.ForEachStatement(handler);
                }
            }
        }
        extension(ExpressionNode expression)
        {
            /// <summary>
            /// Get nearest common type between two expressions
            /// </summary>
            /// <param name="assembly">Assembly builder for finding types</param>
            /// <param name="context">Compiler context</param>
            /// <param name="other">Other expression for finding nearest common type with current expression</param>
            /// <returns>Nearest common type between two expressions</returns>
            /// <exception cref="InvalidOperationException">Unable to get expression type</exception>
            public IDSharpType GetNearestCommonTypeWith(DSharpAssemblyBuilder assembly, DSharpCompilerContext context, ExpressionNode other)
            {
                static IDSharpType GetType(IDSharpMemberInfo? memberInfo, ExpressionNode expression)
                {
                    if (memberInfo == null ||
                        !memberInfo.TryGetTypeOrReturnType(out var type))
                    {
                        throw new DSharpCompilerException($"Unable to get expression type: {expression}", expression);
                    }

                    return type;
                }

                if (expression.IsThrowExpression())
                {
                    return GetType(other.GetExpressionType(assembly, context), other);
                }
                if (other.IsThrowExpression())
                {
                    return GetType(expression.GetExpressionType(assembly, context), expression);
                }

                var firstExpressionType = expression.GetExpressionType(assembly, context);
                var secondExpressionType = other.GetExpressionType(assembly, context);
                var firstType = GetType(firstExpressionType, expression);
                var secondType = GetType(secondExpressionType, other);

                if (firstType.GenericTemplate == assembly.NullableType)
                {
                    var nullableValueProperty = DSharpNullableType.GetValueProperty(firstType);
                    return nullableValueProperty.PropertyType.GetNearestCommonType(secondType);
                }

                return firstType.GetNearestCommonType(secondType);
            }

            /// <summary>
            /// Is current expression null
            /// </summary>
            /// <returns>Is current expression null</returns>
            public bool IsNullExpression()
            {
                while (expression is ParenContainedExpressionNode parenContained)
                {
                    expression = parenContained.Expression!;
                }

                if (expression is LiteralExpressionNode literalExpression)
                {
                    return literalExpression.Type == DSharpLiteralType.Null;
                }

                return false;
            }
            /// <summary>
            /// Is current expression throw
            /// </summary>
            /// <returns>Is current expression throw</returns>
            public bool IsThrowExpression()
            {
                while (expression is ParenContainedExpressionNode parenContained)
                {
                    expression = parenContained.Expression!;
                }

                return expression is ThrowExpressionNode;
            }

            /// <summary>
            /// Try to find member that contains or returns delegate and get it's type
            /// </summary>
            /// <param name="assembly">Assembly builder for finding types</param>
            /// <param name="context">Compiler context</param>
            /// <param name="result">Type of delegate that provided by member</param>
            /// <returns>Is delegate type successfully got</returns>
            public bool TryGetTypeAsDelegateReturnType(DSharpAssemblyBuilder assembly, DSharpCompilerContext context, [NotNullWhen(true)] out IDSharpType? result)
            {
                result = null;

                try
                {
                    var callExpressionType = expression.GetRealExpressionType(assembly, context);

                    if (callExpressionType.ObjectType == DSharpObjectType.Delegate)
                    {
                        result = callExpressionType;
                        return true;
                    }
                }
                catch
                {
                }

                return false;
            }
            /// <summary>
            /// Get result type of expression
            /// </summary>
            /// <param name="assembly">Assembly builder for finding types</param>
            /// <param name="context">Compiler context</param>
            /// <returns>Result type of expression</returns>
            /// <exception cref="InvalidOperationException"></exception>
            /// <exception cref="ArgumentException"></exception>
            public IDSharpMemberInfo? GetExpressionType(DSharpAssemblyBuilder assembly, DSharpCompilerContext context = default, IDSharpType? directRequiredType = null)
            {
                if (expression is LiteralExpressionNode literalExpression)
                {
                    if (literalExpression.Type == DSharpLiteralType.Null)
                    {
                        var resolvedType = context.TypeResolver?.Invoke(expression);

                        if (resolvedType != null)
                        {
                            return resolvedType;
                        }
                    }

                    try
                    {
                        return assembly.GetType(literalExpression.Type);
                    }
                    catch (Exception error)
                    {
                        throw new InvalidOperationException($"Unable to get get of literal expression: {expression}", error);
                    }
                }
                else if (expression is ParenContainedExpressionNode parenContainedExpression)
                {
                    if (parenContainedExpression.Expression == null)
                    {
                        throw new InvalidOperationException($"Incomplete expression: {expression}");
                    }

                    return parenContainedExpression.Expression.GetExpressionType(assembly, context);
                }
                else if (expression is RefExpressionNode refExpression)
                {
                    if (refExpression.ReferencedExpression == null)
                    {
                        throw new InvalidOperationException($"Incomplete expression: {expression}");
                    }

                    return refExpression.ReferencedExpression.GetExpressionType(assembly, context);
                }
                else if (expression is NameOfExpressionNode)
                {
                    return assembly.StringType;
                }
                else if (expression is TypeOfExpressionNode)
                {
                    return assembly.TypeType;
                }
                else if (expression is SizeOfExpressionNode)
                {
                    return assembly.Int32Type;
                }
                else if (expression is IsExpressionNode)
                {
                    return assembly.BoolType;
                }
                else if (expression is CallExpressionNode callExpression)
                {
                    if (callExpression.Callee != null &&
                        callExpression.Callee.TryGetTypeAsDelegateReturnType(assembly, context, out var delegateType))
                    {
                        var delegateInfo = DSharpCustomDelegateType.Create(delegateType);
                        return delegateInfo.InvokeMethod.ReturnType;
                    }

                    var callingInfo = context.FindMethod(callExpression);
                    return callingInfo.GetReturnType(assembly);
                }
                else if (expression is ThisExpressionNode thisExpression)
                {
                    var scope = context.Scope;

                    if (scope != null &&
                        scope.TryGetCapturedInstance(out _, out var variableField) &&
                        variableField.FieldType != null &&
                        context.Assembly != null)
                    {
                        return (IDSharpType)context.Assembly.GetType(variableField.FieldType);
                    }

                    while (scope != null)
                    {
                        if (scope is DSharpCompilerMethodScope methodScope &&
                                 methodScope.IsRoot &&
                                 methodScope.Method.DeclaringType != null)
                        {
                            return methodScope.Method.DeclaringType;
                        }

                        scope = scope.Parent;
                    }

                    throw new DSharpCompilerException($"Unable to get type of \"this\"", expression);
                }
                else if (expression is BaseExpressionNode baseExpression)
                {
                    var currentMember = context.CurrentMember;

                    var scope = context.Scope;

                    if (scope != null &&
                        scope.TryGetCapturedInstance(out _, out var variableField) &&
                        variableField.FieldType != null &&
                        context.Assembly != null)
                    {
                        currentMember = (IDSharpType)context.Assembly.GetType(variableField.FieldType);
                    }
                    if (currentMember == null)
                    {
                        throw new DSharpCompilerException("Unable to get type of \"base\" because current member not provided", expression);
                    }
                    if (currentMember.IsStatic)
                    {
                        throw new DSharpCompilerException("Unable to access to base inside static member", expression);
                    }

                    IDSharpType currentType;

                    if (currentMember is IDSharpType typeMember)
                    {
                        currentType = typeMember;
                    }
                    else
                    {
                        if (currentMember.DeclaringType == null)
                        {
                            throw new DSharpCompilerException("Unable to get type of \"base\" from member without declaring type", expression);
                        }

                        currentType = currentMember.DeclaringType;
                    }

                    var baseTypes = currentType.GetBaseTypes().Where(t => t.ObjectType != DSharpObjectType.Interface);

                    foreach (var baseType in baseTypes)
                    {
                        return baseType;
                    }

                    if (context.Assembly != null && currentType != context.Assembly.ObjectType)
                    {
                        return context.Assembly.ObjectType;
                    }

                    throw new DSharpCompilerException($"Unable to get type of \"base\" from type that do not have base types \"{currentType}\"", expression);
                }
                if (expression is IdentifierExpressionNode identifierExpression)
                {
                    if (context.Scope != null)
                    {
                        if (context.Scope.TryGetCapturedVariable(identifierExpression, out _, out var variableField))
                        {
                            if (variableField.FieldType == null)
                            {
                                throw new DSharpCompilerException("Field type not setted for captured variable", expression);
                            }

                            return (IDSharpType)assembly.GetType(variableField.FieldType);
                        }
                        else if (context.Scope.TryGetFirstIterationMethodInfo(out var iterationMethodInfo))
                        {
                            var field = iterationMethodInfo.Enumerator.GetFieldOrDefault(identifierExpression.Name);

                            if (field != null)
                            {
                                return field.FieldType;
                            }
                        }
                    }
                    if (identifierExpression.TryGetLocalMember(context, out var localMember))
                    {
                        return localMember.Type;
                    }
                    else if (identifierExpression.TryFindIdentifierDeclaration(out var identifierDeclaration))
                    {
                        if (identifierDeclaration is OutExpressionNode outExpression &&
                            outExpression.Type != null)
                        {
                            return (IDSharpType)assembly.GetType(context.ResolveType(outExpression.Type));
                        }
                        else if (identifierDeclaration is IsTypeExpressionNode isTypeExpression &&
                                 isTypeExpression.DestinationType != null)
                        {
                            return (IDSharpType)assembly.GetType(context.ResolveType(isTypeExpression.DestinationType));
                        }
                    }
                }

                if (expression is DelegateExpressionNode delegateExpression)
                {
                    if (directRequiredType != null && directRequiredType.ObjectType != DSharpObjectType.Delegate)
                    {
                        throw new DSharpCompilerException($"Required type should be delegate, got \"{directRequiredType}\"", expression);
                    }

                    IDSharpType? returnType = null;
                    List<IDSharpType>? parameterTypes = null;
                    DSharpCustomDelegateType? requestedDelegateInfo = null;

                    if (delegateExpression.Parameters.Count > 0)
                    {
                        directRequiredType ??= context.TypeResolver?.Invoke(delegateExpression);

                        if (directRequiredType == null)
                        {
                            throw new DSharpCompilerException("Unable to detect delegate type", expression);
                        }

                        requestedDelegateInfo = DSharpCustomDelegateType.Create(directRequiredType);
                        var invokeMethodParameters = requestedDelegateInfo.InvokeMethod.GetParameters();

                        if (invokeMethodParameters.Length != delegateExpression.Parameters.Count)
                        {
                            throw new DSharpCompilerException($"Delegate parameters count not match to required delegate \"{directRequiredType}\"", expression);
                        }

                        parameterTypes = new(invokeMethodParameters.Length);

                        for (int i = 0; i < invokeMethodParameters.Length; i++)
                        {
                            var parameterExpression = delegateExpression.Parameters[i];
                            var parameter = invokeMethodParameters[i];

                            if (parameterExpression.Mode != parameter.Mode &&
                                parameterExpression.Mode != DSharpMethodParameterMode.This &&
                                parameter.Mode != DSharpMethodParameterMode.This)
                            {
                                throw new DSharpCompilerException($"Delegate parameter \"{parameterExpression.Name}\" mode ({parameterExpression.Mode.ToString().ToLower()}) not match to parameter at same index in required delegate type \"{directRequiredType}\" ({parameter})", parameterExpression);
                            }

                            parameterTypes.Add(parameter.Type);
                        }
                    }

                    var argsResolverContext = context;

                    if (parameterTypes != null)
                    {
                        argsResolverContext.TypeResolver = obj =>
                        {
                            if (obj is IdentifierExpressionNode expressionNode)
                            {
                                var argIndex = delegateExpression.Parameters.Select(p => p.Name).IndexOf(expressionNode.Name);

                                if (argIndex != -1 &&
                                    argIndex < parameterTypes.Count)
                                {
                                    return parameterTypes[argIndex];
                                }
                            }

                            return context.TypeResolver?.Invoke(obj);
                        };
                    }

                    if (delegateExpression.Body != null)
                    {
                        var body = delegateExpression.Body;

                        if (body.Token.Type == DSharpTokenType.Lambda &&
                            body.Statements.FirstOrDefault() is ExpressionStatementNode expressionStatement &&
                            expressionStatement.Expression != null)
                        {
                            try
                            {
                                returnType = expressionStatement.Expression.GetRealExpressionType(assembly, argsResolverContext);
                            }
                            catch (Exception error)
                            {
                                Debug.WriteLine(error);
                            }
                        }
                        else
                        {
                            List<ExpressionNode>? returnExpressions = null;
                            List<YieldStatementNode> yieldReturnStatements = [];
                            bool isIteration = false;

                            if (body.Contains(skipMethodsAndDelegates: true, buffer: yieldReturnStatements))
                            {
                                isIteration = true;
                                returnExpressions = [];

                                foreach (var yieldReturnStatement in yieldReturnStatements)
                                {
                                    if (yieldReturnStatement.Statement is ReturnStatementNode returnStatement &&
                                        returnStatement.Value != null)
                                    {
                                        returnExpressions.Add(returnStatement.Value);
                                    }
                                }
                            }
                            else
                            {
                                List<ReturnStatementNode> returnStatements = [];

                                if (body.Contains(skipMethodsAndDelegates: true, buffer: returnStatements))
                                {
                                    returnExpressions = [.. returnStatements.Where(s => s.Value != null).Select(s => s.Value!)];
                                }
                            }

                            if (returnExpressions != null && returnExpressions.Count > 0)
                            {
                                List<IDSharpType> expressionsType = [.. returnExpressions.Select(e => e.GetRealExpressionType(assembly, argsResolverContext, null))];
                                var nearestCommonType = expressionsType.GetNearestCommonType();

                                if (isIteration)
                                {
                                    returnType = assembly.FillGeneric(assembly.TypedIEnumerableType, nearestCommonType);
                                }
                                else
                                {
                                    returnType = nearestCommonType;
                                }
                            }
                            else if (isIteration)
                            {
                                returnType = assembly.IEnumerableType;
                            }
                        }
                    }
                    if (requestedDelegateInfo != null)
                    {
                        var requestedReturnType = requestedDelegateInfo.InvokeMethod.ReturnType;

                        if (returnType != requestedReturnType)
                        {
                            throw new DSharpCompilerException($"Return type not match to required delegate \"{directRequiredType}\"", expression);
                        }

                        return directRequiredType;
                    }

                    IDSharpType delegateType;

                    if (returnType == null)
                    {
                        delegateType = assembly.GetActionType(parameterTypes?.Count ?? 0).Type;
                    }
                    else
                    {
                        delegateType = assembly.GetFuncType(parameterTypes?.Count ?? 0).Type;
                        parameterTypes ??= [];
                        parameterTypes.Add(returnType);
                    }
                    if (parameterTypes == null)
                    {
                        return delegateType;
                    }

                    return assembly.FillGeneric(delegateType, parameterTypes);
                }
                else if (expression is UnaryExpressionNode unaryExpression)
                {
                    if (unaryExpression.Operand == null)
                    {
                        throw new ArgumentException($"Unable to get type of expression because operand of expression is null: {expression}", nameof(expression));
                    }

                    var operandMember = unaryExpression.Operand.GetExpressionType(assembly, context);

                    if (unaryExpression.Operator == DSharpUnaryOperator.Not)
                    {
                        if (operandMember is IDSharpType operandType &&
                            operandType.CanCastTo(assembly.BoolType, out var castOperator) == DSharpCastAvailability.Implicit)
                        {
                            return assembly.BoolType;
                        }
                        else
                        {
                            throw new InvalidOperationException($"NOT operator requires boolean value, got \"{operandMember}\": {expression}");
                        }
                    }
                    else if (unaryExpression.Operator == DSharpUnaryOperator.AddressOf)
                    {
                        DSharpMemberSearchResult memberSearchResult;

                        try
                        {
                            if (!context.TryResolveMember(unaryExpression.Operand, out memberSearchResult))
                            {
                                throw new DSharpCompilerException("Unable to resolve member for getting address", unaryExpression.Operand);
                            }
                        }
                        catch (Exception error)
                        {
                            throw new DSharpCompilerException("Unable to resolve member for getting address", unaryExpression.Operand, error);
                        }

                        if (memberSearchResult.ParameterInfo != null ||
                            memberSearchResult.MemberInfo is IDSharpFieldInfo)
                        {
                            operandMember = assembly.CreatePointer(memberSearchResult.ParameterInfo?.Type ??
                                                                   ((IDSharpFieldInfo)memberSearchResult.MemberInfo).FieldType);
                        }
                        else if (memberSearchResult.MemberInfo is IDSharpIndexerInfo indexer &&
                                 indexer.DeclaringType?.GenericTemplate == assembly.TypedPointerType)
                        {
                            operandMember = indexer.DeclaringType;
                        }
                        else
                        {
                            throw new DSharpCompilerException($"Getting address available only for variables, fields and pointer indexer, got \"{memberSearchResult.MemberInfo}\"", unaryExpression.Operand);
                        }
                    }
                    else if (unaryExpression.Operator == DSharpUnaryOperator.Dereference)
                    {
                        if (operandMember == null ||
                            !operandMember.TryGetTypeOrReturnType(out var returnType))
                        {
                            throw new DSharpCompilerException("Unable to get operand return type", unaryExpression.Operand);
                        }
                        if (returnType.GenericTemplate != assembly.TypedPointerType)
                        {
                            throw new DSharpCompilerException($"Dereference available only for typed pointers, but got type \"{returnType}\"", unaryExpression.Operand);
                        }

                        operandMember = returnType.GetGenericParameters().First();
                    }

                    return operandMember;
                }
                else if (expression is NewExpressionNode newExpression)
                {
                    IDSharpType? type = null;

                    if (newExpression.Type != null)
                    {
                        if (context.Assembly != null && context.TryResolveType(newExpression.Type, out var resolvedTypeToken))
                        {
                            type = context.Assembly.GetType(resolvedTypeToken) as IDSharpType;
                        }
                        else
                        {
                            if (context.Assembly != null)
                            {
                                type = context.Assembly.GetType(context.ResolveType(newExpression.Type)) as IDSharpType;
                            }
                            else
                            {
                                type = assembly.GetType(newExpression.Type);
                            }
                        }
                    }
                    else
                    {
                        if (directRequiredType != null)
                        {
                            return directRequiredType;
                        }

                        throw new DSharpCompilerException("Type was required", expression);
                    }
                    if (type == null)
                    {
                        return null;
                    }

                    if (expression is NewArrayExpressionNode newArrayExpression)
                    {
                        if (newArrayExpression.IsStackAlloc)
                        {
                            return assembly.CreateSpan(type);
                        }

                        return assembly.CreateArray(type);
                    }

                    return type;
                }
                else if (context.TryResolveMember(expression, directRequiredType, out var resolveResult))
                {
                    if (resolveResult.MethodCallingInfo != null &&
                        resolveResult.MethodCallingInfo.Callable.ReturnType != null)
                    {
                        var methodReturnType = resolveResult.MethodCallingInfo.GetReturnType(assembly);

                        if (methodReturnType != null &&
                            context.Assembly != null &&
                            resolveResult.IsNullable &&
                            methodReturnType.IsValueType())
                        {
                            methodReturnType = context.Assembly.CreateNullable(methodReturnType);
                        }

                        return methodReturnType;
                    }
                    if (resolveResult.MemberInfo is IDSharpMethodInfo method && resolveResult.MethodCallingInfo == null)
                    {
                        if (directRequiredType != null &&
                            directRequiredType.ObjectType == DSharpObjectType.Delegate &&
                            method.SameSignatureToDelegate(directRequiredType, false))
                        {
                            return directRequiredType;
                        }

                        return method.GetDelegateType(assembly);
                    }
                    if (resolveResult.MemberInfo.TryGetReturnType(out var returnType))
                    {
                        if (context.Assembly != null &&
                            resolveResult.IsNullable &&
                            returnType.IsValueType())
                        {
                            return context.Assembly.CreateNullable(returnType);
                        }

                        return returnType;
                    }
                    if (resolveResult.MemberInfo is IDSharpEventInfo eventMember)
                    {
                        return eventMember.GetHandlersField(expression, context);
                    }

                    return resolveResult.MemberInfo;
                }
                else if (expression.TrySimplifyToLiteral(out var literal))
                {
                    return assembly.GetType(literal.Type);
                }
                else if (expression is BinaryExpressionNode binaryExpression)
                {
                    if (binaryExpression.Left == null ||
                        binaryExpression.Right == null)
                    {
                        throw new ArgumentException($"Incomplete operator expression: {expression}", nameof(expression));
                    }

                    var left = binaryExpression.Left;
                    var right = binaryExpression.Right;
                    var binaryOperator = binaryExpression.Operator;

                    if (left.GetExpressionType(assembly, context) is not IDSharpType leftType)
                    {
                        throw new InvalidOperationException($"Unable to compile binary operation. Unable to get type of left expression: {left}");
                    }
                    if (right.GetExpressionType(assembly, context) is not IDSharpType rightType)
                    {
                        throw new InvalidOperationException($"Unable to compile binary operation. Unable to get type of right expression: {right}");
                    }
                    if (!leftType.CanPerformBinaryOperation(rightType, binaryOperator, out var @operator))
                    {
                        throw new InvalidOperationException($"Unable to perform {binaryOperator} operation with \"{leftType}\" and \"{rightType}\": {left}");
                    }
                    if (@operator != null)
                    {
                        return @operator.ReturnType;
                    }
                    if (binaryExpression.Operator.IsLogical())
                    {
                        return assembly.BoolType;
                    }

                    return binaryExpression.Left.VerifyAndUniteType(assembly, binaryExpression.Right, context);
                }
                else if (expression is DecrementExpressionNode decrementExpression)
                {
                    if (decrementExpression.Expression == null)
                    {
                        throw new ArgumentException($"Unable to get type of expression because expression is null: {expression}", nameof(expression));
                    }

                    return decrementExpression.Expression.GetExpressionType(assembly, context);
                }
                else if (expression is IncrementExpressionNode incrementExpression)
                {
                    if (incrementExpression.Expression == null)
                    {
                        throw new ArgumentException($"Unable to get type of expression because expression is null: {expression}", nameof(expression));
                    }

                    return incrementExpression.Expression.GetExpressionType(assembly, context);
                }
                else if (expression is ArrayAccessExpressionNode arrayExpression)
                {
                    var indexer = context.FindIndexer(arrayExpression);
                    return indexer.GetReturnType(assembly);
                }
                else if (expression is CastExpressionNode castExpression)
                {
                    if (castExpression.Type == null || castExpression.Expression == null)
                    {
                        throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                    }

                    var typeToken = context.ResolveType(castExpression.Type);
                    var type = (IDSharpType)assembly.GetType(typeToken);

                    if (castExpression.Expression.GetExpressionType(assembly, context) is not IDSharpType expressionType)
                    {
                        throw new DSharpCompilerException($"Unable to get type of expression", expression);
                    }
                    if (!expressionType.IsAssignableTo(type, false))
                    {
                        throw new DSharpCompilerException($"Unable to cast \"{expressionType}\" to \"{type}\"", expression);
                    }

                    return type;
                }
                else if (expression is ConditionalExpressionNode conditionalExpression)
                {
                    if (conditionalExpression.TrueExpression == null || conditionalExpression.FalseExpression == null)
                    {
                        throw new ArgumentException($"Invalid conditional expression: {expression}", nameof(expression));
                    }
                    if (conditionalExpression.TrueExpression.IsNullExpression())
                    {
                        return conditionalExpression.FalseExpression.GetExpressionType(assembly, context);
                    }
                    else if (conditionalExpression.FalseExpression.IsNullExpression())
                    {
                        return conditionalExpression.TrueExpression.GetExpressionType(assembly, context);
                    }

                    return conditionalExpression.TrueExpression.GetNearestCommonTypeWith(assembly, context, conditionalExpression.FalseExpression);
                }
                else if (expression is AsExpressionNode asExpression)
                {
                    if (asExpression.ConvertType == null)
                    {
                        throw new InvalidOperationException($"Type for converting not specified: {asExpression}");
                    }

                    var typeToken = context.ResolveType(asExpression.ConvertType);

                    return (IDSharpType)assembly.GetType(typeToken);
                }
                else if (expression is SelectNotNullExpressionNode selectNotNullExpression)
                {
                    if (selectNotNullExpression.Left == null || selectNotNullExpression.Right == null)
                    {
                        throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                    }
                    if (selectNotNullExpression.Left.IsNullExpression())
                    {
                        return selectNotNullExpression.Right.GetExpressionType(assembly, context);
                    }
                    else if (selectNotNullExpression.Right.IsNullExpression())
                    {
                        return selectNotNullExpression.Left.GetExpressionType(assembly, context);
                    }

                    return selectNotNullExpression.Left.GetNearestCommonTypeWith(assembly, context, selectNotNullExpression.Right);
                }
                else if (expression is SwitchExpressionNode switchExpression)
                {
                    List<IDSharpType> caseTypes = [];
                    bool hasDefault = false;

                    foreach (var caseExpression in switchExpression.Cases)
                    {
                        if (caseExpression.ValueExpression == null)
                        {
                            throw new DSharpCompilerException("Case should contains body", caseExpression);
                        }

                        hasDefault |= caseExpression.IsDefault;
                        var type = caseExpression.ValueExpression.GetRealExpressionType(assembly, context);
                        caseTypes.Add(type);
                    }

                    if (!hasDefault)
                    {
                        throw new DSharpCompilerException("Switch expression requires default case", expression);
                    }
                    if (caseTypes.Count == 0)
                    {
                        throw new DSharpCompilerException("Empty switch expression", expression);
                    }

                    return caseTypes.GetNearestCommonType();
                }

                throw new DSharpCompilerException($"Unable to get type of expression: {expression}", expression);
            }
            /// <summary>
            /// Get expression returning type or throw exception
            /// </summary>
            /// <param name="assembly">Assembly builder for finding types</param>
            /// <param name="context">Compiler context</param>
            /// <returns>Type of returning value</returns>
            /// <exception cref="DSharpCompilerException">Unable to find value expression type</exception>
            public IDSharpType GetRealExpressionType(DSharpAssemblyBuilder assembly, DSharpCompilerContext context = default, IDSharpType? directRequiredType = null)
            {
                IDSharpMemberInfo? valueMember;

                try
                {
                    valueMember = expression.GetExpressionType(assembly, context, directRequiredType);
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException("Unable to find value expression type", expression, error);
                }

                if (valueMember == null ||
                    !valueMember.TryGetTypeOrReturnType(out var valueType))
                {
                    throw new DSharpCompilerException("Unable to find value expression type", expression);
                }

                return valueType;
            }
            public IDSharpType? VerifyAndUniteType(DSharpAssemblyBuilder assembly, ExpressionNode otherExpression, DSharpCompilerContext context = default)
            {
                var leftTypeMember = expression.GetExpressionType(assembly, context);
                var rightTypeMember = otherExpression.GetExpressionType(assembly, context);

                if (leftTypeMember == null || rightTypeMember == null)
                {
                    throw new InvalidOperationException($"Unable to find one of expressions type. Left: {leftTypeMember}, right: {rightTypeMember}");
                }

                IDSharpType? leftType = leftTypeMember as IDSharpType;
                IDSharpType? rightType = rightTypeMember as IDSharpType;

                if ((leftType == null || rightType == null) &&
                    (!leftTypeMember.TryGetReturnType(out leftType) ||
                    !rightTypeMember.TryGetReturnType(out rightType)))
                {
                    throw new InvalidOperationException($"Expression must return value. Left: {leftTypeMember}, right: {rightTypeMember}");
                }
                if (leftType == rightType)
                {
                    return leftType;
                }

                var stringType = assembly.StringType;

                if (leftType == stringType ||
                    rightType == stringType)
                {
                    return stringType;
                }
                if (DSharpBuildInTypes.TryGetInfo(leftType, out var leftTypeInfo) &&
                    DSharpBuildInTypes.TryGetInfo(rightType, out var rightTypeInfo))
                {
                    if (rightTypeInfo.Size > leftTypeInfo.Size)
                    {
                        return leftType;
                    }
                    else
                    {
                        if (leftTypeInfo.IsPointFloating())
                        {
                            return leftType;
                        }

                        return rightType;
                    }
                }

                throw new InvalidOperationException($"Can not get type for expressions: {expression}, {otherExpression}");
            }
            public bool TrySimplifyToLiteral([NotNullWhen(true)] out DSharpLiteralValue result)
            {
                result = default;

                if (expression is LiteralExpressionNode literalExpression)
                {
                    result = literalExpression.Value;
                    return true;
                }
                else if (expression is UnaryExpressionNode unaryExpression &&
                         unaryExpression.Operator != DSharpUnaryOperator.Dereference &&
                         unaryExpression.Operator != DSharpUnaryOperator.AddressOf &&
                         unaryExpression.Operand?.TrySimplifyToLiteral(out var value) == true)
                {
                    if (value.IsBool)
                    {
                        if (unaryExpression.Operator == DSharpUnaryOperator.Not)
                        {
                            result = !value.AsBool();
                            return true;
                        }

                        return false;
                    }
                    else if (value.IsNumber)
                    {
                        if (unaryExpression.Operator == DSharpUnaryOperator.Minus ||
                            unaryExpression.Operator == DSharpUnaryOperator.Increment ||
                            unaryExpression.Operator == DSharpUnaryOperator.Decrement)
                        {
                            result = DSharpLiteralValue.MathOperation(unaryExpression.Operator, value);
                            return true;
                        }
                    }

                    return false;
                }
                if (expression is not BinaryExpressionNode binaryExpression)
                {
                    return false;
                }

                List<DSharpLiteralValue> valuesStack = [];

                foreach (var pair in DSharpBinaryExpressionCompiler.Compile(binaryExpression))
                {
                    if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.Default)
                    {
                        if (pair.Left == null ||
                            !pair.Left.TrySimplifyToLiteral(out var leftValue) ||
                            pair.Right == null ||
                            !pair.Right.TrySimplifyToLiteral(out var rightValue))
                        {
                            return false;
                        }

                        var value = DSharpLiteralValue.MathOperation(pair.Operator, leftValue, rightValue);
                        valuesStack.Add(value);
                    }
                    else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.CompileLeftBeforeRight)
                    {
                        if (pair.Left == null ||
                            !pair.Left.TrySimplifyToLiteral(out var value))
                        {
                            return false;
                        }

                        valuesStack.Add(value);
                    }
                    else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.PreviousAsLeft)
                    {
                        if (pair.Right == null || 1 > valuesStack.Count ||
                            !pair.Right.TrySimplifyToLiteral(out var rightValue))
                        {
                            return false;
                        }

                        var leftValue = valuesStack[^1];
                        var value = DSharpLiteralValue.MathOperation(pair.Operator, leftValue, rightValue);
                        valuesStack.Add(value);
                    }
                    else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.WithPrevious ||
                             pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.CompileLeftAfterRight)
                    {
                        if (2 > valuesStack.Count)
                        {
                            return false;
                        }

                        var leftValue = valuesStack[^2];
                        var rightValue = valuesStack[^1];
                        var value = DSharpLiteralValue.MathOperation(pair.Operator, leftValue, rightValue);
                        valuesStack.Add(value);
                    }
                }

                if (valuesStack.Count > 0)
                {
                    result = valuesStack[^1];
                    return true;
                }

                return false;
            }
        }
        extension(IdentifierExpressionNode identifierExpression)
        {
            /// <summary>
            /// Try to get local member of method or function (parameter, local variable)
            /// </summary>
            /// <param name="context">Variable scope</param>
            /// <param name="result">Result of searching</param>
            /// <returns>Is local member found</returns>
            public bool TryGetLocalMember(DSharpCompilerContext context, [NotNullWhen(true)] out IDSharpParameterInfo? result)
            {
                var identifier = identifierExpression.GetName(false);
                return context.TryResolveVariable(identifier, out result);
            }
            /// <summary>
            /// Try to find expression in parents that declares same identifier to current expression
            /// </summary>
            /// <param name="result">Expression that declares current identifier</param>
            /// <returns>Is declaration expression was found</returns>
            public bool TryFindIdentifierDeclaration([NotNullWhen(true)] out ExpressionNode? result)
            {
                var parent = identifierExpression.Parent;
                var identifier = identifierExpression.Name;
                bool isRoot = true;

                bool TryFindOut(CallExpressionNode callExpression, [NotNullWhen(true)] out OutExpressionNode? result)
                {
                    result = callExpression.Arguments.FirstOrDefault(a => a is OutExpressionNode outExpression &&
                                                                          outExpression.Identifier?.Name == identifier) as OutExpressionNode;
                    return result != null;
                }
                bool TryFindInBinary(BinaryExpressionNode binaryExpression, bool skipRight, [NotNullWhen(true)] out ExpressionNode? result)
                {
                    bool TryFindInSide(ExpressionNode? expression, [NotNullWhen(true)] out ExpressionNode? result)
                    {
                        if (expression == null)
                        {
                            result = null;
                            return false;
                        }
                        if (expression is ParenContainedExpressionNode parenContained)
                        {
                            expression = parenContained.GetContent();
                        }
                        if (expression is CallExpressionNode callExpression)
                        {
                            if (TryFindOut(callExpression, out var callOut))
                            {
                                result = callOut;
                                return true;
                            }
                        }
                        else if (expression is IsTypeExpressionNode isExpression)
                        {
                            if (isExpression.DestinationIdentifier?.Name == identifier)
                            {
                                result = isExpression;
                                return true;
                            }
                        }
                        else if (expression is BinaryExpressionNode binaryExpression)
                        {
                            return TryFindInBinary(binaryExpression, false, out result);
                        }

                        result = null;
                        return false;
                    }

                    if (TryFindInSide(binaryExpression.Left, out result) ||
                        !skipRight && TryFindInSide(binaryExpression.Right, out result))
                    {
                        return true;
                    }

                    return false;
                }

                while (parent != null && parent is not StatementNode)
                {
                    if (!isRoot && parent is CallExpressionNode callExpression && TryFindOut(callExpression, out var outResult))
                    {
                        result = outResult;
                        return true;
                    }
                    else if (parent is BinaryExpressionNode binaryExpression &&
                             TryFindInBinary(binaryExpression, isRoot, out result))
                    {
                        return true;
                    }

                    isRoot = false;
                    parent = parent.Parent;
                }

                result = null;
                return false;
            }
        }
        extension(NameOfExpressionNode nameofExpression)
        {
            /// <summary>
            /// Get value of nameof expression
            /// </summary>
            /// <param name="member">Method that contains this expression</param>
            /// <param name="context">Compiler context</param>
            /// <returns>Resolved name of expression</returns>
            /// <exception cref="ArgumentException">Invalid expression</exception>
            /// <exception cref="InvalidOperationException">Unable to resolve name of expression</exception>
            public string GetValue(IDSharpMemberInfo member, DSharpCompilerContext context)
            {
                if (nameofExpression.Value == null)
                {
                    throw new ArgumentException($"Invalid expression: {nameofExpression}", nameof(nameofExpression));
                }
                if (member is DSharpMethodBuilder method &&
                    nameofExpression.Value is IdentifierExpressionNode identifier)
                {
                    var parameter = method.Parameters.FirstOrDefault(p => p.Name == identifier.Name);

                    if (parameter != null)
                    {
                        return parameter.Name ?? string.Empty;
                    }

                    var code = method.GetBytecodeBuilder();
                    parameter = code.LocalVariables.FirstOrDefault(p => p.Name == identifier.Name);

                    if (parameter != null)
                    {
                        return parameter.Name ?? string.Empty;
                    }
                }
                try
                {
                    if (context.TryResolveMember(nameofExpression.Value, out var searchMemberResult))
                    {
                        return searchMemberResult.MemberInfo.Name;
                    }
                }
                catch
                {
                }
                if (context.TryResolveType(nameofExpression.Value, out _, out var name))
                {
                    return name;
                }

                throw new InvalidOperationException($"Unable to resolve name of expression: {nameofExpression.Value}");
            }
        }
        extension(DSharpLiteralValue literal)
        {
            public bool TryCastTo(IDSharpType numberType, out DSharpLiteralValue result)
            {
                if (DSharpBuildInTypes.TryGetType(numberType.Assembly, literal.Type.ToToken(), out var type) &&
                    numberType == type)
                {
                    result = literal;
                    return true;
                }
                if (!literal.IsNumber || !DSharpBuildInTypes.TryGetInfo(numberType, out var requiredInfo) ||
                    !requiredInfo.IsNumber() || !DSharpBuildInTypes.TryGetTypeInfo(literal.Type, out var currentInfo) ||
                    (currentInfo.IsPointFloating() && !requiredInfo.IsPointFloating()) ||
                    requiredInfo.MinMax == null)
                {
                    result = DSharpLiteralValue.Null;
                    return false;
                }
                if (currentInfo == requiredInfo)
                {
                    result = literal;
                    return true;
                }

                double currentNumber = literal.AsNumber<double>();
                var requiredMinMax = requiredInfo.MinMax.Value;

                if (requiredMinMax.Min > currentNumber ||
                    currentNumber > requiredMinMax.Max)
                {
                    result = DSharpLiteralValue.Null;
                    return false;
                }

                result = DSharpLiteralValue.FromObject(Convert.ChangeType(currentNumber, requiredMinMax.Type));
                return true;
            }
        }
        extension(MemberAccessExpressionNode memberAccessExpression)
        {
            /// <summary>
            /// Check member access expression on any not null access (?.)
            /// </summary>
            /// <returns>Is any not null access existed</returns>
            public bool HasAnyNotNullAccess()
            {
                ExpressionNode? member = memberAccessExpression;

                while (member is MemberAccessExpressionNode memberExpression)
                {
                    if (memberAccessExpression.AccessMode == DSharpMemberAccessMode.NotNullReference)
                    {
                        return true;
                    }

                    member = memberExpression.Member;
                }

                return false;
            }
        }
        extension<T>(T obj)
        {
            /// <summary>
            /// Enumerate single object
            /// </summary>
            /// <returns>Enumeration of object</returns>
            public IEnumerable<T> Enumerate()
            {
                yield return obj;
            }
        }
        extension(TypeInfoNode typeInfo)
        {
            /// <summary>
            /// Resolve type that represents by current type information node
            /// </summary>
            /// <param name="assembly">Assembly for searching type</param>
            /// <param name="context">Context that should contain type</param>
            /// <returns></returns>
            public IDSharpType Resolve(DSharpAssemblyBuilder assembly, DSharpCompilerContext context)
            {
                try
                {
                    return (IDSharpType)assembly.GetType(context.ResolveType(typeInfo));
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException("Unable to resolve type", typeInfo, error);
                }
            }
        }
    }
}
