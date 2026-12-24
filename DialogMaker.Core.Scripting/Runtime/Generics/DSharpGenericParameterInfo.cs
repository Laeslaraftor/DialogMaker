namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericParameterInfo(IDSharpParameterInfo genericTemplate, IDSharpGenericMember owner) : IDSharpParameterInfo
    {
        public IDSharpGenericMember Owner { get; } = owner;
        public string Name => GenericTemplate.Name;
        public IDSharpType Type => Owner.GetReplacedOrOriginal(GenericTemplate.Type);
        public DSharpMethodParameterMode Mode => GenericTemplate.Mode;
        public DSharpPresetValue? DefaultValue => GenericTemplate.DefaultValue;
        public IDSharpParameterInfo GenericTemplate { get; } = genericTemplate;

        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.ParameterToString(this);

        #endregion
    }
}
