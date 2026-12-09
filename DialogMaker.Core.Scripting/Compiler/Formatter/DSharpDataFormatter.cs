using DialogMaker.Core.Scripting.Runtime;
using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpDataFormatter
    {
        public static void WriteNullablePresetValue(IDSharpAssembly assembly, DSharpPresetValue? presetValue, Stream stream)
        {
            stream.Write(presetValue != null);

            if (presetValue != null)
            {
                WritePresetValue(assembly, presetValue, stream);
            }
        }
        public static DSharpPresetValue? ReadNullablePresetValue(IDSharpAssembly assembly, Stream stream, bool createInstance = true)
        {
            if (stream.Read<bool>())
            {
                return ReadPresetValue(assembly, stream, createInstance);
            }

            return null;
        }

        public static void WritePresetValue(IDSharpAssembly assembly, DSharpPresetValue presetValue, Stream stream)
        {
            if (presetValue.LiteralValue != null)
            {
                stream.Write(DSharpPresetValueType.LiteralValue);
                presetValue.LiteralValue.Value.Write(stream);
            }
            else if (presetValue.Member != null)
            {
                if (presetValue.IsEnumValue)
                {
                    stream.Write(DSharpPresetValueType.EnumField);
                }
                else if (presetValue.IsMethodAsDelegate)
                {
                    stream.Write(DSharpPresetValueType.MethodAsDelegate);
                }
                else
                {
                    throw new ArgumentException($"Invalid preset value: {presetValue}", nameof(presetValue));
                }

                var token = assembly.CreateToken(presetValue.Member);
                token.Write(stream);
            }
            else if (presetValue.CallingInfo != null)
            {
                stream.Write(DSharpPresetValueType.CallingInfo);
                presetValue.CallingInfo.Write(assembly, stream);
            }
            else
            {
                throw new ArgumentException($"Invalid preset value: {presetValue}", nameof(presetValue));
            }
        }
        public static DSharpPresetValue ReadPresetValue(IDSharpAssembly assembly, Stream stream, bool createInstance = true)
        {
            var type = stream.Read<DSharpPresetValueType>();

            if (type == DSharpPresetValueType.LiteralValue)
            {
                return createInstance ? DSharpPresetValue.Create(DSharpLiteralValue.Read(stream)) : null!;
            }
            else if (type == DSharpPresetValueType.EnumField)
            {
                var memberToken = DSharpMetadataToken.Read(stream);
                return createInstance ? new DSharpLazyMemberPresetValue(assembly, memberToken, false, true) : null!;
            }
            else if (type == DSharpPresetValueType.MethodAsDelegate)
            {
                var memberToken = DSharpMetadataToken.Read(stream);
                return createInstance ? new DSharpLazyMemberPresetValue(assembly, memberToken, true, false) : null!;
            }
            else if (type == DSharpPresetValueType.CallingInfo)
            {
                return createInstance ? DSharpPresetValue.Create(DSharpMethodCallingInfo.Read(assembly, stream)) : null!;
            }

            throw new InvalidDataException($"Invalid preset value type: {type}");
        }

        public static void WriteAllParameterInfo(IDSharpAssembly assembly, IReadOnlyList<IDSharpParameterInfo> parameters, Stream stream)
        {
            stream.Write(parameters.Count);

            if (parameters.Count > 0)
            {
                foreach (var parameter in parameters)
                {
                    WriteParameterInfo(assembly, parameter, stream);
                }
            }
        }
        public static IDSharpParameterInfo[] ReadAllParameterInfo(IDSharpAssembly assembly, Stream stream)
        {
            int count = stream.Read<int>();

            if (count == 0)
            {
                return [];
            }

            var parameters = new IDSharpParameterInfo[count];

            for (int i = 0; i < count; i++)
            {
                parameters[i] = ReadParameterInfo(assembly, stream);
            }

            return parameters;
        }

        public static void WriteParameterInfo(IDSharpAssembly assembly, IDSharpParameterInfo parameter, Stream stream)
        {
            assembly.CreateToken(parameter.Type).Write(stream);
            stream.Write(parameter.Mode);
            WriteNullablePresetValue(assembly, parameter.DefaultValue, stream);
            stream.WriteString(parameter.Name);
        }
        public static DSharpLazyParameterInfo ReadParameterInfo(IDSharpAssembly assembly, Stream stream)
        {
            var typeToken = DSharpMetadataToken.Read(stream);
            var mode = stream.Read<DSharpMethodParameterMode>();
            DSharpPresetValue? defaultValue = ReadNullablePresetValue(assembly, stream);
            var name = stream.ReadString();

            return new(assembly, name, typeToken, mode, defaultValue);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RuntimeParameterInfo ReadParameterInfoForRuntime(IDSharpAssembly assembly, Stream stream)
        {
            var typeToken = DSharpMetadataToken.Read(stream);
            var mode = stream.Read<DSharpMethodParameterMode>();
            ReadNullablePresetValue(assembly, stream, false);
            var name = stream.ReadString();

            return new(typeToken, mode, name);
        }

        public static void WriteCallingInfo(IDSharpAssembly assembly, DSharpMethodCallingInfo callingInfo, Stream stream)
        {
            assembly.CreateToken(callingInfo.Callable).Write(stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, callingInfo.Parameters, stream);
            DSharpMemberFormatter.WriteAllPairTokens(assembly, callingInfo.GenericParameters, stream);
        }
        public static DSharpLazyMethodCallingInfo ReadCallingInfo(IDSharpAssembly assembly, Stream stream)
        {
            var callableToken = DSharpMetadataToken.Read(stream);
            var parameterTypeTokens = DSharpMemberFormatter.ReadAllTokens(stream);
            var genericParameterTokens = DSharpMemberFormatter.ReadAllPairTokens(stream);

            return new DSharpLazyMethodCallingInfo(assembly, callableToken, parameterTypeTokens, genericParameterTokens);
        }

        public record struct RuntimeParameterInfo(DSharpMetadataToken TypeToken, DSharpMethodParameterMode Mode, string Name);
    }
}
