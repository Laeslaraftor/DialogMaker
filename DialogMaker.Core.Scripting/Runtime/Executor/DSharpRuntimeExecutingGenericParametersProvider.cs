using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using DialogMaker.Core.Scripting.Runtime.Generics;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    internal unsafe readonly struct DSharpRuntimeExecutingGenericParametersProvider(DSharpRuntimeInformationProvider typesProvider, DSharpRuntimeMethodInfo* methodInfo, UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> genericParameters)
        : IDSharpGenericReplacedTypesProvider
    {
        public IDSharpAssembly CurrentAssembly { get; } = typesProvider.Assembly;

        private readonly UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> _methodGenericTypes = methodInfo->GenericTypes.Cast<Pointer<DSharpRuntimeTypeInfo>>();

        public bool TryGetReplacedType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result)
        {
            var genericTypes = _methodGenericTypes;
            var currentMetadataToken = genericType.MetadataToken;

            for (int i = 0; i < genericTypes.Length; i++)
            {
                if (genericTypes[i].AsPointer()->MetadataToken == currentMetadataToken)
                {
                    result = (IDSharpType)typesProvider.GetManagedMember(genericParameters[i]);
                    return true;
                }
            }

            //for (int i = 0; i < genericParameters.Length; i++)
            //{
            //    var parameter = genericParameters[i].AsPointer();

            //    if (parameter->MetadataToken == genericType.MetadataToken)
            //    {
            //        result = (IDSharpType)typesProvider.GetManagedMember(parameter);
            //        return true;
            //    }
            //}

            result = null;
            return false;
        }
    }
}
