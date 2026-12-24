using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal readonly struct DSharpMethodGenericReplacedTypes(IDSharpAssembly assembly, IDSharpMethodInfo methodInfo, IReadOnlyList<IDSharpType> newTypes)
        : IDSharpGenericReplacedTypesProvider
    {
        public IDSharpAssembly CurrentAssembly { get; } = assembly;

        public bool TryGetReplacedType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result)
        {
            var index = methodInfo.GenericParameters.IndexOf(genericType);

            if (0 >= index && index < newTypes.Count)
            {
                result = newTypes[index];
                return true;
            }

            result = null;
            return false;
        }
    }
}
