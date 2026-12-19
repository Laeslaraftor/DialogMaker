using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpLocalMemberReferenceBuilder(DSharpAssemblyReferencesBuilder builder, IDSharpMemberInfo memberInfo)
        : DSharpMemberReferenceBuilder<IDSharpMemberInfo>(builder, memberInfo)
    {
        public override DSharpMetadataTokenType MemberType => Member.MemberType;

        protected override void WriteImpl(Stream stream) => throw new InvalidOperationException($"Cannot write local reference");
    }
}
