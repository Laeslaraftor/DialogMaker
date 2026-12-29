namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Result of D# assembly loading
    /// </summary>
    public enum DSharpAssemblyLoadResult
    {
        /// <summary>
        /// Assembly successfully loaded
        /// </summary>
        Success,
        /// <summary>
        /// Assembly with same header already loaded in current context
        /// </summary>
        AssemblyWithSameHeaderAlreadyLoaded,
        /// <summary>
        /// Assembly file not found
        /// </summary>
        FileNotFound,
    }
}
