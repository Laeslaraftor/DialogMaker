namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Type attributes
    /// </summary>
    public enum DSharpTypeAttributes : byte
    {
        /// <summary>
        /// Flag that marks type as class
        /// </summary>
        Class,
        /// <summary>
        /// Flag that marks type as struct
        /// </summary>
        Struct,
        /// <summary>
        /// Flag that marks type as enum
        /// </summary>
        Enum,
        /// <summary>
        /// Flag that marks type as interface
        /// </summary>
        Interface,
        /// <summary>
        /// Flag that marks type as delegate
        /// </summary>
        Delegate,
        /// <summary>
        /// Flag that marks type as attribute
        /// </summary>
        Attribute,
    }
}
