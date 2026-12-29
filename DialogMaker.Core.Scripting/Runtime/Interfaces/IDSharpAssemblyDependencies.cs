namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# assembly dependencies information
    /// </summary>
    public interface IDSharpAssemblyDependencies : IReadOnlyList<IDSharpAssemblyDescription>
    {
        /// <summary>
        /// List of all D# assemblies from which current is dependence
        /// </summary>
        public IReadOnlyList<IDSharpAssemblyDescription> Main { get; }
        /// <summary>
        /// List of all D# assemblies that automatically counts as dependencies.
        /// This assemblies recusively taken from dependencies of main dependencies
        /// </summary>
        public IReadOnlyList<IDSharpAssemblyDescription> Secondary { get; }
    }
}
