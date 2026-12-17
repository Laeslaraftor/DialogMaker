namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# metadata token mode
    /// </summary>
    public enum DSharpMetadataTokenMode : byte
    {
        /// <summary>
        /// Local metadata token directly points to member at current assembly
        /// </summary>
        Local,
        /// <summary>
        /// Metadata token point to member reference that stored at current assembly
        /// </summary>
        Reference
    }
}
