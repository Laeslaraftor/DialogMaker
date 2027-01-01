using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal static class DSharpGenericExtensions
    {
        extension<T>(T replacedTypesProvider)
            where T : IDSharpGenericReplacedTypesProvider
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public IDSharpType? GetReplacedOrOriginalNullable(IDSharpType? genericType)
            {
                if (genericType == null)
                {
                    return null;
                }

                return replacedTypesProvider.GetReplacedOrOriginal(genericType);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public IDSharpType GetReplacedOrOriginal(IDSharpType genericType)
            {
                if (replacedTypesProvider.TryGetReplacedType(genericType, out var replacedType) ||
                    genericType.TryMakeGenericRecursive(replacedTypesProvider, out replacedType))
                {
                    return replacedType;
                }

                return genericType;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public IDSharpType MakeGenericRecursiveOrOriginal(IDSharpType genericType)
            {
                if (replacedTypesProvider.TryGetReplacedType(genericType, out var replacedType) ||
                    genericType.TryMakeGenericRecursive(replacedTypesProvider, out replacedType))
                {
                    return replacedType;
                }

                return genericType;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public IDSharpMemberInfo MakeGenericRecursiveOrOriginal(IDSharpMemberInfo memberInfo)
            {
                if (memberInfo.TryMakeGenericRecursive(replacedTypesProvider, out var replacedMember))
                {
                    return replacedMember;
                }

                return memberInfo;
            }
        }
        extension<TMember>(TMember memberInfo)
            where TMember : IDSharpMemberInfo
        {
            public bool TryMakeGenericRecursive<T>(T replacedTypesProvider, [NotNullWhen(true)] out TMember? result)
                where T : IDSharpGenericReplacedTypesProvider
            {
                if (memberInfo is IDSharpType typeMember)
                {
                    if (typeMember.TryMakeGenericRecursive(replacedTypesProvider, out var newType))
                    {
                        result = (TMember)newType;
                        return true;
                    }

                    result = default;
                    return false;
                }
                if (memberInfo.DeclaringType == null ||
                    !memberInfo.DeclaringType.TryMakeGenericRecursive(replacedTypesProvider, out var genericDeclaringType))
                {
                    result = default;
                    return false;
                }

                var declaringTypeMembers = genericDeclaringType[memberInfo.MemberType];

                for (int i = 0; i < declaringTypeMembers.Count; i++)
                {
                    var genericMember = declaringTypeMembers[i];
                    var template = memberInfo.GenericTemplate ?? memberInfo;

                    if (Equals(genericMember.GenericTemplate, template))
                    {
                        result = (TMember)genericMember;
                        return true;
                    }
                }

                result = default;
                return false;
            }
        }
        extension(IDSharpType type)
        {
            public bool TryMakeGenericRecursive<T>(T replacedTypesProvider, [NotNullWhen(true)] out IDSharpType? result)
                where T : IDSharpGenericReplacedTypesProvider
            {
                if (type.DeclaringType == null && type.GenericTypes.Count == 0)
                {
                    result = null;
                    return false;
                }
                if (type.IsGeneric)
                {
                    return replacedTypesProvider.TryGetReplacedType(type, out result);
                }

                List<IDSharpType> chain = [];
                var declaringType = type;

                while (declaringType != null)
                {
                    chain.Insert(0, declaringType);
                    declaringType = declaringType.DeclaringType;
                }

                IDSharpType? lastFilledType = null;

                for (int i = 0; i < chain.Count; i++)
                {
                    var currentType = chain[i];
                    bool typeWasFoundAtDeclaringType = false;

                    if (declaringType != null &&
                        declaringType != currentType.DeclaringType)
                    {
                        if (declaringType is DSharpGenericType genericType)
                        {
                            currentType = genericType.ChildrenTypes[currentType];
                        }
                        else
                        {
                            var children = declaringType.ChildrenTypes;
                            IDSharpType? newChildType = null;

                            for (int c = 0; c < children.Count; c++)
                            {
                                var child = children[c];

                                if (child.Name == currentType.Name)
                                {
                                    currentType = child;
                                    break;
                                }
                            }
                            
                            currentType = newChildType
                                ?? throw new DSharpException($"Unable to find type \"{currentType.Name}\" at \"{declaringType}\"");
                        }

                        typeWasFoundAtDeclaringType = true;
                    }

                    if (currentType.TryMakeGeneric(replacedTypesProvider, out var newType) ||
                        typeWasFoundAtDeclaringType)
                    {
                        newType ??= currentType;
                        lastFilledType = newType;
                        chain[i] = newType;
                        declaringType = newType;
                    }
                    else
                    {
                        declaringType = currentType;
                    }
                }

                if (lastFilledType != null &&
                    (lastFilledType.GenericTemplate == type ||
                    lastFilledType.GenericTemplate == type.GenericTemplate))
                {
                    result = lastFilledType;
                    return true;
                }

                result = null;
                return false;
            }
            public bool TryMakeGeneric<T>(T replacedTypesProvider, [NotNullWhen(true)] out IDSharpType? result)
                where T : IDSharpGenericReplacedTypesProvider
            {
                IReadOnlyList<IDSharpType> genericParameters;
                IDSharpType template;

                if (type.GenericTemplate == null &&
                    type.GenericTypes.Count > 0)
                {
                    template = type;
                    genericParameters = type.GenericTypes;
                }
                else if (type.GenericTemplate != null &&
                         type.GenericParameters.Count > 0)
                {
                    template = type.GenericTemplate;
                    genericParameters = type.GenericParameters;
                }
                else
                {
                    result = null;
                    return false;
                }

                IDSharpType[]? newGenericParameters = null;
                int settedIndex = -1;

                for (int t = 0; t < genericParameters.Count; t++)
                {
                    var parameterType = genericParameters[t];

                    if (replacedTypesProvider.TryGetReplacedType(parameterType, out var replacedType) ||
                        parameterType.TryMakeGenericRecursive(replacedTypesProvider, out replacedType))
                    {
                        newGenericParameters = new IDSharpType[genericParameters.Count];
                        newGenericParameters[t] = replacedType;
                        settedIndex = t;
                        break;
                    }
                }

                if (newGenericParameters != null)
                {
                    for (int t = 0; t < genericParameters.Count; t++)
                    {
                        if (t != settedIndex)
                        {
                            var parameterType = genericParameters[t];
                            newGenericParameters[t] = replacedTypesProvider.GetReplacedOrOriginal(parameterType);
                        }
                    }

                    result = template.Assembly.MakeGenericType(template, newGenericParameters);
                    return true;
                }

                result = null;
                return false;
            }
        }
    }
}
