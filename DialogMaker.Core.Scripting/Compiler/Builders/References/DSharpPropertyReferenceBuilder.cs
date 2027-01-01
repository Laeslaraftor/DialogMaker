using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpPropertyReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpPropertyInfo propertyInfo)
        : DSharpMemberReferenceBuilder<IDSharpPropertyInfo>(referencesProvider, propertyInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Property;

        protected override void WriteImpl(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.Write(assembly, this, stream);
    }
}
