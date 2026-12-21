using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal static class DSharpGenericExtensions
    {
        extension(IDSharpGenericMember genericMember)
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public IDSharpType? GetReplacedOrOriginalNullable(IDSharpType? genericType)
            {
                if (genericType == null)
                {
                    return null;
                }

                return genericMember.GetReplacedOrOriginal(genericType);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public IDSharpType GetReplacedOrOriginal(IDSharpType genericType)
            {
                if (genericMember.TryGetReplacedType(genericType, out var replacedType) ||
                    genericType.TryMakeGenericRecursive(genericMember, out replacedType))
                {
                    return replacedType;
                }

                return genericType;
            }
        }
        extension(IDSharpType type)
        {
            public bool TryMakeGenericRecursive(IDSharpGenericMember from, [NotNullWhen(true)] out IDSharpType? result)
            {
                if (type.DeclaringType == null && type.GenericTypes.Count == 0)
                {
                    result = null;
                    return false;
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

                    if (declaringType != null &&
                        declaringType != currentType.DeclaringType)
                    {
                        if (declaringType is DSharpGenericType genericType)
                        {
                            currentType = genericType.ChildrenTypes[currentType];
                        }
                        else
                        {
                            currentType = currentType.ChildrenTypes.First(t => t.Name == currentType.Name);
                        }
                    }

                    if (currentType.TryMakeGeneric(from, out var newType))
                    {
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
            public bool TryMakeGeneric(IDSharpGenericMember from, [NotNullWhen(true)] out IDSharpType? result)
            {
                if (type.GenericTemplate == null ||
                    type.GenericParameters.Count == 0)
                {
                    result = null;
                    return false;
                }

                var genericParameters = type.GenericParameters;
                IDSharpType[]? newGenericParameters = null;
                int settedIndex = -1;

                for (int t = 0; t < genericParameters.Count; t++)
                {
                    var parameterType = genericParameters[t];

                    if (from.TryGetReplacedType(parameterType, out var replacedType) ||
                        parameterType.TryMakeGenericRecursive(from, out replacedType))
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
                            newGenericParameters[t] = from.GetReplacedOrOriginal(parameterType);
                        }
                    }

                    result = from.Assembly.MakeGenericType(type.GenericTemplate, newGenericParameters);
                    return true;
                }

                result = null;
                return false;
            }
        }
    }
}
