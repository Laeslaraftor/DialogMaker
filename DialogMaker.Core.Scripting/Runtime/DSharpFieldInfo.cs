using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# field information
    /// </summary>
    /// <param name="assembly">D# assembly that contains current field</param>
    /// <param name="memberInfo">Information about field as member</param>
    public abstract class DSharpFieldInfo(IDSharpAssembly assembly, DSharpMemberFormattedInfo memberInfo) 
        : DSharpMemberInfo(assembly, memberInfo), IDSharpFieldInfo
    {
        public abstract IDSharpType FieldType { get; }
        public abstract bool IsReadOnly { get; }
        public abstract DSharpPresetValue? RawValue { get; }
    }
}
