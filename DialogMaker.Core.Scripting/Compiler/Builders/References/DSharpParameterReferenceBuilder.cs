using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpParameterReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpParameterInfo parameterInfo) 
        : IDSharpParameterReference
    {
        public DSharpMethodParameterMode Mode => parameterInfo.Mode;
        public DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Parameter;
        public IDSharpTypeReference TypeReference
        {
            get
            {
                lock (parameterInfo)
                {
                    var type = parameterInfo.Type;

                    if (field == null || _lastReferenceType != type)
                    {
                        if (referencesProvider.GetReference(type) is not IDSharpTypeReference typeReference)
                        {
                            throw new InvalidOperationException($"Created reference is not type reference for \"{type}\"");
                        }

                        _lastReferenceType = type;
                        field = typeReference;
                    }

                    return field;
                }
            }
        }
        public IDSharpAssemblyDescription Assembly => referencesProvider.Owner;

        private IDSharpType? _lastReferenceType;
    }
}
