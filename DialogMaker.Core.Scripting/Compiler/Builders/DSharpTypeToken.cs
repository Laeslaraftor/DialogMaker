using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// Type token with dynamic index. This type used by builders
    /// </summary>
    public abstract class DSharpTypeToken
    {
        /// <summary>
        /// Assembly that contains current reference
        /// </summary>
        public abstract IDSharpAssembly Assembly { get; }
        /// <summary>
        /// Type of member that references by current reference
        /// </summary>
        public abstract DSharpMetadataTokenType Type { get; }
        /// <summary>
        /// Metadata token mode
        /// </summary>
        public abstract DSharpMetadataTokenMode Mode { get; }
        /// <summary>
        /// Reference or member index inside current assembly
        /// </summary>
        public abstract int Index { get; }

        #region Controls

        /// <summary>
        /// Resolve member that references by current reference
        /// </summary>
        /// <returns>References member</returns>
        public abstract IDSharpMemberInfo Resolve();

        #endregion

        #region Operators

        public static implicit operator DSharpMetadataToken(DSharpTypeToken token) => new(token.Type, token.Mode, false, token.Index);
        public static implicit operator DSharpTypeToken(DSharpMemberInfoBuilder memberBuilder) => new DSharpLocalTypeToken(memberBuilder);

        #endregion
    }
}
