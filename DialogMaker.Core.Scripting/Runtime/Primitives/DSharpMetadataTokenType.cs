using DialogMaker.Core.Scripting.CodeAnalyzer;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Type of type metadata token
    /// </summary>
    [GenerateInformation(EnumValuesInformation.OnlyValues)]
    public enum DSharpMetadataTokenType : byte
    {
        /// <summary>
        /// Invalid token type
        /// </summary>
        Invalid = 0,
        /// <summary>
        /// Type definition metadata
        /// </summary>
        TypeDefinition = 1,
        /// <summary>
        /// Field metadata 
        /// </summary>
        Field = 2,
        /// <summary>
        /// Method metadata
        /// </summary>
        Method = 3,
        /// <summary>
        /// Property metadata
        /// </summary>
        Property = 4,
        /// <summary>
        /// Property metadata
        /// </summary>
        Indexer = 5,
        /// <summary>
        /// Operator metadata
        /// </summary>
        Operator = 6,
        /// <summary>
        /// Event metadata
        /// </summary>
        Event = 7,
        /// <summary>
        /// Parameter/variable metadata
        /// </summary>
        Parameter = 8,
    }
}
