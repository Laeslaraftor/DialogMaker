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
        /// Index of generic declaration. 
        /// Generic type can have same names, so searching by name not working properly for it.
        /// For normal types this property returns <c>-1</c>
        /// </summary>
        /// <remarks>
        /// Example: <c>DeclaringType.GenericTypes[GenericIndex]</c>
        /// </remarks>
        public int GenericIndex { get; }
        /// <summary>
        /// Type template that used for creating generic type
        /// </summary>
        public IDSharpTypeReference? GenericTemplate { get; }
        /// <summary>
        /// Collection of references to D# types that should fill type generics
        /// </summary>
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters { get; }
    }
}
