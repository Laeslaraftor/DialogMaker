namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericParameterInfo(IDSharpParameterInfo genericTemplate, IDSharpGenericMember owner) 
        : IDSharpParameterInfo, IDSharpParameterReference
    {
        public IDSharpGenericMember Owner { get; } = owner;
        public string Name => GenericTemplate.Name;
        public IDSharpType Type => Owner.GetReplacedOrOriginal(GenericTemplate.Type);
        public DSharpMethodParameterMode Mode => GenericTemplate.Mode;
        public DSharpPresetValue? DefaultValue => GenericTemplate.DefaultValue;
        public IDSharpParameterInfo GenericTemplate { get; } = genericTemplate;
        public IDSharpAssembly Assembly => Owner.Assembly;

        IDSharpAssemblyDescription IDSharpReference.Assembly => Owner.Assembly;
        IDSharpTypeReference IDSharpParameterReference.TypeReference
        {
            get
            {
                var type = Type;

                if (type is IDSharpTypeReference reference)
                {
                    return reference;
                }

                return Owner.Assembly.MembersInfoProvider.GetReference<IDSharpTypeReference>(type);
            }
        }
        DSharpMetadataTokenType IDSharpReference.MemberType => DSharpMetadataTokenType.Parameter;


        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.ParameterToString(this);

        #endregion
    }
}
