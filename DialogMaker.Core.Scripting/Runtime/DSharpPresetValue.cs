using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# preset value that can be used for parameters default value or attributes value
    /// </summary>
    public abstract class DSharpPresetValue
    {
        /// <summary>
        /// Is null preset value
        /// </summary>
        public bool IsNull => LiteralValue?.IsNull == true;
        /// <summary>
        /// Accessed static member or type
        /// </summary>
        public abstract IDSharpMemberInfo? Member { get; }
        /// <summary>
        /// Information about calling method that return value
        /// </summary>
        public abstract DSharpMethodCallingInfo? CallingInfo { get; }
        /// <summary>
        /// Constant value
        /// </summary>
        public abstract DSharpLiteralValue? LiteralValue { get; }
        /// <summary>
        /// Member is delegate and required create delegate
        /// </summary>
        public abstract bool IsMethodAsDelegate { get; }
        /// <summary>
        /// Member is enum field
        /// </summary>
        public abstract bool IsEnumValue { get; }

        /// <summary>
        /// Get type that returns current preset value
        /// </summary>
        /// <param name="assembly">Assembly for searching some types</param>
        /// <returns>Type of value that returns by current preset value</returns>
        /// <exception cref="DSharpException">Unable to get type for literal</exception>
        /// <exception cref="DSharpException">Unable to get return type</exception>
        public IDSharpType GetReturnType(IDSharpAssembly assembly)
        {
            if (Member is IDSharpType)
            {
                return assembly.GetType(DSharpBuildInTypes.Extra.Type);
            }
            if (IsEnumValue)
            {
                if (Member is IDSharpFieldInfo field)
                {
                    return field.FieldType;
                }

                throw new DSharpException($"Provided member is not field: \"{Member}\"");
            }
            if (IsMethodAsDelegate)
            {
                if (Member is not IDSharpMethodInfo method)
                {
                    throw new DSharpException("Delegate value requires method");
                }
                if (assembly is not DSharpAssemblyBuilder assemblyBuilder)
                {
                    throw new DSharpException("Delegate value requires assembly builder");
                }

                return method.GetDelegateType(assemblyBuilder);
            }
            else if (LiteralValue != null)
            {
                if (DSharpBuildInTypes.TryGetType(assembly, LiteralValue.Value.Type.ToToken(), out var type))
                {
                    return type;
                }

                throw new DSharpException($"Unable to get type for literal: \"{LiteralValue}\"");
            }
            else if (Member != null && Member.TryGetReturnType(out var returnType))
            {
                return returnType;
            }

            throw new DSharpException("Unable to get return type");
        }

        /// <summary>
        /// Write current preset value to provided stream
        /// </summary>
        /// <param name="assembly">Assembly for creating references to types</param>
        /// <param name="stream">Stream for writing preset value to it</param>
        public void Write(IDSharpAssembly assembly, Stream stream)
        {
            DSharpDataFormatter.WritePresetValue(assembly, this, stream);
        }

        #region Static

        /// <summary>
        /// Create enum field preset value
        /// </summary>
        /// <param name="enumField">Enum field as preset value</param>
        /// <returns>Enum field preset value</returns>
        public static DSharpPresetValue Create(IDSharpFieldInfo enumField)
        {
            return new DSharpReadOnlyPresetValue(enumField);
        }
        /// <summary>
        /// Create member preset value
        /// </summary>
        /// <param name="member">Static member as preset value</param>
        /// <param name="isMethodAsDelegate">Method is delegate and return it as delegate</param>
        /// <returns>Static member preset value</returns>
        public static DSharpPresetValue Create(IDSharpMemberInfo member, bool isMethodAsDelegate = false)
        {
            return new DSharpReadOnlyPresetValue(member, isMethodAsDelegate);
        }
        /// <summary>
        /// Create literal value preset value
        /// </summary>
        /// <param name="literalValue">Literal value as preset value</param>
        /// <returns>Literal value preset value</returns>
        public static DSharpPresetValue Create(DSharpLiteralValue literalValue)
        {
            return new DSharpReadOnlyPresetValue(literalValue);
        }
        /// <summary>
        /// Create calling preset value
        /// </summary>
        /// <param name="callingIndo">Callable calling as preset value</param>
        /// <returns>Calling preset value</returns>
        public static DSharpPresetValue Create(DSharpMethodCallingInfo callingIndo)
        {
            return new DSharpReadOnlyPresetValue(callingIndo);
        }

        /// <summary>
        /// Read preset value from provided stream
        /// </summary>
        /// <param name="assembly">Assembly for resolving types</param>
        /// <param name="stream">Stream from which preset value will be read</param>
        /// <returns>Preset value from stream</returns>
        public static DSharpPresetValue Read(IDSharpAssembly assembly, Stream stream)
        {
            return DSharpDataFormatter.ReadPresetValue(assembly, stream);
        }

        #endregion
    }
}
