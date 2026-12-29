namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpParameterWrapperReference(IDSharpAssembly assembly, IDSharpParameterInfo parameter) 
        : IDSharpParameterReference
    {
        public DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Parameter;
        public DSharpMethodParameterMode Mode => parameter.Mode;
        public IDSharpTypeReference TypeReference
        {
            get
            {
                var type = parameter.Type;

                if (type is IDSharpTypeReference reference)
                {
                    return reference;
                }

                return assembly.MembersInfoProvider.GetReference<IDSharpTypeReference>(type);
            }
        }
        public IDSharpAssemblyDescription Assembly => parameter.Assembly;
    }
}
