namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// D# object attributes
    /// </summary>
    [Flags]
    public enum DSharpObjectAttributes : byte
    {
        /// <summary>
        /// Empty attribute
        /// </summary>
        None = 0,
        /// <summary>
        /// Object stores in buffer (for value types)
        /// </summary>
        StoredInBuffer = 1 << 1,
        /// <summary>
        /// Object stores in heap (for reference types)
        /// </summary>
        StoredInHeap = 1 << 2,
        /// <summary>
        /// Object is array (<c>string</c> also counts as array)
        /// </summary>
        Array = 1 << 3,
        /// <summary>
        /// Object is <c>string</c>
        /// </summary>
        String = 1 << 4,
        /// <summary>
        /// Object initialized
        /// </summary>
        Initialized = 1 << 5,
        /// <summary>
        /// Object whose data exists outside D# scope.
        /// Pointer to data contains in <see cref="DSharpObject.LockInfo"/>,
        /// it means that this object can not be locked
        /// </summary>
        RedirectData = 1 << 6,
        /// <summary>
        /// Lifecycle of this object was controls by user D# object handler.
        /// It means that object cannot be cleared by D# GC and should be ignored
        /// </summary>
        DotnetLifecycle = 1 << 7
    }
}
