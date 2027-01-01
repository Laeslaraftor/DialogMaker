using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpLocalMemberReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpMemberInfo memberInfo)
        : DSharpMemberReferenceBuilder<IDSharpMemberInfo>(referencesProvider, memberInfo)
    {
        public override DSharpMetadataTokenType MemberType => Member.MemberType;

        protected override void WriteImpl(IDSharpAssembly assembly, Stream stream) => throw new InvalidOperationException($"Cannot write local reference to \"{Member}\"");
    }
}
