using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# preset value that can be used for parameters default value or attributes value
    /// </summary>
    /// <param name="member">Accessed static member or type</param>
    /// <param name="callingInfo">Information about calling method that return value</param>
    /// <param name="literalValue">Constant value</param>
    /// <param name="isMethodAsDelegate">Member is delegate and required create delegate</param>
    /// <param name="isEnumValue">Member is enum field</param>
    public class DSharpPresetValue(IDSharpMemberInfo? member, DSharpMethodCallingInfo? callingInfo, DSharpLiteralValue? literalValue, bool isMethodAsDelegate, bool isEnumValue)
    {
        public DSharpPresetValue(IDSharpFieldInfo enumField)
            : this(enumField, null, null, false, true)
        {
            if (!enumField.IsStatic && enumField.DeclaringType?.ObjectType != DSharpObjectType.Enum)
            {
                throw new DSharpException("Provided field is not enum field");
            }
        }
        public DSharpPresetValue(IDSharpMemberInfo member, bool IsMethodAsDelegate = false)
            : this(member, null, null, IsMethodAsDelegate, false)
        {
        }
        public DSharpPresetValue(DSharpLiteralValue literalValue)
            : this(null, null, literalValue, false, false)
        {
        }
        public DSharpPresetValue(DSharpMethodCallingInfo callingInfo)
            : this(null, callingInfo, null, false, false)
        {
        }

        /// <summary>
        /// Is null preset value
        /// </summary>
        public bool IsNull => LiteralValue?.IsNull == true;
        /// <summary>
        /// Accessed static member or type
        /// </summary>
        public IDSharpMemberInfo? Member { get; } = member;
        /// <summary>
        /// Information about calling method that return value
        /// </summary>
        public DSharpMethodCallingInfo? CallingInfo { get; } = callingInfo;
        /// <summary>
        /// Constant value
        /// </summary>
        public DSharpLiteralValue? LiteralValue { get; } = literalValue;
        /// <summary>
        /// Member is delegate and required create delegate
        /// </summary>
        public bool IsMethodAsDelegate { get; } = isMethodAsDelegate;
        /// <summary>
        /// Member is enum field
        /// </summary>
        public bool IsEnumValue { get; } = isEnumValue;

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
    }
}
