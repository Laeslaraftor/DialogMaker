using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Parameter information
    /// </summary>
    /// <param name="assembly">Assembly that contains parameter</param>
    public abstract class DSharpParameterInfo(IDSharpAssembly assembly) 
        : IDSharpParameterInfo
    {
        /// <summary>
        /// Assembly that contains current parameter
        /// </summary>
        public IDSharpAssembly Assembly { get; } = assembly;
        public abstract string Name { get; }
        public abstract IDSharpType Type { get; }
        public abstract DSharpMethodParameterMode Mode { get; }
        public abstract DSharpPresetValue? DefaultValue { get; }

        #region Controls

        public override string ToString()
        {
            return $"{Mode.ToString().ToLower()} {Type} {(string.IsNullOrEmpty(Name) ? string.Empty : Name)}{(DefaultValue != null ? " = " + DefaultValue.ToString() : string.Empty)}";
        }

        #endregion

        #region Static

        /// <summary>
        /// Create D# parameter
        /// </summary>
        /// <param name="assembly">D# assembly that contains parameter</param>
        /// <param name="type">Type of value that parameter should stored</param>
        /// <param name="name">Parameter name</param>
        /// <param name="mode">Parameter mode</param>
        /// <param name="defaultValue">Value that will be automatically assigned to parameter when value not provided</param>
        /// <returns></returns>
        public static DSharpParameterInfo Create(IDSharpAssembly assembly, IDSharpType type, string name, DSharpMethodParameterMode mode, DSharpPresetValue? defaultValue = null)
        {
            return new DSharpReadOnlyParameterInfo(assembly, name, type, mode, defaultValue);
        }

        /// <summary>
        /// Read parameter information from stream
        /// </summary>
        /// <param name="assembly">Assembly for finding parameter type by metadata token</param>
        /// <param name="tokensList">Tokens list for parameters that references to types and members by index at tokens list</param>
        /// <param name="stream">Stream for reading</param>
        /// <returns>Parameter information from stream</returns>
        public static DSharpParameterInfo Read(IDSharpAssembly assembly, IReadOnlyList<DSharpMetadataToken>? tokensList, Stream stream)
        {
            return DSharpDataFormatter.ReadParameterInfo(assembly, tokensList, stream);
        }

        #endregion
    }
}
