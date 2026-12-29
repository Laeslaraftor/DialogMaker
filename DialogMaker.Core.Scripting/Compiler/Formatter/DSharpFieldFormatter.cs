using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpFieldFormatter
    {
        public static void Write(IDSharpAssembly assembly, IDSharpFieldInfo fieldInfo, Stream stream)
        {
            DSharpMemberFormatter.Write(assembly, fieldInfo, stream);
            assembly.CreateToken(fieldInfo.FieldType).Write(stream);
            stream.Write(fieldInfo.IsReadOnly);
            DSharpDataFormatter.WriteNullablePresetValue(assembly, fieldInfo.RawValue, stream);
        }
        public static DSharpLazyFieldInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            var memberInfo = DSharpMemberFormatter.Read(assembly, stream);
            var fieldTypeToken = DSharpMetadataToken.Read(stream);
            var isReadOnly = stream.Read<bool>();
            var rawValue = DSharpDataFormatter.ReadNullablePresetValue(assembly, stream);

            return new(assembly, new(memberInfo, fieldTypeToken, isReadOnly, rawValue));
        }
    }
}
