using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using DialogMaker.Core.Scripting.Runtime.Generics;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    internal readonly struct DSharpRuntimeExecutingGenericParametersProvider(DSharpRuntimeInformationProvider typesProvider, UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> genericParameters)
        : IDSharpGenericReplacedTypesProvider
    {
        public IDSharpAssembly CurrentAssembly { get; } = typesProvider.Assembly;

        public unsafe bool TryGetReplacedType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result)
        {
            for (int i = 0; i < genericParameters.Length; i++)
            {
                var parameter = genericParameters[i].AsPointer();

                if (parameter->MetadataToken == genericType.MetadataToken)
                {
                    result = (IDSharpType)typesProvider.GetManagedMember(parameter);
                    return true;
                }
            }

            result = null;
            return false;
        }
    }
}
