using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpPropertyReferenceBuilder(IDSharpPropertyInfo propertyInfo)
        : DSharpMemberReferenceBuilder<IDSharpPropertyInfo>(propertyInfo)
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Property;
    }
}
