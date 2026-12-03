namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# parameter
    /// </summary>
    public interface IDSharpParameterReference : IDSharpReference
    {
        /// <summary>
        /// Referenced parameter mode
        /// </summary>
        public DSharpMethodParameterMode Mode { get; }
        /// <summary>
        /// Type of value that contains in referenced parameter
        /// </summary>
        public IDSharpTypeReference TypeReference { get; }
    }
}
