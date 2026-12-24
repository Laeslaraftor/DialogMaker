using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal interface IDSharpGenericReplacedTypesProvider
    {
        public IDSharpAssembly CurrentAssembly { get; }

        public bool TryGetReplacedType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result);
    }
}
