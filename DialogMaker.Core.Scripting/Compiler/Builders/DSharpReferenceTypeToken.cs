using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    internal class DSharpReferenceTypeToken(DSharpAssemblyReferencesBuilder referencesBuilder, IDSharpMemberReference reference)
        : DSharpTypeToken
    {
        public override IDSharpAssembly Assembly => _referencesBuilder.Owner;
        public override DSharpMetadataTokenType Type => Reference.MemberType;
        public override DSharpMetadataTokenMode Mode => DSharpMetadataTokenMode.Reference;
        public override int Index => _referencesBuilder.IndexOf(Reference);
        public IDSharpMemberReference Reference { get; } = reference;

        private readonly DSharpAssemblyReferencesBuilder _referencesBuilder = referencesBuilder;

        #region Controls

        public override IDSharpMemberInfo Resolve() => Reference.Resolve();

        #endregion
    }
}
