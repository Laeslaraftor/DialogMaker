using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpPropertyReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpPropertyInfo propertyInfo)
        : DSharpMemberReferenceBuilder<IDSharpPropertyInfo>(builder, propertyInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Property;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.Write(this, stream);
    }
}
