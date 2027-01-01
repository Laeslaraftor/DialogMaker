namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# type or member
    /// </summary>
    public interface IDSharpMemberReference : IDSharpReference
    {
        /// <summary>
        /// Name of referenced type or member
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Resolve D# member by current reference
        /// </summary>
        /// <returns>Member that referenced</returns>
        public IDSharpMemberInfo Resolve();
        /// <summary>
        /// Write reference to stream
        /// </summary>
        /// <param name="stream">Stream for writing current reference</param>
        public void Write(IDSharpAssembly assembly, Stream stream);
    }
}
