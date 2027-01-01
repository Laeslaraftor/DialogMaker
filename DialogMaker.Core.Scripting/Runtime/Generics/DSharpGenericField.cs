using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericField(IDSharpGenericMemberRegistration registration, IDSharpFieldInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<IDSharpFieldInfo>(registration, genericTemplate, newDeclaringType), IDSharpFieldInfo
    {
        public IDSharpType FieldType => this.GetReplacedOrOriginal(GenericTemplate.FieldType);
        public bool IsReadOnly => GenericTemplate.IsReadOnly;
        public DSharpPresetValue? RawValue => GenericTemplate.RawValue;

        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.FieldToString(this);

        protected override void WriteAsReference(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.Write(assembly, this, stream);

        #endregion
    }
}
