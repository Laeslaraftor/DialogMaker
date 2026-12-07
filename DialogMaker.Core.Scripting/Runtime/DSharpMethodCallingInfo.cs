using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Builders;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Information about calling a callable member
    /// </summary>
    public abstract class DSharpMethodCallingInfo
    {
        /// <summary>
        /// Callable member that calling
        /// </summary>
        public abstract IDSharpCallableMember Callable { get; }
        /// <summary>
        /// Invocation parameters
        /// </summary>
        public abstract IReadOnlyList<IDSharpType> Parameters { get; }
        /// <summary>
        /// Replaced generic parameters. Keys - method generic types, Values - invocation generic parameters.
        /// </summary>
        public abstract IReadOnlyDictionary<IDSharpType, IDSharpType> GenericParameters { get; }

        #region Controls

        /// <summary>
        /// Write callable calling info to provided stream
        /// </summary>
        /// <param name="assembly">Assembly for creating references to types</param>
        /// <param name="stream">Stream for writing to it</param>
        public void Write(IDSharpAssembly assembly, Stream stream)
        {
            assembly.CreateToken(Callable).Write(stream);
            stream.Write(Parameters.Count);

            foreach (var parameter in Parameters)
            {
                assembly.CreateToken(parameter).Write(stream);
            }

            stream.Write(GenericParameters.Count);

            foreach (var info in GenericParameters)
            {
                assembly.CreateToken(info.Key).Write(stream);
                assembly.CreateToken(info.Value).Write(stream);
            }
        }

        /// <summary>
        /// Replace types and create new method calling information.
        /// If no types replaced then it return current instance
        /// </summary>
        /// <param name="replacedMembers">Replaced members</param>
        /// <returns>New method calling information with replaced types or current instance</returns>
        public DSharpMethodCallingInfo ReplaceTypes(IReadOnlyDictionary<IDSharpMemberInfo, IDSharpMemberInfo> replacedMembers)
        {
            List<IDSharpType> parameters = [.. Parameters];
            Dictionary<IDSharpType, IDSharpType> genericParameters = new(GenericParameters);
            bool isAnyTypeReplaced = false;

            for (int i = 0; i < parameters.Count; i++)
            {
                var parameter = parameters[i];

                if (parameter != null && replacedMembers.TryGetValue(parameter, out var replacedMember) &&
                    replacedMember is IDSharpType typeMember)
                {
                    parameters[i] = typeMember;
                    isAnyTypeReplaced = true;
                }
            }

            foreach (var info in genericParameters)
            {
                if (replacedMembers.TryGetValue(info.Value, out var replacedMember) &&
                    replacedMember is IDSharpType typeMember)
                {
                    genericParameters[info.Key] = typeMember;
                    isAnyTypeReplaced = true;
                }
            }

            if (replacedMembers.TryGetValue(Callable, out var replacedMethod))
            {
                isAnyTypeReplaced = true;
            }
            else
            {
                replacedMethod = Callable;
            }

            if (!isAnyTypeReplaced)
            {
                return this;
            }

            return Create((IDSharpCallableMember)replacedMethod, parameters, genericParameters);
        }

        /// <summary>
        /// Get parameter types with replacing generics
        /// </summary>
        /// <returns>Array of parameter types with replaced generics</returns>
        public IDSharpType[] GetCallingParameterTypes()
        {
            var callableParameters = Callable.Parameters;
            IDSharpType[] parameters = new IDSharpType[callableParameters.Count];

            for (int i = 0; i < parameters.Length; i++)
            {
                if (i < Parameters.Count)
                {
                    parameters[i] = Parameters[i] ?? callableParameters[i].Type;
                }
                else
                {
                    var parameter = callableParameters[i];

                    if (parameter.DefaultValue != null)
                    {
                        parameters[i] = parameter.DefaultValue.GetReturnType(Callable.Assembly);
                        continue;
                    }

                    parameters[i] = parameter.Type;
                }
            }

            for (int i = 0; i < parameters.Length; i++)
            {
                if (GenericParameters.TryGetValue(parameters[i], out var replacedType))
                {
                    parameters[i] = replacedType;
                }
            }

            return parameters;
        }
        /// <summary>
        /// Get type of callable returning value
        /// </summary>
        /// <param name="assemblyBuilder">Assembly builder for filling generics</param>
        /// <returns>Type of callable returning value</returns>
        public IDSharpType? GetReturnType(DSharpAssemblyBuilder assemblyBuilder)
        {
            var returnType = Callable.ReturnType;

            if (returnType == null)
            {
                return null;
            }
            if (GenericParameters.TryGetValue(returnType, out var replacedType))
            {
                return replacedType;
            }
            if (returnType.TryFillRecursive(assemblyBuilder, GenericParameters.ToDictionary(), out var filledType))
            {
                return filledType;
            }

            return returnType;
        }

        public override string ToString()
        {
            return Callable.ToString() ?? string.Empty;
        }

        #endregion

        #region Static

        protected static readonly ReadOnlyCollection<IDSharpType> EmptyParameters = new([]);
        protected static readonly ReadOnlyDictionary<IDSharpType, IDSharpType> EmptyGenericParameters = new(new Dictionary<IDSharpType, IDSharpType>());

        /// <summary>
        /// Read callable calling information from provided stream
        /// </summary>
        /// <param name="assembly">Assembly for resolving types</param>
        /// <param name="stream">Stream from which information will be read</param>
        /// <returns>Information about callable calling</returns>
        public static DSharpMethodCallingInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            var callableToken = DSharpMetadataToken.Read(stream);
            var member = assembly.GetMember<IDSharpCallableMember>(callableToken);
            int parametersCount = stream.Read<int>();
            List<IDSharpType> parameterTypes = new(parametersCount);

            for (int i = 0; i < parametersCount; i++)
            {
                var typeToken = DSharpMetadataToken.Read(stream);
                parameterTypes[i] = assembly.GetMember<IDSharpType>(typeToken);
            }

            var genericsCount = stream.Read<int>();
            Dictionary<IDSharpType, IDSharpType> generics = new(genericsCount);

            for (int i = 0; i < genericsCount; i++)
            {
                var genericTypeToken = DSharpMetadataToken.Read(stream);
                var newTypeToken = DSharpMetadataToken.Read(stream);
                var genericType = assembly.GetMember<IDSharpType>(genericTypeToken);
                var newType = assembly.GetMember<IDSharpType>(newTypeToken);

                generics.Add(genericType, newType);
            }

            return new(member, parameterTypes, generics);
        }

        /// <summary>
        /// Create D# callable calling information
        /// </summary>
        /// <param name="callable">Calling D# callable</param>
        /// <param name="parameters">Calling parameters</param>
        /// <param name="genericParameters">Calling generic parameter</param>
        /// <returns>Information about calling D# callable</returns>
        public static DSharpMethodCallingInfo Create(IDSharpCallableMember callable, IReadOnlyList<IDSharpType> parameters, IReadOnlyDictionary<IDSharpType, IDSharpType> genericParameters)
        {
            return new DSharpReadOnlyMethodCallingInfo(callable, parameters, genericParameters);
        }
        /// <summary>
        /// Create D# callable calling information
        /// </summary>
        /// <param name="callable">Calling D# callable</param>
        /// <returns>Information about calling D# callable</returns>
        public static DSharpMethodCallingInfo Create(IDSharpCallableMember callable)
        {
            return new DSharpReadOnlyMethodCallingInfo(callable);
        }
        /// <summary>
        /// Create D# callable calling information based on other calling
        /// </summary>
        /// <param name="callable">Calling D# callable</param>
        /// <returns>Information about calling D# callable on other calling</returns>
        public static DSharpMethodCallingInfo Create(IDSharpCallableMember callable, DSharpMethodCallingInfo callingInfo)
        {
            return new DSharpReadOnlyMethodCallingInfo(callable, callingInfo);
        }
        /// <summary>
        /// Create method calling information. It automatically detects generic parameter if it possible
        /// </summary>
        /// <param name="callable">Calling method</param>
        /// <param name="parameters">Invocation parameters</param>
        /// <param name="genericParameters">Replaced generic parameters</param>
        /// <returns>Method calling information</returns>
        /// <exception cref="InvalidOperationException">Generic parameters amount not matching</exception>
        /// <exception cref="InvalidOperationException">Type can not replace generic</exception>
        public static DSharpMethodCallingInfo Create(DSharpAssemblyBuilder assembly, IDSharpCallableMember callable, IDSharpType[] parameters, IDSharpType[]? genericParameters)
        {
            var callableParameters = callable.Parameters;
            var genericTypes = callable.GenericParameters;
            Dictionary<IDSharpParameterInfo, IDSharpType> parametersType = [];
            Dictionary<IDSharpType, IDSharpType> replacedTypes = [];

            foreach (var parameter in callableParameters)
            {
                parametersType.Add(parameter, parameter.Type);
            }

            if (genericParameters != null)
            {
                if (genericParameters.Length != genericTypes.Count)
                {
                    throw new InvalidOperationException($"Generic parameters amount not matching. Method \"{callable}\" have {genericTypes.Count} generic parameters, but got {genericParameters.Length}");
                }

                for (int i = 0; i < genericTypes.Count; i++)
                {
                    var genericType = genericTypes[i];
                    var genericParameter = genericParameters[i];

                    if (!genericType.CanReplaceGenericType(genericParameter))
                    {
                        throw new InvalidOperationException($"Type \"{genericParameter}\" can not replace generic \"{genericType}\" (index: {i}) at \"{callable}\"");
                    }

                    replacedTypes.Add(genericType, genericParameter);
                }

                foreach (var parameter in callableParameters)
                {
                    if (replacedTypes.TryGetValue(parameter.Type, out var replacedType))
                    {
                        parametersType[parameter] = replacedType;
                    }
                }
            }
            else if (genericParameters == null && genericTypes.Count > 0)
            {
                replacedTypes = DetectReplacedGenerics(assembly, callable, parameters, parametersType);

                if (genericTypes.Count != replacedTypes.Count)
                {
                    throw new InvalidOperationException($"Unable to automatically detect types for replacing generic types at \"{callable}\"");
                }
            }

            int index = 0;
            IDSharpType[] newParameters = new IDSharpType[parameters.Length];

            foreach (var parameterInfo in parametersType)
            {
                if (parameterInfo.Key.Mode == DSharpMethodParameterMode.Params &&
                    index >= parameters.Length)
                {
                    break;
                }
                if (index >= newParameters.Length)
                {
                    for (int p = index; p < callableParameters.Count; p++)
                    {
                        var callableParameter = callableParameters[p];

                        if (callableParameter.DefaultValue == null)
                        {
                            throw new InvalidOperationException($"Parameter \"{callable}\" need to be specified");
                        }
                    }

                    break;
                }

                IDSharpType typeForAssignment = parameterInfo.Value;

                if (!parametersType.TryGetValue(callableParameters[index], out var parameter))
                {
                    parameter = parameters[index];
                }

                newParameters[index] = parameter;

                if (parameterInfo.Key.Mode == DSharpMethodParameterMode.Params)
                {
                    var parameterTypeGenericParameters = parameterInfo.Value.GenericParameters;
                    var parameterGenericParameters = parameter?.GenericParameters;

                    if (parameterTypeGenericParameters.Count == 1)
                    {
                        typeForAssignment = parameterTypeGenericParameters[0];
                    }
                    if (parameterGenericParameters != null &&
                        parameterGenericParameters.Count == 1)
                    {
                        parameter = parameterGenericParameters[0];
                    }
                }

                if (!parameter!.IsAssignableTo(typeForAssignment))
                {
                    throw new InvalidOperationException($"Invalid parameter for \"{parameterInfo.Key.Name}\". Required value with \"{parameterInfo.Value}\", got \"{parameter}\" at \"{callable}\"");
                }

                index++;
            }

            return Create(callable, newParameters, replacedTypes);
        }
        /// <summary>
        /// Find generic types replaces in calling parameter types
        /// </summary>
        /// <param name="callable">Calling method</param>
        /// <param name="parameters">Calling parameters</param>
        /// <param name="parameterTypes"></param>
        /// <returns>Detected generic replaces</returns>
        /// <exception cref="InvalidOperationException">Unable to detect parameter type for replacing generic</exception>
        public static Dictionary<IDSharpType, IDSharpType> DetectReplacedGenerics(DSharpAssemblyBuilder assembly, IDSharpCallableMember callable, IDSharpType?[] parameters, Dictionary<IDSharpParameterInfo, IDSharpType>? parameterTypes = null)
        {
            Dictionary<IDSharpType, IDSharpType> result = [];
            var callableParameters = callable.Parameters;

            if (callableParameters.Count == 0)
            {
                return result;
            }

            var callableGenerics = callable.GenericParameters;

            if (callableGenerics.Count == 0)
            {
                return result;
            }

            int minParametersLength = Math.Min(parameters.Length, callableParameters.Count);
            int genericIndex = 0;

            bool TryAdd(IDSharpParameterInfo parameter, IDSharpType genericType, IDSharpType replacedType, IDSharpType newParameterType)
            {
                if (parameterTypes != null)
                {
                    if (!parameterTypes.TryAdd(parameter, newParameterType))
                    {
                        parameterTypes[parameter] = newParameterType;
                    }
                }

                return result.TryAdd(genericType, replacedType);
            }

            foreach (var generic in callableGenerics)
            {
                bool repeat = false;

                do
                {
                    repeat = false;

                    for (int i = 0; i < minParametersLength; i++)
                    {
                        var callableParameter = callableParameters[i];
                        var parameter = parameters[i]
                                ?? throw new InvalidOperationException($"Unable to detect \"{callableParameter.Name}\" parameter type for replacing generic \"{generic}\" at \"{callable}\"");

                        if (!generic.CanReplaceGenericType(parameter))
                        {
                            continue;
                        }

                        if (callableParameter.Type == generic)
                        {
                            if (!TryAdd(callableParameter, generic, parameter, parameter))
                            {
                                goto End;
                            }

                            continue;
                        }
                        if (callableParameter.Type.TryFindTypeWithGeneric(generic, out var typeWithGenericInMethodParameter, out var methodParameterGenericIndex) &&
                            parameter.TryFindTypeWithGeneric(generic, methodParameterGenericIndex, false, out var parameterTypeWithGeneric, out var replacedGeneric, out _))
                        {
                            if (result.TryGetValue(replacedGeneric, out var newType))
                            {
                                replacedGeneric = newType;

                                if (parameter.TryFillRecursive(assembly, result, null, out var filledType))
                                {
                                    parameter = filledType;
                                }
                            }

                            if (!TryAdd(callableParameter, generic, replacedGeneric, parameter))
                            {
                                goto End;
                            }

                            repeat = i > 0;
                        }
                    }
                }
                while (repeat);

                genericIndex++;
            }

        End:
            return result;
        }
        /// <summary>
        /// Get most suitable method calling 
        /// </summary>
        /// <param name="callingInfos">List of method calling infos for selecting most suitable calling among them</param>
        /// <param name="parameters">Calling parameters</param>
        /// <returns>Most suitable calling info</returns>
        public static DSharpMethodCallingInfo GetMostSuitable(Dictionary<DSharpMethodCallingInfo, IDSharpType[]> callingInfos)
        {
            if (callingInfos.Count == 0)
            {
                throw new ArgumentException("Empty calling infos", nameof(callingInfos));
            }
            if (callingInfos.Count == 1)
            {
                return callingInfos.First().Key;
            }

            KeyValuePair<DSharpMethodCallingInfo?, int> minCallableCallingCasts = new(null, int.MaxValue);

            foreach (var info in callingInfos)
            {
                var callingInfo = info.Key;
                var parameters = info.Value;
                var callingTypes = callingInfo.GetCallingParameterTypes();
                var hasParams = info.Key.Callable.HasParams;

                if (callingTypes.Length > parameters.Length)
                {
                    continue;
                }
                if ((!hasParams && callingTypes.Length < parameters.Length) ||
                    (hasParams && parameters.Length - 1 > callingTypes.Length))
                {
                    throw new InvalidOperationException($"Calling parameter length don't match with provided parameters length: {callingInfo}");
                }

                int castsCount = 0;
                IDSharpType[]? callingParams = hasParams ? GetCallingParams(info.Key.Callable, parameters) : null;

                for (int i = 0; i < callingTypes.Length; i++)
                {
                    var callingType = callingTypes[i];
                    var parameter = parameters[i];

                    if (callingType == parameter)
                    {
                        continue;
                    }
                    else if (i == callingTypes.Length - 1 && callingParams != null)
                    {
                        var commonType = callingParams!.GetNearestCommonType();
                        var parameterGenericParameters = callingType.GenericParameters;

                        if (parameterGenericParameters.Count == 1)
                        {
                            var genericParameter = parameterGenericParameters[0];

                            if (genericParameter == commonType)
                            {
                                continue;
                            }
                            else if (commonType.IsAssignableTo(genericParameter, true))
                            {
                                castsCount++;
                                continue;
                            }
                        }

                        parameter = commonType;
                    }
                    if (parameter == null)
                    {
                        castsCount++;
                        continue;
                    }

                    var canCast = parameter.CanCastTo(callingType);

                    if (canCast == DSharpCastAvailability.Implicit)
                    {
                        castsCount++;
                        continue;
                    }

                    castsCount += 2;
                }

                if (castsCount == 0)
                {
                    return callingInfo;
                }

                if (minCallableCallingCasts.Value > castsCount)
                {
                    minCallableCallingCasts = new(callingInfo, castsCount);
                }
            }

            if (minCallableCallingCasts.Key == null)
            {
                throw new InvalidOperationException("Unable to find most suitable calling");
            }

            return minCallableCallingCasts.Key;
        }
        public static IDSharpType[]? GetCallingParams(IDSharpCallableMember callable, IEnumerable<IDSharpType> callingParameters)
        {
            var callableParameters = callable.Parameters;

            if (callableParameters.Count == 0)
            {
                return null;
            }

            int normalParameters = callableParameters.Count - 1;
            int delta = callingParameters.Count() - normalParameters;

            if (0 > delta)
            {
                throw new ArgumentException("Not enough calling parameters", nameof(callingParameters));
            }
            if (delta == 0)
            {
                return null;
            }
            else if (delta == 1)
            {
                var lastCallingParameter = callingParameters.LastOrDefault();

                if (lastCallingParameter == callableParameters[^1].Type)
                {
                    return [];
                }
            }

            IDSharpType[] result = new IDSharpType[delta];

            int i = 0;
            int index = 0;

            foreach (var callParameter in callingParameters)
            {
                if (i >= normalParameters)
                {
                    if (index >= delta)
                    {
                        break;
                    }

                    result[index] = callParameter;
                    index++;
                }

                i++;
            }

            return result;
        }

        #endregion
    }
}
