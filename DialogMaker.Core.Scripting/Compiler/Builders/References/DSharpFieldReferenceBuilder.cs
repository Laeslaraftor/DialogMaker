using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpFieldReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpFieldInfo fieldInfo) 
        : DSharpMemberReferenceBuilder<IDSharpFieldInfo>(referencesProvider, fieldInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Field;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.Write(ReferencesProvider.Owner, this, stream);
    }
}
