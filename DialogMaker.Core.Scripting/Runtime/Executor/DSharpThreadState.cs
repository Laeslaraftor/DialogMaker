namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// D# thread state
    /// </summary>
    public enum DSharpThreadState
    {
        /// <summary>
        /// Thread not started yet and can be setted up
        /// </summary>
        Unstarted,
        /// <summary>
        /// Now thread is executing
        /// </summary>
        Started,
        /// <summary>
        /// Thread is suspended and wait next method for invocation
        /// </summary>
        Suspended,
        /// <summary>
        /// Thread stopped. This threads cannot be restarted
        /// </summary>
        Stopped
    }
}
