namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# reference to type or member
    /// </summary>
    public interface IDSharpReference
    {
        /// <summary>
        /// Type of referenced member
        /// </summary>
        public DSharpMetadataTokenType MemberType { get; }
        /// <summary>
        /// D# assembly description that contains referenced member
        /// </summary>
        public IDSharpAssemblyDescription Assembly { get; }
    }
}
