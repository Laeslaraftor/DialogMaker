namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Type of object
    /// </summary>
    public enum DSharpObjectType : byte
    {
        /// <summary>
        /// <inheritdoc cref="DSharpTypeAttributes.Class"/>
        /// </summary>
        Class = DSharpTypeAttributes.Class,
        /// <summary>
        /// <inheritdoc cref="DSharpTypeAttributes.Struct"/>
        /// </summary>
        Struct = DSharpTypeAttributes.Struct,
        /// <summary>
        /// <inheritdoc cref="DSharpTypeAttributes.Enum"/>
        /// </summary>
        Enum = DSharpTypeAttributes.Enum,
        /// <summary>
        /// <inheritdoc cref="DSharpTypeAttributes.Interface"/>
        /// </summary>
        Interface = DSharpTypeAttributes.Interface,
        /// <summary>
        /// <inheritdoc cref="DSharpTypeAttributes.Interface"/>
        /// </summary>
        Delegate = DSharpTypeAttributes.Delegate,
        /// <summary>
        /// <inheritdoc cref="DSharpTypeAttributes.Attribute"/>
        /// </summary>
        Attribute = DSharpTypeAttributes.Attribute
    }
}
