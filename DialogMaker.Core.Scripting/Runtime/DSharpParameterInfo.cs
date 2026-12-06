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
        /// Write parameter information to stream
        /// </summary>
        /// <param name="stream">Stream to writing parameter information</param>
        /// <param name="parameter">Parameter that will be wrote</param>
        /// <param name="writeName">Should write parameter name</param>
        public static void Write(IDSharpAssembly assembly, IDSharpParameterInfo parameter, Stream stream)
        {
            DSharpDataFormatter.WriteParameterInfo(assembly, parameter, stream);
        }
        /// <summary>
        /// Read parameter information from stream
        /// </summary>
        /// <param name="stream">Stream for reading</param>
        /// <param name="assembly">Assembly for finding parameter type by metadata token</param>
        /// <returns>Parameter information from stream</returns>
        public static DSharpParameterInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            return DSharpDataFormatter.ReadParameterInfo(assembly, stream);
        }

        #endregion
    }
}
