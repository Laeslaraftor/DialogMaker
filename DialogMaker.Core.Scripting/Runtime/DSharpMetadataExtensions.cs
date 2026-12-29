using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime.Executor;
using DialogMaker.Core.Scripting.Runtime.Generics;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime
{
    public static class DSharpMetadataExtensions
    {
        extension(IDSharpType[] types)
        {
            /// <summary>
            /// Check is current types can assign to destination types.
            /// Arrays should be same size
            /// </summary>
            /// <param name="destination">Destination types</param>
            /// <returns>Is current types can assign to destination types</returns>
            public bool IsAssignableTo(IDSharpType[] destination)
            {
                if (types.Length != destination.Length)
                {
                    return false;
                }

                for (int i = 0; i < destination.Length; i++)
                {
                    if (!types[i].IsAssignableTo(destination[i]))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
        extension(IEnumerable<IDSharpType> types)
        {
            /// <summary>
            /// Check is current types can assign to destination types.
            /// Types amount should me same
            /// </summary>
            /// <param name="destination">Destination types</param>
            /// <returns>Is current types can assign to destination types</returns>
            public bool IsAssignableTo(IEnumerable<IDSharpType> destination)
            {
                return types.ToArray().IsAssignableTo([.. destination]);
            }
        }
        extension(IDSharpType type)
        {
            /// <summary>
            /// Type full name that includes namespace and generic types and parameters
            /// </summary>
            public string FullName
            {
                get
                {
                    string result = type.Name;

                    if (type.GenericParameters.Count > 0)
                    {
                        result += '<';
                        bool isFirst = true;

                        foreach (var genericParameterType in type.GenericParameters)
                        {
                            if (!isFirst)
                            {
                                result += ", ";
                            }

                            result += genericParameterType.FullName;
                            isFirst = false;
                        }

                        result += '>';
                    }
                    else if (type.GenericTypes.Count > 0)
                    {
                        result += "`" + type.GenericTypes.Count;
                    }
                    if (type.DeclaringType != null)
                    {
                        result = $"{type.DeclaringType.FullName}.{result}";
                    }
                    else if (type.Namespace != null)
                    {
                        result = $"{type.Namespace}.{result}";
                    }

                    return result;
                }
            }

            /// <summary>
            /// Get typem members enumeration by it's token type
            /// </summary>
            /// <param name="tokenType">Token type with which need to get members enumeration</param>
            /// <returns>Enumeration of members with specified token type</returns>
            /// <exception cref="ArgumentException">Invalid token type</exception>
            public IEnumerable<IDSharpMemberInfo> this[DSharpMetadataTokenType tokenType]
            {
                get => tokenType switch
                {
                    DSharpMetadataTokenType.TypeDefinition => type.ChildrenTypes,
                    DSharpMetadataTokenType.Field => type.Fields,
                    DSharpMetadataTokenType.Method => type.Methods.Union(type.Constructors),
                    DSharpMetadataTokenType.Property => type.Properties,
                    DSharpMetadataTokenType.Indexer => type.Indexers,
                    DSharpMetadataTokenType.Operator => type.Operators.Union(type.CastOperators),
                    DSharpMetadataTokenType.Event => type.Events,
                    _ => throw new ArgumentException($"Invalid token type \"{tokenType}\"", nameof(tokenType))
                };
            }

            /// <summary>
            /// Get all fields in current type
            /// </summary>
            /// <returns>Array of all fields that contains in current type</returns>
            public IDSharpFieldInfo[] GetFields(Predicate<IDSharpFieldInfo> predicate) => [.. type.Fields.Where(m => predicate(m))];
            /// <summary>
            /// Get all properties in current type
            /// </summary>
            /// <returns>Array of all properties that contains in current type</returns>
            public IDSharpPropertyInfo[] GetProperties(Predicate<IDSharpPropertyInfo> predicate) => [.. type.Properties.Where(m => predicate(m))];
            /// <summary>
            /// Get all events in current type
            /// </summary>
            /// <returns>Array of all events that contains in current type</returns>
            public IDSharpEventInfo[] GetEvents(Predicate<IDSharpEventInfo> predicate) => [.. type.Events.Where(m => predicate(m))];
            /// <summary>
            /// Get all methods in current type
            /// </summary>
            /// <returns>Array of all methods that contains in current type</returns>
            public IDSharpMethodInfo[] GetMethods(Predicate<IDSharpMethodInfo> predicate) => [.. type.Methods.Where(m => predicate(m))];
            /// <summary>
            /// Get all constructors in current type
            /// </summary>
            /// <returns>Array of all constructors that contains in current type</returns>
            public IDSharpMethodInfo[] GetConstructors(Predicate<IDSharpMethodInfo> predicate) => [.. type.Constructors.Where(m => predicate(m))];
            /// <summary>
            /// Get all indexers in current type
            /// </summary>
            /// <returns>Array of all indexers that contains in current type</returns>
            public IDSharpIndexerInfo[] GetIndexers(Predicate<IDSharpIndexerInfo> predicate) => [.. type.Indexers.Where(m => predicate(m))];
            /// <summary>
            /// Get all custom binary operators for specified operator
            /// </summary>
            /// <param name="binaryOperator">Binary operator</param>
            /// <returns>Array of custom binary operators</returns>
            public IDSharpOperatorInfo[] GetOperators(DSharpBinaryOperator binaryOperator)
            {
                return [.. type.Operators.Where(o => o.BinaryOperator == binaryOperator)];
            }
            /// <summary>
            /// Get all custom unary operators for specified operator
            /// </summary>
            /// <param name="unaryOperator">Unary operator</param>
            /// <returns>Array of custom unary operators</returns>
            public IDSharpOperatorInfo[] GetOperators(DSharpUnaryOperator unaryOperator)
            {
                return [.. type.Operators.Where(o => o.UnaryOperator == unaryOperator)];
            }
            /// <summary>
            /// Get enumeration of all callables that contains current type
            /// </summary>
            /// <returns>Enumeration of callables</returns>
            public IEnumerable<IDSharpCallableMember> GetCallables() => type.Methods
                                                                            .Cast<IDSharpCallableMember>()
                                                                            .Union(type.Constructors)
                                                                            .Union(type.Operators)
                                                                            .Union(type.Indexers);

            /// <summary>
            /// Check name existence in current type includes declaring types
            /// </summary>
            /// <param name="name">Name to check</param>
            /// <returns>Is name exists in current type</returns>
            public bool IsNameExists(string name)
            {
                IDSharpType? declaringType = type;

                bool ExistsIsBaseTypes(IDSharpType type)
                {
                    foreach (var baseType in type.BaseTypes.Where(t => t.ObjectType == DSharpObjectType.Class))
                    {
                        if (Exists(baseType) ||
                            ExistsIsBaseTypes(baseType))
                        {
                            return true;
                        }
                    }

                    return false;
                }
                bool Exists(IDSharpType type)
                {
                    return type.GenericTypes.Any(t => t.Name == name) ||
                           type.ChildrenTypes.Any(t => t.Name == name) ||
                           type.Fields.Any(f => f.Name == name) ||
                           type.Properties.Any(p => p.Name == name) ||
                           type.Events.Any(p => p.Name == name) ||
                           type.Methods.Any(m => m.Name == name);
                }

                do
                {
                    if (Exists(declaringType) ||
                        ExistsIsBaseTypes(declaringType))
                    {
                        return true;
                    }

                    declaringType = type.DeclaringType;
                }
                while (declaringType != null);

                return false;
            }
            public IDSharpFieldInfo? GetFieldOrDefault(string name)
            {
                return type.GetMemberOrDefault(t => t.Fields, name);
            }
            public IDSharpFieldInfo GetField(string name)
            {
                return type.GetFieldOrDefault(name) ?? throw new ArgumentException($"Unable to find field {name} at {type}");
            }
            public IDSharpPropertyInfo? GetPropertyOrDefault(string name)
            {
                return type.GetMemberOrDefault(t => t.Properties, name);
            }
            public IDSharpPropertyInfo GetProperty(string name)
            {
                return type.GetPropertyOrDefault(name) ?? throw new ArgumentException($"Unable to find property {name} at {type}");
            }
            public IDSharpEventInfo? GetEventOrDefault(string name)
            {
                return type.GetMemberOrDefault(t => t.Events, name);
            }
            public IDSharpEventInfo GetEvent(string name)
            {
                return type.GetEventOrDefault(name) ?? throw new ArgumentException($"Unable to find event {name} at {type}");
            }
            public IDSharpIndexerInfo? GetIndexerOrDefault(params IEnumerable<IDSharpType> parametersType)
            {
                int paramsCount = parametersType.Count();

                return type.GetMemberOrDefault(t => t.Indexers, indexer =>
                {
                    var parameters = indexer.Parameters;

                    if (parameters.Count != paramsCount)
                    {
                        return false;
                    }

                    int i = 0;

                    foreach (var type in parametersType)
                    {
                        if (type != parameters[i].Type)
                        {
                            return false;
                        }

                        i++;
                    }

                    return true;
                });
            }
            public IDSharpIndexerInfo? GetIndexerOrDefault(params IEnumerable<IDSharpParameterInfo> parameters)
            {
                return type.GetMemberOrDefault(t => t.Indexers, i => i.Parameters.SequenceEqual(parameters, IDSharpParameterInfo.Comparer.Instance));
            }
            public IDSharpIndexerInfo GetIndexer(params IEnumerable<IDSharpType> parametersType)
            {
                return type.GetIndexerOrDefault(parametersType)
                    ?? throw new ArgumentException($"Unable to find indexer with {parametersType.Count()} parameters at {type}");
            }
            public IDSharpIndexerInfo GetIndexer(params IEnumerable<IDSharpParameterInfo> parameters)
            {
                return type.GetIndexerOrDefault(parameters)
                    ?? throw new ArgumentException($"Unable to find indexer with {parameters.Count()} parameters at {type}");
            }
            public IDSharpMethodInfo? GetMethodOrDefault(string name)
            {
                return type.GetMemberOrDefault(t => t.Methods, name);
            }
            public IDSharpMethodInfo GetMethod(string name)
            {
                return type.GetMethodOrDefault(name) ?? throw new ArgumentException($"Unable to find method {name} at {type}");
            }
            public T? GetMemberOrDefault<T>(Func<IDSharpType, IEnumerable<T>> selector, string name)
                where T : IDSharpMemberInfo
            {
                return type.GetMemberOrDefault(selector, m => m.Name == name);
            }
            public T? GetMemberOrDefault<T>(Func<IDSharpType, IEnumerable<T>> selector, Predicate<T> predicate)
                where T : IDSharpMemberInfo
            {
                T? Find(IDSharpType type)
                {
                    return selector(type).FirstOrDefault(m => predicate(m));
                }
                T? FindInBaseTypes(IDSharpType type)
                {
                    foreach (var baseType in type.BaseTypes)
                    {
                        var member = Find(baseType);
                        member ??= FindInBaseTypes(baseType);

                        if (member != null)
                        {
                            return member;
                        }
                    }

                    return default;
                }

                var result = Find(type);
                result ??= FindInBaseTypes(type);

                if (result == null && type.Assembly.ObjectType != type)
                {
                    result = type.Assembly.ObjectType.GetMemberOrDefault(selector, predicate);
                }

                return result;
            }

            /// <summary>
            /// Check is current type available to assign variable with destination type
            /// </summary>
            /// <param name="destination">Destination type</param>
            /// <param name="strict">Use strict check</param>
            /// <returns>Is type assignable to destination type</returns>
            public bool IsAssignableTo(IDSharpType destination, bool strict = true)
            {
                var canCast = type.CanCastTo(destination);

                if (strict)
                {
                    return canCast == DSharpCastAvailability.Implicit;
                }

                return canCast != DSharpCastAvailability.No;
            }
            /// <summary>
            /// Check is type can be null
            /// </summary>
            /// <returns>Is type can be null</returns>
            public bool CanBeNull()
            {
                if (type.IsGeneric && type.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.NotNull) ||
                                      type.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.Struct))
                {
                    return false;
                }

                return !type.IsValueType();
            }
            /// <summary>
            /// Check is current type can be casted to destination type
            /// </summary>
            /// <param name="destination">Cast destination type</param>
            /// <returns>Is current type can be casted to destination type</returns>
            public DSharpCastAvailability CanCastTo(IDSharpType destination)
            {
                return type.CanCastTo(destination, out _);
            }
            /// <summary>
            /// Check is current type can be casted to destination type.
            /// If cast requires custom operator and it was found it will be provided and returned <c>true</c>.
            /// If cast requires custom operator and it was NOT found will be returned <c>false</c>
            /// Also some build in types can be casted without any operators
            /// </summary>
            /// <param name="destination">Cast destination type</param>
            /// <param name="castOperator">Custom operator that allows to cast types</param>
            /// <returns>Types cast availability</returns>
            public DSharpCastAvailability CanCastTo(IDSharpType destination, out IDSharpOperatorInfo? castOperator)
            {
                bool ContainsInBaseType(IDSharpType currentType)
                {
                    foreach (var baseType in currentType.BaseTypes)
                    {
                        if (baseType == destination ||
                            baseType.GenericTemplate == destination ||
                            baseType == destination.GenericTemplate ||
                            (baseType.GenericTemplate != null && baseType.GenericTemplate == destination.GenericTemplate) ||
                            ContainsInBaseType(baseType))
                        {
                            return true;
                        }
                    }

                    return false;
                }

                if (type == null)
                {
                    castOperator = null;
                    return destination.CanBeNull() ? DSharpCastAvailability.Implicit : DSharpCastAvailability.No;
                }
                if (type == destination)
                {
                    castOperator = null;
                    return DSharpCastAvailability.Implicit;
                }
                if (destination.IsGeneric)
                {
                    castOperator = null;

                    if (type.IsGeneric)
                    {
                        if (type.GenericAttributes != destination.GenericAttributes)
                        {
                            return DSharpCastAvailability.No;
                        }
                    }
                    else
                    {
                        if (destination.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.EmptyConstructor) &&
                            type.GetConstructors(m => m.Access == DSharpAccessModifier.Public &&
                                                      m.Parameters.Count == 0).Length == 0)
                        {
                            return DSharpCastAvailability.No;
                        }
                        if (destination.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.Struct) &&
                            type.ObjectType != DSharpObjectType.Struct &&
                            type.ObjectType != DSharpObjectType.Enum)
                        {
                            return DSharpCastAvailability.No;
                        }
                    }

                    return DSharpCastAvailability.Implicit;
                }
                if (type == destination ||
                    destination == type.Assembly.ObjectType)
                {
                    castOperator = null;
                    return DSharpCastAvailability.Implicit;
                }
                if (type == type.Assembly.ObjectType)
                {
                    castOperator = null;
                    return DSharpCastAvailability.Explicit;
                }
                if (type.ObjectType == DSharpObjectType.Delegate &&
                    destination.ObjectType == DSharpObjectType.Delegate)
                {
                    castOperator = null;
                    var sourceDelegate = DSharpCustomDelegateType.Create(type);
                    var destinationDelegate = DSharpCustomDelegateType.Create(destination);
                    var sourceInvoke = sourceDelegate.InvokeMethod;
                    var destinationInvoke = destinationDelegate.InvokeMethod;

                    if (sourceInvoke.Parameters.Count != destinationInvoke.Parameters.Count ||
                        sourceInvoke.ReturnType == null && destinationInvoke.ReturnType != null ||
                        sourceInvoke.ReturnType != null && destinationInvoke.ReturnType == null ||
                        sourceInvoke.ReturnType != null && destinationInvoke.ReturnType != null &&
                        !sourceInvoke.ReturnType.IsAssignableTo(destinationInvoke.ReturnType))
                    {
                        return DSharpCastAvailability.No;
                    }

                    var sourceParameters = sourceInvoke.Parameters;
                    var destinationParameters = destinationInvoke.Parameters;

                    for (int i = 0; i < sourceParameters.Count; i++)
                    {
                        var sourceParameter = sourceParameters[i];
                        var destinationParameter = destinationParameters[i];

                        if ((sourceParameter.Mode != destinationParameter.Mode &&
                            sourceParameter.Mode != DSharpMethodParameterMode.This &&
                            sourceParameter.Mode != DSharpMethodParameterMode.Default &&
                            destinationParameter.Mode != DSharpMethodParameterMode.This &&
                            destinationParameter.Mode != DSharpMethodParameterMode.Default) ||
                            !sourceParameter.Type.IsAssignableTo(destinationParameter.Type))
                        {
                            return DSharpCastAvailability.No;
                        }
                    }

                    return DSharpCastAvailability.Implicit;
                }

                var typeGenericTemplateFullName = type.GenericTemplate?.FullName;
                var destinationGenericTemplateFullName = destination.GenericTemplate?.FullName;

                if (typeGenericTemplateFullName == DSharpBuildInTypes.Extra.TypedPointer &&
                    destinationGenericTemplateFullName == DSharpBuildInTypes.Extra.TypedPointer)
                {
                    castOperator = null;
                    return DSharpCastAvailability.Explicit;
                }

                if (type.GenericTemplate != null && type.GenericTemplate == destination.GenericTemplate)
                {
                    var typeGenerics = type.GenericParameters;
                    var destinationGenerics = destination.GenericParameters;

                    if (typeGenerics.Count == 0)
                    {
                        typeGenerics = type.GenericTypes;
                    }
                    if (destinationGenerics.Count == 0)
                    {
                        destinationGenerics = destination.GenericTypes;
                    }

                    bool canCast = true;

                    for (int i = 0; i < typeGenerics.Count; i++)
                    {
                        if (!typeGenerics[i].IsAssignableTo(destinationGenerics[i]))
                        {
                            canCast = false;
                            break;
                        }
                    }

                    if (canCast)
                    {
                        castOperator = null;
                        return DSharpCastAvailability.Implicit;
                    }
                }

                foreach (var @operator in type.CastOperators.Union(destination.CastOperators))
                {
                    if (@operator.ReturnType != destination)
                    {
                        continue;
                    }

                    var parameters = @operator.Parameters;

                    if (parameters.Count == 1 && parameters[0].Type == type)
                    {
                        castOperator = @operator;

                        if (@operator.Type == DSharpOperatorType.Implicit)
                        {
                            return DSharpCastAvailability.Implicit;
                        }

                        return DSharpCastAvailability.Explicit;
                    }
                }

                castOperator = null;

                if (DSharpBuildInTypes.TryGetInfo(type, out var targetTypeInfo) &&
                    DSharpBuildInTypes.TryGetInfo(destination, out var destinationTypeInfo))
                {
                    return DSharpBuildInTypes.CanCast(targetTypeInfo, destinationTypeInfo);
                }

                if (ContainsInBaseType(type) ||
                    (type.GenericTemplate != null && ContainsInBaseType(type.GenericTemplate)))
                {
                    return DSharpCastAvailability.Implicit;
                }

                return DSharpCastAvailability.No;
            }
            /// <summary>
            /// Check current and destination type can perform specified binary operator
            /// </summary>
            /// <param name="destination">Type to perform binary operation</param>
            /// <param name="operator">Binary operator</param>
            /// <returns>Is operation can be performed</returns>
            public bool CanPerformBinaryOperation(IDSharpType destination, DSharpBinaryOperator @operator)
            {
                return type.CanPerformBinaryOperation(destination, @operator, out _);
            }
            /// <summary>
            /// Check current and destination type can perform specified binary operator.
            /// If operation requires custom operator and it was found it will be provided and returned <c>true</c>.
            /// If operation requires custom operator and it was NOT found will be returned <c>false</c>
            /// Also some build in types can be perform some binary operations without any custom operators
            /// </summary>
            /// <param name="destination">Type to perform binary operation</param>
            /// <param name="operator">Binary operator</param>
            /// <param name="binaryOperator">Custom operator that was found to perform operation</param>
            /// <returns>Is operation can be performed</returns>
            public bool CanPerformBinaryOperation(IDSharpType destination, DSharpBinaryOperator @operator, out IDSharpOperatorInfo? binaryOperator)
            {
                binaryOperator = null;

                if (DSharpBuildInTypes.TryGetInfo(type, out var leftTypeInfo) &&
                    DSharpBuildInTypes.TryGetInfo(destination, out var rightTypeInfo) &&
                    leftTypeInfo.Size > 0 && rightTypeInfo.Size > 0)
                {
                    return true;
                }

                var customOperators = type.GetOperators(@operator).Union(destination.GetOperators(@operator));

                foreach (var customOperator in customOperators)
                {
                    var parameters = customOperator.Parameters;

                    if (parameters.Count == 2 &&
                        type.IsAssignableTo(parameters[0].Type) &&
                        destination.IsAssignableTo(parameters[1].Type))
                    {
                        binaryOperator = customOperator;
                        return true;
                    }
                }

                return @operator == DSharpBinaryOperator.LogicalEquals ||
                       @operator == DSharpBinaryOperator.LogicalNotEquals;
            }
            /// <summary>
            /// Check current type can perform specified unary operator.
            /// If operation requires custom operator and it was found it will be provided and returned <c>true</c>.
            /// If operation requires custom operator and it was NOT found will be returned <c>false</c>
            /// Also some build in types can be perform some binary operations without any custom operators
            /// </summary>
            /// <param name="destination">Type to perform unary operation</param>
            /// <param name="operator">Unary operator</param>
            /// <param name="unaryOperator">Custom operator that was found to perform operation</param>
            /// <param name="outputType">Type of object that will be returned by specified unary operation</param>
            /// <returns>Is operation can be performed</returns>
            public bool CanPerformUnaryOperation(DSharpUnaryOperator @operator, out IDSharpOperatorInfo? unaryOperator, [NotNullWhen(true)] out IDSharpType? outputType)
            {
                unaryOperator = null;

                if (@operator == DSharpUnaryOperator.Dereference)
                {
                    if (unaryOperator != null)
                    {
                        outputType = unaryOperator.ReturnType;
                        return true;
                    }
                    if (type.GenericTemplate == type.Assembly.GetType(DSharpBuildInTypes.Extra.TypedPointer))
                    {
                        outputType = type.GenericParameters[0];
                        return true;
                    }

                    outputType = null;

                    return false;
                }
                else if (@operator == DSharpUnaryOperator.AddressOf)
                {
                    if (unaryOperator != null)
                    {
                        outputType = unaryOperator.ReturnType;
                    }
                    else
                    {
                        string fullName = DSharpBuildInTypes.Extra.Pointer.FullName + $"<{type}>";

                        if (!type.Assembly.TryGetType(fullName, out outputType))
                        {
                            if (type.Assembly is not DSharpAssemblyBuilder assemblyBuilder)
                            {
                                throw new InvalidOperationException($"Can not create pointer type");
                            }

                            outputType = assemblyBuilder.CreatePointer(type);
                        }
                    }

                    return true;
                }
                if (DSharpBuildInTypes.TryGetInfo(type, out var typeInfo) &&
                    (@operator == DSharpUnaryOperator.Not && typeInfo == DSharpBuildInTypes.Boolean ||
                    @operator != DSharpUnaryOperator.Not && typeInfo.IsNumber()))
                {
                    outputType = type.Assembly.GetType(typeInfo.FullName);
                    return true;
                }

                var customOperators = type.GetOperators(@operator);

                foreach (var customOperator in customOperators)
                {
                    var parameters = customOperator.Parameters;

                    if (parameters.Count == 1 &&
                        parameters[0].Type == type)
                    {
                        unaryOperator = customOperator;
                        outputType = customOperator.ReturnType;
                        return true;
                    }
                }

                outputType = null;
                return false;
            }

            /// <summary>
            /// Get nearest common type between two types.
            /// If types equals then it returns current type.
            /// If any type is inherited by other then returns base type.
            /// If types have same base types then returns first common inherited type.
            /// Otherwise it returns <c>System.Object</c> type
            /// </summary>
            /// <param name="other">Type for finding nearest common type</param>
            /// <returns>Nearest common type</returns>
            public IDSharpType GetNearestCommonType(IDSharpType other)
            {
                if (type == other)
                {
                    return type;
                }
                if (other.ContainsBaseType(type))
                {
                    return type;
                }
                else if (type.ContainsBaseType(other))
                {
                    return other;
                }

                var sameBaseTypes = type.GetSameBaseTypes(other);

                if (sameBaseTypes.Count > 0)
                {
                    var objectType = sameBaseTypes.FirstOrDefault(t => t.ObjectType == DSharpObjectType.Class ||
                                                                       t.ObjectType == DSharpObjectType.Struct);

                    if (objectType != null)
                    {
                        return objectType;
                    }

                    return sameBaseTypes.First(t => t.ObjectType == DSharpObjectType.Interface);
                }

                return type.Assembly.ObjectType;
            }
            /// <summary>
            /// Get same base types with specified type
            /// </summary>
            /// <param name="other">Type to find same base types</param>
            /// <returns>List of all same base types</returns>
            public List<IDSharpType> GetSameBaseTypes(IDSharpType other)
            {
                var currentBaseTypes = type.GetAllBaseTypes();
                var otherBaseTypes = other.GetAllBaseTypes();
                List<IDSharpType> result = [];

                foreach (var currentBaseType in currentBaseTypes)
                {
                    if (otherBaseTypes.Contains(currentBaseType))
                    {
                        result.Add(currentBaseType);
                    }
                }

                return result;
            }
            /// <summary>
            /// Get all inherited types
            /// </summary>
            /// <returns>List of all inherited types</returns>
            public List<IDSharpType> GetAllBaseTypes()
            {
                List<IDSharpType> result = [];

                foreach (var baseType in type.BaseTypes)
                {
                    var baseBaseTypes = baseType.BaseTypes;
                    result.AddRange(baseBaseTypes);
                    result.Add(baseType);
                }

                return result;
            }
            /// <summary>
            /// Check specified type on containing to base types of current type
            /// </summary>
            /// <param name="baseType">Type to check on containing</param>
            /// <returns>Is specified type contains in current type</returns>
            public bool ContainsBaseType(IDSharpType baseType)
            {
                foreach (var bType in type.BaseTypes)
                {
                    if (bType == baseType || bType.ContainsBaseType(baseType))
                    {
                        return true;
                    }
                }

                return false;
            }
            /// <summary>
            /// Check member on containing in current type
            /// </summary>
            /// <param name="memberInfo">Member that need to check</param>
            /// <returns>Is specified member contains in current type</returns>
            public bool ContainsMember(IDSharpMemberInfo memberInfo)
            {
                return type.GetAllMembers().Contains(memberInfo);
            }
            /// <summary>
            /// Can specified type replace current generic type
            /// </summary>
            /// <param name="normalType">Type to check on ability to replace</param>
            /// <returns>Is replace available</returns>
            /// <exception cref="ArgumentException">Current type must be a generic type</exception>
            public bool CanReplaceGenericType(IDSharpType normalType)
            {
                if (!type.IsGeneric)
                {
                    throw new ArgumentException($"Current type must be a generic type: {type}");
                }
                if (normalType.IsGeneric && type.GenericAttributes != normalType.GenericAttributes)
                {
                    foreach (var flag in DSharpGenericTypeAttributesHelper.Values)
                    {
                        if (flag == DSharpGenericTypeAttributes.None)
                        {
                            continue;
                        }

                        if (type.GenericAttributes.HasFlag(flag) &&
                            !normalType.GenericAttributes.HasFlag(flag))
                        {
                            return false;
                        }
                    }
                }
                else if (!normalType.IsGeneric &&
                         type.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.Struct) &&
                         normalType.ObjectType != DSharpObjectType.Struct &&
                         normalType.ObjectType != DSharpObjectType.Enum)
                {
                    return false;
                }

                if (!normalType.IsGeneric && type.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.EmptyConstructor))
                {
                    var constructors = normalType.Constructors;

                    if (constructors.Count > 0 &&
                        !constructors.Any(c => c.Parameters.Count == 0))
                    {
                        return false;
                    }
                }

                foreach (var genericBaseType in type.BaseTypes)
                {
                    if (genericBaseType != normalType &&
                        !normalType.ContainsBaseType(genericBaseType))
                    {
                        return false;
                    }
                }

                return true;
            }

            /// <summary>
            /// Check is type value type
            /// </summary>
            /// <returns>Is value type</returns>
            public bool IsValueType()
            {
                if (type.IsGeneric)
                {
                    return type.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.Struct);
                }

                return type.ObjectType == DSharpObjectType.Struct ||
                       type.ObjectType == DSharpObjectType.Enum;
            }

            /// <summary>
            /// Get size of object. It sums sizes of fields type
            /// </summary>
            /// <param name="instance">Calculate size for object instance, otherwise it will be size of static members</param>
            /// <param name="failOnDynamicSize">Fail when at least one member type have size that depends on execution platform</param>
            /// <returns>Size of object</returns>
            public int GetSize(bool instance, bool failOnDynamicSize)
            {
                static bool HasDynamicSize(IDSharpType type)
                {
                    var currentTypeFullName = type.FullName;

                    if (currentTypeFullName == DSharpBuildInTypes.IntPtr ||
                        currentTypeFullName == DSharpBuildInTypes.UIntPtr)
                    {
                        return true;
                    }

                    foreach (var field in type.Fields)
                    {
                        if (HasDynamicSize(field.FieldType))
                        {
                            return true;
                        }
                    }

                    return false;
                }

                if (failOnDynamicSize && HasDynamicSize(type))
                {
                    return -1;
                }

                var layout = DSharpTypeLayout.Create(type);

                return instance ? layout.InstanceSize : layout.StaticSize;
            }
            /// <summary>
            /// Get all interfaces that implements by current type
            /// </summary>
            /// <returns>All interfaces that implements by current type</returns>
            public IEnumerable<IDSharpType> GetInterfaces()
            {
                foreach (var baseType in type.BaseTypes.Where(t => t.ObjectType == DSharpObjectType.Interface))
                {
                    yield return baseType;

                    foreach (var interfaceBaseType in baseType.GetInterfaces())
                    {
                        yield return interfaceBaseType;
                    }
                }
            }
            /// <summary>
            /// Get all non static fields in current type
            /// </summary>
            /// <param name="instance">Is instance methods (non static)</param>
            /// <returns>All non static fields in current type</returns>
            public IEnumerable<IDSharpFieldInfo> GetAllFields(bool instance)
            {
                if (instance)
                {
                    foreach (var baseType in type.BaseTypes.Where(t => t.ObjectType == DSharpObjectType.Class))
                    {
                        foreach (var field in baseType.GetAllFields(true))
                        {
                            yield return field;
                        }
                    }
                }

                foreach (var field in type.Fields)
                {
                    if (field.IsStatic != instance)
                    {
                        yield return field;
                    }
                }
            }

            /// <summary>
            /// Try to find type that contains specified generic type or parameters
            /// </summary>
            /// <param name="generic">Generic type for searching type that contains it</param>
            /// <param name="result">Type that contains specified generic type or parameters</param>
            /// <param name="index">Index on which placed specified generic type or parameter</param>
            /// <returns>Is type with specified generic type or parameter was found</returns>
            public bool TryFindTypeWithGeneric(IDSharpType generic, [NotNullWhen(true)] out IDSharpType? result, out int index)
            {
                return type.TryFindTypeWithGeneric(generic, -1, true, out result, out _, out index);
            }
            /// <summary>
            /// Try to find type that contains specified generic type or parameters
            /// </summary>
            /// <param name="generic">Generic type for searching type that contains it</param>
            /// <param name="searchIndex">
            /// Index that should contains specified generic type.
            /// Set -1 for skipping this check.
            /// </param>
            /// <param name="checkPrecise">Check types equality (true) or assignability (false)</param>
            /// <param name="typeWithGeneric">Type that contains specified generic type or parameters</param>
            /// <param name="genericThatFound">
            /// Generic type or parameter that was found on specified index.
            /// It useless when searchIndex is -1
            /// </param>
            /// <param name="index">Index on which placed specified generic type or parameter</param>
            /// <returns>Is type with specified generic type or parameter was found</returns>
            public bool TryFindTypeWithGeneric(IDSharpType generic, int searchIndex, bool checkPrecise, [NotNullWhen(true)] out IDSharpType? typeWithGeneric, [NotNullWhen(true)] out IDSharpType? genericThatFound, out int index)
            {
                bool Contains(IDSharpType type, [NotNullWhen(true)] out IDSharpType? newGeneric, out int index)
                {
                    index = 0;
                    newGeneric = null;

                    foreach (var value in type.GenericTypes.Union(type.GenericParameters))
                    {
                        if (searchIndex == -1 ||
                            searchIndex != -1 && index == searchIndex)
                        {
                            if ((checkPrecise && value == generic) ||
                                (!checkPrecise && value.IsAssignableTo(generic)))
                            {
                                newGeneric = value;
                                return true;
                            }
                        }

                        index++;
                    }

                    return false;
                }
                (IDSharpType? Type, IDSharpType? Generic, int Index)? Search(IDSharpType type)
                {
                    if (Contains(type, out var newGeneric, out var index))
                    {
                        return (type, newGeneric, index);
                    }

                    foreach (var baseType in type.BaseTypes)
                    {
                        var result = Search(baseType);

                        if (result != null)
                        {
                            return result;
                        }
                    }

                    return null;
                }

                var searchResult = Search(type);

                if (searchResult != null)
                {
                    typeWithGeneric = searchResult.Value.Type;
                    genericThatFound = searchResult.Value.Generic;
                    index = searchResult.Value.Index;
                }
                else
                {
                    typeWithGeneric = null;
                    genericThatFound = null;
                    index = -1;
                }

                return typeWithGeneric != null;
            }

            /// <summary>
            /// Get dictionary of members that created based on <see cref="GenericTemplate"/>
            /// </summary>
            /// <returns>Dictionary of members that created based template</returns>
            public IReadOnlyDictionary<IDSharpMemberInfo, IDSharpMemberInfo> GetTemplatedMembers()
            {
                if (type is DSharpTypeBuilder typeBuilder && typeBuilder._templatedMembers != null)
                {
                    return typeBuilder._templatedMembers;
                }
                if (type.GenericTemplate == null)
                {
                    throw new InvalidOperationException($"Unable to get dictionary of members that created based on template because current type does not have template \"{type}\"");
                }

                Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> members = [];

                var properties = type.GenericTemplate.Properties;
                var fields = type.GenericTemplate.Fields;
                var methods = type.GenericTemplate.Methods;
                var constructors = type.GenericTemplate.Constructors;
                var @events = type.GenericTemplate.Events;
                var currentProperties = type.Properties;
                var currentFields = type.Fields;
                var currentMethods = type.Methods;
                var currentConstructors = type.Constructors;
                var currentEvents = type.Events;

                if (properties.Count != currentProperties.Count)
                {
                    throw new InvalidOperationException("Type must contains same properties that it's template");
                }
                if (events.Count != currentEvents.Count)
                {
                    throw new InvalidOperationException("Type must contains same events that it's template");
                }
                if (fields.Count != currentFields.Count)
                {
                    throw new InvalidOperationException("Type must contains same fields that it's template");
                }
                if (methods.Count != currentMethods.Count)
                {
                    throw new InvalidOperationException("Type must contains same methods that it's template");
                }
                if (constructors.Count != currentConstructors.Count)
                {
                    throw new InvalidOperationException("Type must contains same constructors that it's template");
                }

                void Copy<T>(IReadOnlyList<T> templateMembers, IReadOnlyList<T> newMembers)
                    where T : IDSharpMemberInfo
                {
                    for (int i = 0; i < templateMembers.Count; i++)
                    {
                        members.Add(templateMembers[i], newMembers[i]);
                    }
                }

                var declaringType = type;

                while (declaringType != null)
                {
                    if (declaringType.GenericTemplate != null)
                    {
                        var genericTypes = declaringType.GenericTemplate.GenericTypes;
                        var genericParameters = declaringType.GenericParameters;

                        for (int i = 0; i < genericTypes.Count; i++)
                        {
                            members.TryAdd(genericTypes[i], genericParameters[i]);
                        }
                    }

                    declaringType = declaringType.DeclaringType;
                }

                Copy(properties, currentProperties);
                Copy(events, currentEvents);
                Copy(fields, currentFields);
                Copy(methods, currentMethods);
                Copy(constructors, currentConstructors);

                return new ReadOnlyDictionary<IDSharpMemberInfo, IDSharpMemberInfo>(members);
            }
            /// <summary>
            /// Get dictionary of replaced generic types
            /// </summary>
            /// <returns>Replaced generic types</returns>
            /// <exception cref="InvalidOperationException">Unable to get dictionary of types that replaced by type parameters because current type does not have template</exception>
            public ReadOnlyDictionary<IDSharpType, IDSharpType> GetReplacedTypes()
            {
                if (type is DSharpTypeBuilder typeBuilder && typeBuilder._replacedTypes != null)
                {
                    return typeBuilder._replacedTypes;
                }
                if (type.GenericTemplate == null)
                {
                    throw new InvalidOperationException($"Unable to get dictionary of types that replaced by type parameters because current type does not have template \"{type}\"");
                }

                Dictionary<IDSharpType, IDSharpType> replacedTypes = [];
                var genericTypes = type.GenericTemplate.GenericTypes;
                var currentGenericParameters = type.GenericParameters;

                for (int i = 0; i < currentGenericParameters.Count; i++)
                {
                    replacedTypes.Add(genericTypes[i], currentGenericParameters[i]);
                }

                return new(replacedTypes);
            }

            /// <summary>
            /// Try to get finalizer include base types
            /// </summary>
            /// <param name="result">Finalizer that was found</param>
            /// <returns>Is finalizer was found successfully</returns>
            public bool TryGetInheritedFinalizer([NotNullWhen(true)] out IDSharpMethodInfo? result)
            {
                static IDSharpMethodInfo? FindInBaseType(IDSharpType type, bool skipFirstCheck)
                {
                    if (!skipFirstCheck)
                    {
                        if (type is DSharpTypeBuilder builder)
                        {
                            if (builder.Finalizer != null)
                            {
                                return builder.Finalizer;
                            }
                        }
                        else
                        {
                            var finalizer = type.GetMethodOrDefault(DSharpTypeBuilder.FinalizerName);

                            if (finalizer != null)
                            {
                                return finalizer;
                            }
                        }
                    }

                    foreach (var baseType in type.BaseTypes)
                    {
                        if (baseType.ObjectType == DSharpObjectType.Interface)
                        {
                            continue;
                        }

                        var finalizer = FindInBaseType(baseType, false);
                        return finalizer;
                    }

                    return null;
                }

                result = FindInBaseType(type, true);
                return result != null;
            }

            /// <summary>
            /// Check current attribute on availability to attach it to provided member
            /// </summary>
            /// <param name="attachMember">Member to which current attribute should be attached</param>
            /// <param name="countAsAlreadyAttached">
            /// Count current attribute type as already attached.
            /// Multiple attaching test will be perform with counting already attached attributes with same type
            /// </param>
            /// <returns><c>True</c> when current attribute can be attached to provided member, otherwise - <c>False</c></returns>
            public DSharpAttributeAttachAvailabilityResult AttributeCanBeAttachedTo(IDSharpMemberInfo attachMember, bool countAsAlreadyAttached = false)
            {
                if (type.ObjectType != DSharpObjectType.Attribute)
                {
                    return DSharpAttributeAttachAvailabilityResult.TypeIsNotAttribute;
                }

                var usageFlags = type.AttributeUsageFlags;
                var allAttributes = attachMember.GetAllAttributes();

                if (!usageFlags.HasFlag(DSharpAttributeUsageFlags.AllowMultiple))
                {
                    if (countAsAlreadyAttached)
                    {
                        if (allAttributes.Count(t => t.AttributeType == type) > 1)
                        {
                            return DSharpAttributeAttachAvailabilityResult.SuchAttributeAlreadyAttachedToMember;
                        }
                    }
                    else
                    {
                        if (allAttributes.Any(t => t.AttributeType == type))
                        {
                            return DSharpAttributeAttachAvailabilityResult.SuchAttributeAlreadyAttachedToMember;
                        }
                    }
                }
                if ((attachMember is IDSharpFieldInfo &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetField)) ||
                    (attachMember is IDSharpPropertyInfo &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetProperty)) ||
                    (attachMember is IDSharpEventInfo &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetEvent)) ||
                    (attachMember is IDSharpMethodInfo method &&
                    method.MethodType == DSharpMethodType.Default &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetMethod) &&
                    method.MethodType == DSharpMethodType.Constructor &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetConstructor)) ||
                    (attachMember is IDSharpType typeMember &&
                    typeMember.ObjectType == DSharpObjectType.Class &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetClass) &&
                    type.ObjectType == DSharpObjectType.Struct &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetStruct) &&
                    type.ObjectType == DSharpObjectType.Interface &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetInterface) &&
                    type.ObjectType == DSharpObjectType.Delegate &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetDelegate) &&
                    type.ObjectType == DSharpObjectType.Enum &&
                    !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetEnum) &&
                    type.IsGeneric && !usageFlags.HasFlag(DSharpAttributeUsageFlags.TargetGenericParameter)))
                {
                    return DSharpAttributeAttachAvailabilityResult.AttributeIsNotTargetsToMember;
                }

                return DSharpAttributeAttachAvailabilityResult.CanAttach;
            }
        }
        extension(IEnumerable<IDSharpType> types)
        {
            /// <summary>
            /// Get nearest common type between all types in sequence
            /// </summary>
            /// <returns>Nearest common type</returns>
            /// <exception cref="ArgumentException">Sequence is empty</exception>
            public IDSharpType GetNearestCommonType()
            {
                List<IDSharpType> buffer = [];
                IDSharpType? previousType = null;

                foreach (var type in types)
                {
                    if (previousType == null)
                    {
                        previousType = type;
                        continue;
                    }

                    var nearestCommonType = type.GetNearestCommonType(previousType);
                    buffer.Add(nearestCommonType);
                    previousType = null;
                }

                if (previousType != null)
                {
                    buffer.Add(previousType);
                }
                if (buffer.Count == 0)
                {
                    throw new ArgumentException("Sequence is empty", nameof(types));
                }

                while (buffer.Count > 1)
                {
                    int i = 0;

                    while (i < buffer.Count - 1)
                    {
                        int nextIndex = i + 1;
                        buffer[i] = buffer[i].GetNearestCommonType(buffer[nextIndex]);
                        buffer.RemoveAt(nextIndex);
                        i++;
                    }
                }

                return buffer[0];
            }
        }
        extension(IDSharpAssembly assembly)
        {
            /// <summary>
            /// Get D# member from assembly by metadata token
            /// </summary>
            /// <typeparam name="T">Required member type</typeparam>
            /// <param name="metadataToken">Member metadata token</param>
            /// <returns>Member that was found by token</returns>
            /// <exception cref="DSharpException">Member not match to required type</exception>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T GetMember<T>(DSharpMetadataToken metadataToken)
                where T : IDSharpMemberInfo
            {
                var member = assembly.GetType(metadataToken);

                if (member is T typedMember)
                {
                    return typedMember;
                }

                throw new DSharpException($"Member \"{member}\" not match to required type");
            }

            /// <summary>
            /// Try to find type that implementing provided generic type with given types
            /// </summary>
            /// <param name="genericType">Generic type that used by base type</param>
            /// <param name="result">Type that implementing generic type</param>
            /// <param name="parameters">Type parameters of generic type</param>
            /// <returns>Is type found</returns>
            public bool TryFindGenericImplementationType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result, params IEnumerable<IDSharpType> parameters)
            {
                if (genericType.GenericTypes.SequenceEqual(parameters))
                {
                    result = genericType;
                    return true;
                }

                result = null;
                var types = assembly.GetTypes(genericType.Namespace, genericType.Name);

                foreach (var type in types)
                {
                    var genericParameters = type.GenericParameters;

                    if (type == genericType ||
                        type.GenericTemplate != genericType)
                    {
                        continue;
                    }
                    if (genericParameters.SequenceEqual(parameters))
                    {
                        result = type;
                        return true;
                    }
                }

                return false;
            }
            /// <summary>
            /// Find all types in assembly that inherits by specified type
            /// </summary>
            /// <param name="baseType">Base type to search</param>
            /// <returns>List of types that inherits from specified type</returns>
            public List<IDSharpType> FindTypeBasedOn(IDSharpType baseType)
            {
                List<IDSharpType> result = [];

                foreach (var type in assembly.Types)
                {
                    if (type.ContainsBaseType(baseType))
                    {
                        result.Add(type);
                    }
                }

                return result;
            }

            /// <summary>
            /// <inheritdoc cref="IDSharpAssembly.MakeGenericType(IDSharpType, IReadOnlyList{IDSharpType})"/>
            /// </summary>
            /// <param name="genericType"><inheritdoc cref="IDSharpAssembly.MakeGenericType(IDSharpType, IReadOnlyList{IDSharpType})"/></param>
            /// <param name="parameters"><inheritdoc cref="IDSharpAssembly.MakeGenericType(IDSharpType, IReadOnlyList{IDSharpType})"/></param>
            /// <returns><inheritdoc cref="IDSharpAssembly.MakeGenericType(IDSharpType, IReadOnlyList{IDSharpType})"/></returns>
            public IDSharpType MakeGenericType(IDSharpType genericType, params IDSharpType[] parameters)
            {
                return assembly.MakeGenericType(genericType, new ArrayReadOnlyList<IDSharpType>(parameters));
            }

            /// <summary>
            /// Save D# assembly to stream
            /// </summary>
            /// <param name="stream">Stream in which assembly will be wrote</param>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Save(Stream stream) => DSharpAssemblyFormatter.Write(assembly, stream);

            public IDSharpType FillGeneric(IDSharpType genericType, params IEnumerable<IDSharpType> genericParameters)
            {
                return assembly.FillGeneric(genericType, out _, genericParameters);
            }
            public IDSharpType FillGeneric(IDSharpType genericType, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers, params IEnumerable<IDSharpType> genericParameters)
            {
                return assembly.FillGeneric(genericType, null, out totalReplacedMembers, genericParameters);
            }
            public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType genericParameter)
            {
                return assembly.FillGeneric(genericType, genericParameter, out _);
            }
            public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType genericParameter, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers)
            {
                return assembly.FillGeneric(genericType, null, out totalReplacedMembers, genericParameter);
            }
            public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType? parent, params IEnumerable<IDSharpType> genericParameters)
            {
                return assembly.FillGeneric(genericType, parent, out _, genericParameters);
            }
            public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType? parent, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers, params IEnumerable<IDSharpType> genericParameters)
            {
                return assembly.FillGeneric(genericType, parent, null, out totalReplacedMembers, genericParameters);
            }
            public IDSharpType FillGeneric(IDSharpType genericType, IDSharpType? parent, IDictionary<IDSharpMemberInfo, IDSharpMemberInfo>? extraReplacedMembers, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers, params IEnumerable<IDSharpType> genericParameters)
            {
                if (genericType.GenericTemplate != null)
                {
                    genericType = genericType.GenericTemplate;
                }
                if (assembly.TryFindGenericImplementationType(genericType, out var result, genericParameters))
                {
                    totalReplacedMembers = [];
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

                return assembly.ReplaceTypes(genericType, parent, replacedTypes, out totalReplacedMembers);
            }
            public IDSharpType ReplaceTypes<T>(IDSharpType genericType, IDSharpType? parent, IDictionary<T, T> replacedTypes)
                where T : IDSharpType
            {
                return assembly.ReplaceTypes(genericType, parent, replacedTypes, out _);
            }
            public IDSharpType ReplaceTypes<T>(IDSharpType genericType, IDSharpType? parent, IDictionary<T, T> replacedTypes, out Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> totalReplacedMembers)
                where T : IDSharpType
            {
                Dictionary<IDSharpType, IDSharpType> types = [];

                foreach (var info in replacedTypes)
                {
                    types.Add(info.Key, info.Value);
                }

                return assembly.ReplaceTypes(genericType, parent, types, out totalReplacedMembers);
            }
            public IDSharpType ReplaceTypes(IDSharpType genericType, IDSharpType? parent, IDictionary<IDSharpType, IDSharpType> replacedTypes)
            {
                return assembly.ReplaceTypes(genericType, parent, replacedTypes, out _);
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

                return assembly.MakeGenericType(genericType, parameters);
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

                return assembly.ReplaceGenericParameters(genericType, replacedTypes);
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

                return assembly.FillGeneric(genericType, newTypes);
            }

            /// <summary>
            /// Get type with specified full name or null
            /// </summary>
            /// <param name="fullName">Required type full name</param>
            /// <returns>Type with same full name or null</returns>
            public IDSharpType? GetTypeOrDefault(string fullName)
            {
                if (assembly.TryGetType(fullName, out var type))
                {
                    return type;
                }

                return null;
            }
            /// <summary>
            /// Get type by it full name
            /// </summary>
            /// <param name="fullName">Full name of type</param>
            /// <returns>Type with same full name</returns>
            public IDSharpType GetType(string fullName)
            {
                if (assembly.TryGetType(fullName, out var type))
                {
                    return type;
                }

                throw new ArgumentException($"Unknown type: {fullName}", nameof(fullName));
            }
            /// <summary>
            /// Get all types with specified name at specified namespace
            /// </summary>
            /// <param name="namespace">Required namespace</param>
            /// <param name="name">Required name</param>
            /// <returns>List of founded types</returns>
            public List<IDSharpType> GetTypes(string? @namespace, string name)
            {
                List<IDSharpType> result = [.. assembly.Types.Where(t => t.Namespace == @namespace &&
                                                                         t.Name == name)];

                foreach (var reference in assembly.Dependencies)
                {
                    var types = reference.Resolve().Types.Where(t => t.Namespace == @namespace &&
                                                                     t.Name == name);
                    result.AddRange(types);
                }

                return result;
            }
        }
        extension(IDSharpCallableMember callable)
        {
            /// <summary>
            /// Is extension callable
            /// </summary>
            public bool IsExtension
            {
                get
                {
                    var parameter = callable.Parameters;
                    return parameter.Count != 0 && parameter[0].Mode == DSharpMethodParameterMode.This;
                }
            }
            /// <summary>
            /// Is this callable has params
            /// </summary>
            public bool HasParams
            {
                get
                {
                    var parameters = callable.Parameters;

                    if (parameters.Count == 0)
                    {
                        return false;
                    }

                    return parameters.Count != 0 && parameters[^1].Mode == DSharpMethodParameterMode.Params;
                }
            }
            /// <summary>
            /// Get method type if current callable is method
            /// </summary>
            public DSharpMethodType? Type
            {
                get
                {
                    if (callable is IDSharpMethodInfo methodInfo)
                    {
                        return methodInfo.MethodType;
                    }

                    return null;
                }
            }

            /// <summary>
            /// <inheritdoc cref="IDSharpMethodInfo.GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder, IDSharpType[])"/>
            /// </summary>
            /// <param name="assemblyBuilder"><inheritdoc cref="IDSharpMethodInfo.GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder, IDSharpType[])"/></param>
            /// <param name="genericParameters"><inheritdoc cref="IDSharpMethodInfo.GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder, IDSharpType[])"/></param>
            /// <returns><inheritdoc cref="IDSharpMethodInfo.GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder, IDSharpType[])"/></returns>
            public Dictionary<IDSharpMemberInfo, IDSharpMemberInfo> GetReplacedTypesByGenericParameters(DSharpAssemblyBuilder assemblyBuilder, IDSharpType[] genericParameters)
            {
                Dictionary<IDSharpMemberInfo, IDSharpMemberInfo>? result = null;

                foreach (var method in callable.GetMethods())
                {
                    var replacedMembers = method.GetReplacedTypesByGenericParameters(assemblyBuilder, genericParameters);

                    if (result == null)
                    {
                        result = replacedMembers;
                        continue;
                    }

                    foreach (var info in replacedMembers)
                    {
                        result.TryAdd(info.Key, info.Value);
                    }
                }

                return result ?? [];
            }
            /// <summary>
            /// Create string that represents current method with provided replaced types.
            /// </summary>
            /// <param name="replacedTypes">Replaced types that will be used for replacing generic types, return type and parameters types</param>
            /// <returns>String that represents current method</returns>
            public string ToString(IReadOnlyDictionary<IDSharpType, IDSharpType>? replacedTypes)
            {
                string result = " ";

                if (callable.DeclaringType != null)
                {
                    result += callable.DeclaringType.FullName + ".";
                }

                result += callable.Name;

                IDSharpType ReplaceType(IDSharpType type)
                {
                    if (replacedTypes != null &&
                        replacedTypes.TryGetValue(type, out var newType))
                    {
                        return newType;
                    }

                    return type;
                }

                if (callable.ReturnType == null)
                {
                    result = DSharpBuildInTypes.Void.ShortName + result;
                }
                else
                {
                    result = ReplaceType(callable.ReturnType) + result;
                }

                var parameters = callable.Parameters;
                var genericParameters = callable.GenericParameters;

                if (genericParameters.Count > 0)
                {
                    result += '<';
                    bool isFirst = true;

                    foreach (var genericParameter in genericParameters)
                    {
                        if (!isFirst)
                        {
                            result += ", ";
                        }

                        result += ReplaceType(genericParameter);
                        isFirst = false;
                    }

                    result += '>';
                }

                result += '(';

                if (parameters.Count > 0)
                {
                    bool isFirst = true;

                    foreach (var parameter in parameters)
                    {
                        if (!isFirst)
                        {
                            result += ", ";
                        }

                        result += parameter.ToString(replacedTypes);
                        isFirst = false;
                    }
                }

                result += ')';

                if (callable.IsStatic)
                {
                    result = "static " + result;
                }

                return result;
            }
            /// <summary>
            /// Match method type to current callable
            /// </summary>
            /// <param name="methodType">Method type for comparison</param>
            /// <returns>Is current callable matching to specified method type</returns>
            public bool MatchType(DSharpMethodType methodType)
            {
                if (callable is IDSharpMethodInfo method)
                {
                    return method.MethodType == methodType;
                }

                return callable is IDSharpOperatorInfo && methodType == DSharpMethodType.Operator ||
                       callable is IDSharpIndexerInfo && methodType == DSharpMethodType.Default;
            }
        }
        extension(IDSharpParameterInfo parameter)
        {
            /// <summary>
            /// Create string that represents current parameter with provided replaced types.
            /// </summary>
            /// <param name="replacedTypes">Replaced types that will be used for replacing parameter type</param>
            /// <returns>String that represents current parameter</returns>
            public string ToString(IReadOnlyDictionary<IDSharpType, IDSharpType>? replacedTypes)
            {
                string result = string.Empty;

                if (parameter.Mode != DSharpMethodParameterMode.Default)
                {
                    result = parameter.Mode.ToString().ToLower() + " ";
                }

                if (replacedTypes != null && replacedTypes.TryGetValue(parameter.Type, out var newType))
                {
                    result += newType;
                }
                else
                {
                    result += parameter.Type;
                }

                result += " " + parameter.Name;

                return result;
            }

            /// <summary>
            /// Write D# parameter to stream
            /// </summary>
            /// <param name="assembly">Assembly for creating references to types</param>
            /// <param name="stream">Stream for writing parameter to it</param>
            public void Write(IDSharpAssembly assembly, DSharpBytecodeBuilderWriteContext? bytecodeWriteContext, Stream stream)
            {
                DSharpDataFormatter.WriteParameterInfo(assembly, parameter, bytecodeWriteContext, stream);
            }
        }
        extension(IDSharpAttributeData attributeData)
        {
            /// <summary>
            /// Write D# attribute data to stream
            /// </summary>
            /// <param name="assembly">Assembly for creating references to types</param>
            /// <param name="stream">Stream for writing attribute data to it</param>
            public void Write(IDSharpAssembly assembly, Stream stream)
            {
                DSharpAttributeDataFormatter.Write(assembly, attributeData, stream);
            }
        }
        extension(IDSharpMemberInfo member)
        {
            /// <summary>
            /// Get required calling type for correct access to current member
            /// </summary>
            /// <param name="tryToDefault">Try to get default calling type</param>
            /// <returns>Required calling type</returns>
            public DSharpMethodCallingType GetRequiredCallingType(bool tryToDefault = false)
            {
                if (member.IsStatic)
                {
                    return DSharpMethodCallingType.Default;
                }

                var declaringType = member.DeclaringType;

                if (declaringType != null &&
                    declaringType.ObjectType == DSharpObjectType.Interface)
                {
                    return DSharpMethodCallingType.Virtual;
                }
                if (member is IDSharpMethodInfo method)
                {
                    if (!method.IsSealed &&
                        (method.IsAbstract || (method.IsVirtual && !tryToDefault)))
                    {
                        return DSharpMethodCallingType.Virtual;
                    }

                    return DSharpMethodCallingType.Default;
                }
                if (member is IDSharpPropertyInfo property)
                {
                    if (!property.IsSealed &&
                        (property.IsAbstract || (property.IsVirtual && !tryToDefault)))
                    {
                        return DSharpMethodCallingType.Virtual;
                    }

                    return DSharpMethodCallingType.Default;
                }

                return DSharpMethodCallingType.Default;
            }
            /// <summary>
            /// Is current member unsafe recursive.
            /// This count declaring types unsafe flag
            /// </summary>
            /// <returns>Return <c>True</c> if this member is unsafe</returns>
            public bool IsUnsafeRecursive()
            {
                while (member != null)
                {
                    if (member.IsUnsafe)
                    {
                        return true;
                    }

                    member = member.DeclaringType!;
                }

                return false;
            }

            /// <summary>
            /// Get all attributes that attached to current member and inherited from overriden member
            /// </summary>
            /// <returns>All member attributes</returns>
            public List<IDSharpAttributeData> GetAllAttributes()
            {
                List<IDSharpAttributeData> result = [];
                bool isRoot = true;

                while (member != null)
                {
                    result.AddRange(member.Attributes.Where(t => isRoot || t.AttributeType.AttributeUsageFlags.HasFlag(DSharpAttributeUsageFlags.Inherited)));

                    if (member is IDSharpType type)
                    {
                        member = type.BaseTypes.FirstOrDefault(t => t.ObjectType == DSharpObjectType.Class)!;
                    }
                    else if (member is IDSharpOverridableMember overridableMember)
                    {
                        member = overridableMember.OverridenMember!;
                    }
                    else
                    {
                        break;
                    }

                    isRoot = false;
                }

                return result;
            }
        }
        extension(IDSharpMethodInfo methodInfo)
        {
            /// <summary>
            /// Try to replace generics in referenced members at current method bytecode
            /// </summary>
            /// <param name="types">
            /// List of type that should replace method generics. 
            /// This list should have same size to method generic parameters
            /// </param>
            /// <param name="result">List of replaced members. It has same order and size to bytecode referenced members</param>
            /// <returns><c>True</c> when any type was replaced, otherwise - <c>False</c></returns>
            /// <exception cref="InvalidOperationException">Unable to find generic member</exception>
            public bool TryReplaceGenericsAtBytecode(IReadOnlyList<IDSharpType> types, [NotNullWhen(true)] out IReadOnlyList<IDSharpMemberInfo>? result)
            {
                return methodInfo.TryReplaceGenericsAtBytecode(methodInfo.Assembly, types, out result);
            }
            /// <summary>
            /// Try to replace generics in referenced members at current method bytecode
            /// </summary>
            /// <param name="assembly">Assembly in which generic types will be created</param>
            /// <param name="types">
            /// List of type that should replace method generics. 
            /// This list should have same size to method generic parameters
            /// </param>
            /// <param name="result">List of replaced members. It has same order and size to bytecode referenced members</param>
            /// <returns><c>True</c> when any type was replaced, otherwise - <c>False</c></returns>
            /// <exception cref="InvalidOperationException">Unable to find generic member</exception>
            public bool TryReplaceGenericsAtBytecode(IDSharpAssembly assembly, IReadOnlyList<IDSharpType> types, [NotNullWhen(true)] out IReadOnlyList<IDSharpMemberInfo>? result)
            {
                var bytecode = methodInfo.Bytecode;

                if (bytecode == null ||
                    bytecode.ReferencedMembers.Count == 0 ||
                    types.Count != methodInfo.GenericParameters.Count)
                {
                    result = null;
                    return false;
                }

                var referencedMembers = bytecode.ReferencedMembers;
                DSharpMethodGenericReplacedTypes replacedTypes = new(assembly, methodInfo, types);
                IDSharpMemberInfo?[]? newMembers = null;

                static IDSharpMemberInfo? GetSameMember(IEnumerable<IDSharpMemberInfo> members, IDSharpMemberInfo genericTemplate)
                {
                    genericTemplate = genericTemplate.GenericTemplate ?? genericTemplate;

                    foreach (var member in members)
                    {
                        if (member.GenericTemplate == genericTemplate)
                        {
                            return member;
                        }
                    }

                    return null;
                }

                for (int i = 0; i < referencedMembers.Count; i++)
                {
                    var member = referencedMembers[i];
                    IDSharpType? declaringType;
                    bool memberIsType = false;

                    if (member is IDSharpType typeMember)
                    {
                        memberIsType = true;
                        declaringType = typeMember;
                    }
                    else
                    {
                        declaringType = member.DeclaringType;
                    }
                    if (declaringType == null ||
                        !declaringType.TryMakeGenericRecursive(replacedTypes, out var replacedType))
                    {
                        newMembers?[i] = member;
                        continue;
                    }

                    newMembers ??= new IDSharpMemberInfo[referencedMembers.Count];

                    if (memberIsType)
                    {
                        member = replacedType;
                    }
                    else
                    {
                        member = GetSameMember(replacedType[member.MemberType], member)
                            ?? throw new InvalidOperationException($"Unable to find generic member of \"{member}\"");
                    }

                    newMembers[i] = member;
                }

                if (newMembers == null)
                {
                    result = null;
                    return false;
                }

                for (int i = 0; i < newMembers.Length; i++)
                {
                    newMembers[i] ??= referencedMembers[i];
                }

                result = new ArrayReadOnlyList<IDSharpMemberInfo>(newMembers!);
                return true;
            }
        }
        extension(IDSharpAssemblyMembersInfoProvider membersInfoProvider)
        {
            /// <summary>
            /// Get reference with specified type for provided member
            /// </summary>
            /// <typeparam name="T">Type of required referencve</typeparam>
            /// <param name="memberInfo">Member for which need to get reference</param>
            /// <returns>Reference to provided member with required type</returns>
            /// <exception cref="InvalidOperationException">Provided reference is not match not required type</exception>
            public T GetReference<T>(IDSharpMemberInfo memberInfo)
                where T : IDSharpMemberReference
            {
                var reference = membersInfoProvider.GetReference(memberInfo);

                if (reference is not T typedReference)
                {
                    throw new InvalidOperationException($"Provided reference \"{reference}\" for \"{memberInfo}\" is not match not required type: {typeof(T)}");
                }

                return typedReference;
            }
        }
        extension(IDSharpAssemblyDescription assemblyDescription)
        {
            /// <summary>
            /// Is provided assembly description satisfy to current
            /// </summary>
            /// <param name="other">Assembly that need to check</param>
            /// <returns><c>True</c> when provided assembly description satisfy to current, otherwise - <c>False</c></returns>
            public bool IsSatisfy(IDSharpAssemblyDescription other)
            {
                return other.Name == assemblyDescription.Name &&
                       other.Version >= assemblyDescription.Version;
            }
        }
        extension(IDSharpAssemblyDependencies dependencies)
        {
            /// <summary>
            /// Get assembly on specified index
            /// </summary>
            /// <param name="index">Assembly index</param>
            /// <returns>Assembly from provided index</returns>
            /// <exception cref="ArgumentOutOfRangeException"></exception>
            public IDSharpAssemblyDescription this[int index]
            {
                get
                {
                    if (0 > index)
                    {
                        throw new ArgumentOutOfRangeException(nameof(index));
                    }

                    var main = dependencies.Main;

                    if (index < main.Count)
                    {
                        return main[index];
                    }

                    index -= main.Count;
                    var secondary = dependencies.Secondary;

                    if (index < secondary.Count)
                    {
                        return secondary[index];
                    }

                    throw new ArgumentOutOfRangeException(nameof(index));
                }
            }

            /// <summary>
            /// Get index of D# assembly that provided description is describes.
            /// Current assembly should dependence on that assembly
            /// </summary>
            /// <param name="assemblyDescription">D# assembly description for which need to get dependency index</param>
            /// <returns>Index of first assembly from dependencies that satisfy description</returns>
            public int GetDependencyIndex(IDSharpAssemblyDescription assemblyDescription)
            {
                var main = dependencies.Main;

                for (int i = 0; i < main.Count; i++)
                {
                    var assembly = main[i];

                    if (assembly.IsSatisfy(assembly))
                    {
                        return i;
                    }
                }

                var secondary = dependencies.Secondary;

                for (int i = 0; i < secondary.Count; i++)
                {
                    var assembly = secondary[i];

                    if (assembly.IsSatisfy(assembly))
                    {
                        return i + main.Count;
                    }
                }

                return -1;
            }
        }
        extension(DSharpAssemblyLoadContext assemblyLoadContext)
        {
            /// <summary>
            /// Try to load D# assembly from file in work directory by name
            /// </summary>
            /// <param name="name">Name of D# assembly file (with extension or without)</param>
            /// <exception cref="DSharpAssemblyLoadException"></exception>
            /// <returns>D# assembly loading result</returns>
            public IDSharpAssembly Load(string name)
            {
                var loadResult = assemblyLoadContext.TryLoad(name, out var header, out var result);

                if (loadResult == DSharpAssemblyLoadResult.FileNotFound)
                {
                    throw new DSharpAssemblyLoadException($"Assembly file with name \"{name}\" not found");
                }
                else if (loadResult == DSharpAssemblyLoadResult.AssemblyWithSameHeaderAlreadyLoaded)
                {
                    throw new DSharpAssemblyLoadException($"Failed to load assembly. Probably assembly with same name and version already loaded: {header}");
                }
                else if (result == null)
                {
                    throw new DSharpAssemblyLoadException($"Failed to load assembly");
                }

                return result;
            }
            /// <summary>
            /// Try to load D# assembly from file in work directory by name
            /// </summary>
            /// <param name="name">Name of D# assembly file (with extension or without)</param>
            /// <param name="result">D# assembly that was load</param>
            /// <returns>D# assembly loading result</returns>
            public bool TryLoad(string name, [NotNullWhen(true)] out IDSharpAssembly? result)
            {
                var loadResult = assemblyLoadContext.TryLoad(name, out _, out result);

                return loadResult == DSharpAssemblyLoadResult.Success &&
                       result != null;
            }

            /// <summary>
            /// Try to load assembly from stream
            /// </summary>
            /// <param name="stream">Stream of assembly data</param>
            /// <param name="result">D# assembly that was load</param>
            /// <returns><c>True</c> when assembly successfully loaded, otherwise - <c>False</c></returns>
            public bool TryLoad(Stream stream, [NotNullWhen(true)] out IDSharpAssembly? result)
            {
                return assemblyLoadContext.TryLoad(stream, out _, out result);
            }
            /// <summary>
            /// Load assembly from provided stream
            /// </summary>
            /// <param name="stream">Stream that contains assembly data</param>
            /// <returns>D# assembly that was loaded</returns>
            /// <exception cref="DSharpAssemblyLoadException">Failed to load assembly. Probably assembly with same name and version already loaded</exception>
            public IDSharpAssembly Load(Stream stream)
            {
                if (assemblyLoadContext.TryLoad(stream, out var header, out var result))
                {
                    return result;
                }

                throw new DSharpAssemblyLoadException($"Failed to load assembly. Probably assembly with same name and version already loaded: {header}");
            }
        }
    }
}
