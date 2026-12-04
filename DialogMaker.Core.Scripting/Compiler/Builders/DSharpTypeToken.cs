using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// Type token with dynamic index. This type used by builders
    /// </summary>
    public class DSharpTypeToken(DSharpAssemblyReferencesBuilder referencesBuilder, IDSharpMemberReference reference)
    {
        /// <summary>
        /// Assembly that contains current reference
        /// </summary>
        public IDSharpAssembly Assembly => _referencesBuilder.Owner;
        /// <summary>
        /// Type of member that references by current reference
        /// </summary>
        public DSharpMetadataTokenType Type => Reference.MemberType;
        /// <summary>
        /// Reference index inside currentAssembly
        /// </summary>
        public int Index => _referencesBuilder.IndexOf(Reference);
        /// <summary>
        /// Reference for which current token is purposed
        /// </summary>
        public IDSharpMemberReference Reference { get; } = reference;

        private readonly DSharpAssemblyReferencesBuilder _referencesBuilder = referencesBuilder;

        #region Controls

        /// <summary>
        /// Resolve member that references by current reference
        /// </summary>
        /// <returns>References member</returns>
        public IDSharpMemberInfo Resolve() => Reference.Resolve();

        #endregion

        #region Operators

        public static implicit operator DSharpMetadataToken(DSharpTypeToken token) => new(token.Type, token.Index);
        public static implicit operator DSharpTypeToken(DSharpMemberInfoBuilder memberBuilder) => memberBuilder.GetReference().ReferenceToken;

        #endregion
    }
}
