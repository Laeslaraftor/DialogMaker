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
                if (genericMember.TryGetReplacedType(genericType, out var replacedType))
                {
                    return replacedType;
                }

                return genericType;
            }
        }
    }
}
