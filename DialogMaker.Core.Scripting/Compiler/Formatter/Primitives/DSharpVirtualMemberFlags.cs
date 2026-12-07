namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// D# virtual members flags
    /// </summary>
    [Flags]
    public enum DSharpVirtualMemberFlags : byte
    {
        /// <summary>
        /// Empty flag
        /// </summary>
        None = 0,
        /// <summary>
        /// Flag that marks member as abstract
        /// </summary>
        Abstract = 1 << 0,
        /// <summary>
        /// Flag that marks member as virtual
        /// </summary>
        Virtual = 1 << 1,
        /// <summary>
        /// Flag that marks member as sealed
        /// </summary>
        Sealed = 1 << 2,
    }
}
