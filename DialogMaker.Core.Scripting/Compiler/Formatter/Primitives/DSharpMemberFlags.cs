namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// D# member flags
    /// </summary>
    [Flags]
    public enum DSharpMemberFlags : byte
    {
        /// <summary>
        /// Empty flag
        /// </summary>
        None = 0,
        /// <summary>
        /// Flag that marks member as static
        /// </summary>
        Static = 1 << 0,
        /// <summary>
        /// Flag that marks member as declaration which have no implementation
        /// </summary>
        Declaration = 1 << 1,
        /// <summary>
        /// Flag that marks member as unsafe
        /// </summary>
        Unsafe = 1 << 2
    }
}
