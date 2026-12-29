namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Description of D# assembly
    /// </summary>
    public interface IDSharpAssemblyDescription
    {
        /// <summary>
        /// Name of describing D# assembly
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// Version of describing D# assembly
        /// </summary>
        public DSharpAssemblyVersion Version { get; }

        /// <summary>
        /// Resolve describing D# assembly
        /// </summary>
        /// <returns>D# assembly that satisfy to current description</returns>
        public IDSharpAssembly Resolve();
    }
}
