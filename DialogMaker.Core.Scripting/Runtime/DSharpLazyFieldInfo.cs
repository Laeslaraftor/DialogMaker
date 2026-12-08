using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyFieldInfo(IDSharpAssembly assembly, DSharpFieldFormattedInfo fieldInfo) 
        : DSharpFieldInfo(assembly, fieldInfo.MemberInfo)
    {
        public override IDSharpType FieldType
        {
            get
            {
                field ??= Assembly.GetMember<IDSharpType>(fieldInfo.FieldTypeToken);
                return field;
            }
        }
        public override bool IsReadOnly { get; } = fieldInfo.IsReadOnly;
        public override DSharpPresetValue? RawValue { get; } = fieldInfo.RawValue;
    }
}
