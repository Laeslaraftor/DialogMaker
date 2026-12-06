using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpAttributeDataFormatter
    {
        public static void Write(IDSharpAssembly assembly, IDSharpAttributeData attributeData, Stream stream)
        {
            assembly.CreateToken(attributeData.AttributeType).Write(stream);
            stream.Write(attributeData.Constructor != null);

            if (attributeData.Constructor != null)
            {
                assembly.CreateToken(attributeData.Constructor).Write(stream);
                stream.Write(attributeData.ConstructorParameters.Count);

                foreach (var parameter in attributeData.ConstructorParameters)
                {
                    DSharpDataFormatter.WritePresetValue(assembly, parameter, stream);
                }
            }

            stream.Write(attributeData.MemberValues.Count);

            foreach (var info in attributeData.MemberValues)
            {
                assembly.CreateToken(info.Key).Write(stream);
                DSharpDataFormatter.WritePresetValue(assembly, info.Value, stream);
            }
        }
        public static DSharpLazyAttributeData Read(IDSharpAssembly assembly, Stream stream)
        {
            var typeToken = DSharpMetadataToken.Read(stream);
            DSharpMetadataToken? constructorToken = null;
            DSharpPresetValue[] constructorParameters = [];

            if (stream.Read<bool>())
            {
                constructorToken = DSharpMetadataToken.Read(stream);
                var parametersCount = stream.Read<int>();
                constructorParameters = new DSharpPresetValue[parametersCount];

                for (int i = 0; i < parametersCount; i++)
                {
                    constructorParameters[i] = DSharpDataFormatter.ReadPresetValue(assembly, stream);
                }
            }

            var memberValuesCount = stream.Read<int>();
            KeyValuePair<DSharpMetadataToken, DSharpPresetValue>[] memberValues = [];

            if (memberValuesCount > 0)
            {
                memberValues = new KeyValuePair<DSharpMetadataToken, DSharpPresetValue>[memberValuesCount];

                for (int i = 0; i < memberValuesCount; i++)
                {
                    var token = DSharpMetadataToken.Read(stream);
                    var value = DSharpDataFormatter.ReadPresetValue(assembly, stream);

                    memberValues[i] = new(token, value);
                }
            }

            return new(assembly, typeToken, constructorToken, constructorParameters, memberValues);
        }
    }
}
