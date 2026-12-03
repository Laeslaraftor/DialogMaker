namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interfaces of reference to D# type
    /// </summary>
    public interface IDSharpTypeReference : IDSharpTypeContainedMemberReference
    {
        /// <summary>
        /// Namespace that contains referenced type
        /// </summary>
        public string? Namespace { get; }
        /// <summary>
        /// Amount of generic types that referenced type have
        /// </summary>
        public int GenericTypesCount { get; }
        /// <summary>
        /// Collection of references to D# types that should fill type generics
        /// </summary>
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters { get; }
    }
}
