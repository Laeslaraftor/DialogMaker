namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericField(IDSharpAssembly assembly, IDSharpFieldInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<IDSharpFieldInfo>(assembly, genericTemplate, newDeclaringType), IDSharpFieldInfo
    {
        public IDSharpType FieldType => this.GetReplacedOrOriginal(GenericTemplate.FieldType);
        public bool IsReadOnly => GenericTemplate.IsReadOnly;
        public DSharpPresetValue? RawValue => GenericTemplate.RawValue;
    }
}
