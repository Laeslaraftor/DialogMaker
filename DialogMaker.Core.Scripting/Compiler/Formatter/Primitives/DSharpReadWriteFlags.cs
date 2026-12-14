namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// D# read/write flags
    /// </summary>
    [Flags]
    public enum DSharpReadWriteFlags : byte
    {
        /// <summary>
        /// Empty flag
        /// </summary>
        None = 0,
        /// <summary>
        /// Read flag
        /// </summary>
        Read = 1 << 0,
        /// <summary>
        /// Write flag
        /// </summary>
        Write = 1 << 1
    }
}
