namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Information about <c>System.Enum</c> type
    /// </summary>
    public class DSharpEnumType(IDSharpType type)
    {
        /// <summary>
        /// Enum type
        /// </summary>
        public IDSharpType Type { get; } = type;

        #region Static

        /// <summary>
        /// Create information about <c>System.Enum</c> type
        /// </summary>
        /// <param name="assembly">Assembly for searching enum type</param>
        /// <returns>Information about <c>System.Enum</c> type</returns>
        public static DSharpEnumType Create(IDSharpAssembly assembly)
        {
            var type = assembly.GetType(DSharpBuildInTypes.Extra.Enum);

            return new(type);
        }

        #endregion
    }
}
