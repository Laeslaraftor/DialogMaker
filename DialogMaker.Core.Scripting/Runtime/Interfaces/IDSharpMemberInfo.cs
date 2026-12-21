namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# member
    /// </summary>
    public interface IDSharpMemberInfo
    {
        /// <summary>
        /// Assembly that contains current member
        /// </summary>
        public IDSharpAssembly Assembly { get; }
        /// <summary>
        /// Token for referencing to current member
        /// </summary>
        public DSharpMetadataToken MetadataToken { get; }
        /// <summary>
        /// Type of current member
        /// </summary>
        public DSharpMetadataTokenType MemberType { get; }
        /// <summary>
        /// Name of member
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// Type that declares current member
        /// </summary>
        public IDSharpType? DeclaringType { get; }
        /// <summary>
        /// Access modifier of current member
        /// </summary>
        public DSharpAccessModifier Access { get; }
        /// <summary>
        /// Is static member. Static members can be accessed without object instance
        /// </summary>
        public bool IsStatic { get; }
        /// <summary>
        /// This flag indicates that current member requiers implementation
        /// </summary>
        public bool IsDeclaration { get; }
        /// <summary>
        /// Is member unsafe. Unsafe member can works with pointers
        /// </summary>
        public bool IsUnsafe { get; }
        /// <summary>
        /// List of attributes that attached to current member
        /// </summary>
        public IReadOnlyList<IDSharpAttributeData> Attributes { get; }
        /// <summary>
        /// Generic member that replaced by current
        /// </summary>
        public IDSharpMemberInfo? GenericTemplate { get; }
    }
}
