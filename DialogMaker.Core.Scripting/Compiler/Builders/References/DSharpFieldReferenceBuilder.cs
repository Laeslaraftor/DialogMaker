using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpFieldReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpFieldInfo fieldInfo) 
        : DSharpMemberReferenceBuilder<IDSharpFieldInfo>(builder, fieldInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Field;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.Write(this, stream);
    }
}
