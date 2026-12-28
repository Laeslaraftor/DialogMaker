using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpMemberFormatter
    {
        public static readonly Dictionary<DSharpMetadataTokenType, Action<IDSharpAssembly, IDSharpMemberInfo, Stream>> Writers = new()
        {
            [DSharpMetadataTokenType.TypeDefinition] = static (a, m, s) => DSharpTypeFormatter.Write(a, (m as IDSharpType) ?? throw new ArgumentException($"Member should be a type, got \"{m}\"", nameof(m)), s),
            [DSharpMetadataTokenType.Field] = static (a, m, s) => DSharpFieldFormatter.Write(a, (m as IDSharpFieldInfo) ?? throw new ArgumentException($"Member should be a field, got \"{m}\"", nameof(m)), s),
            [DSharpMetadataTokenType.Method] = static (a, m, s) => DSharpMethodFormatter.Write(a, (m as IDSharpMethodInfo) ?? throw new ArgumentException($"Member should be a method, got \"{m}\"", nameof(m)), s),
            [DSharpMetadataTokenType.Property] = static (a, m, s) => DSharpPropertyFormatter.Write(a, (m as IDSharpPropertyInfo) ?? throw new ArgumentException($"Member should be a property, got \"{m}\"", nameof(m)), s),
            [DSharpMetadataTokenType.Indexer] = static (a, m, s) => DSharpPropertyFormatter.WriteIndexer(a, (m as IDSharpIndexerInfo) ?? throw new ArgumentException($"Member should be a indexer, got \"{m}\"", nameof(m)), s),
            [DSharpMetadataTokenType.Operator] = static (a, m, s) => DSharpOperatorFormatter.Write(a, (m as IDSharpOperatorInfo) ?? throw new ArgumentException($"Member should be a operator, got \"{m}\"", nameof(m)), s),
            [DSharpMetadataTokenType.Event] = static (a, m, s) => DSharpEventFormatter.Write(a, (m as IDSharpEventInfo) ?? throw new ArgumentException($"Member should be a event, got \"{m}\"", nameof(m)), s),
        };
        public static readonly Dictionary<DSharpMetadataTokenType, Func<IDSharpAssembly, Stream, IDSharpMemberInfo>> Readers = new()
        {
            [DSharpMetadataTokenType.TypeDefinition] = static (a, s) => DSharpTypeFormatter.Read(a, s),
            [DSharpMetadataTokenType.Field] = static (a, s) => DSharpFieldFormatter.Read(a, s),
            [DSharpMetadataTokenType.Method] = static (a, s) => DSharpMethodFormatter.Read(a, s),
            [DSharpMetadataTokenType.Property] = static (a, s) => DSharpPropertyFormatter.Read(a, s),
            [DSharpMetadataTokenType.Indexer] = static (a, s) => DSharpPropertyFormatter.ReadIndexer(a, s),
            [DSharpMetadataTokenType.Operator] = static (a, s) => DSharpOperatorFormatter.Read(a, s),
            [DSharpMetadataTokenType.Event] = static (a, s) => DSharpEventFormatter.Read(a, s),
        };

        public static void WriteAllPairTokens<TKey, TValue>(IDSharpAssembly assembly, IReadOnlyDictionary<TKey, TValue> members, Stream stream)
            where TKey : notnull, IDSharpMemberInfo
            where TValue : IDSharpMemberInfo
        {
            stream.Write(members.Count);

            if (members.Count > 0)
            {
                foreach (var info in members)
                {
                    assembly.CreateToken(info.Key).Write(stream);
                    assembly.CreateToken(info.Value).Write(stream);
                }
            }
        }
        public static KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[] ReadAllPairTokens(Stream stream)
        {
            var pairsCount = stream.Read<int>();

            if (pairsCount == 0)
            {
                return [];
            }

            var pairs = new KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[pairsCount];

            for (int i = 0; i < pairsCount; i++)
            {
                var key = DSharpMetadataToken.Read(stream);
                var value = DSharpMetadataToken.Read(stream);
                pairs[i] = new(key, value);
            }

            return pairs;
        }

        public static void WriteAllTokens(IDSharpAssembly assembly, IReadOnlyList<IDSharpMemberInfo> members, Stream stream)
        {
            stream.Write(members.Count);

            if (members.Count > 0)
            {
                foreach (var member in members)
                {
                    assembly.CreateToken(member).Write(stream);
                }
            }
        }
        public static DSharpMetadataToken[] ReadAllTokens(Stream stream)
        {
            var tokensCount = stream.Read<int>();

            if (tokensCount == 0)
            {
                return [];
            }

            var tokens = new DSharpMetadataToken[tokensCount];

            for (int i = 0; i < tokensCount; i++)
            {
                tokens[i] = DSharpMetadataToken.Read(stream);
            }

            return tokens;
        }

        public static void WriteNullableToken(IDSharpAssembly assembly, IDSharpMemberInfo? memberInfo, Stream stream)
        {
            stream.Write(memberInfo != null);

            if (memberInfo != null)
            {
                assembly.CreateToken(memberInfo).Write(stream);
            }
        }
        public static DSharpMetadataToken? ReadNullableToken(Stream stream)
        {
            if (stream.Read<bool>())
            {
                return DSharpMetadataToken.Read(stream);
            }

            return null;
        }

        public static void Write(IDSharpAssembly assembly, IDSharpMemberInfo memberInfo, Stream stream)
        {
            stream.Write(memberInfo.MemberType);
            stream.Write(memberInfo.Access);
            stream.WriteString(memberInfo.Name);

            DSharpMemberFlags flags = DSharpMemberFlags.None;

            if (memberInfo.IsStatic)
            {
                flags |= DSharpMemberFlags.Static;
            }
            if (memberInfo.IsDeclaration)
            {
                flags |= DSharpMemberFlags.Declaration;
            }
            if (memberInfo.IsUnsafe)
            {
                flags |= DSharpMemberFlags.Unsafe;
            }

            stream.Write(flags);
            WriteNullableToken(assembly, memberInfo.DeclaringType, stream);
            stream.Write(memberInfo.Attributes.Count);

            foreach (var attributeData in memberInfo.Attributes)
            {
                DSharpAttributeDataFormatter.Write(assembly, attributeData, stream);
            }
        }
        public static DSharpMemberFormattedInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            var memberType = stream.Read<DSharpMetadataTokenType>();
            var access = stream.Read<DSharpAccessModifier>();
            var name = stream.ReadString();
            var flags = stream.Read<DSharpMemberFlags>();
            var declaringTypeToken = ReadNullableToken(stream);
            var attributesCount = stream.Read<int>();
            DSharpAttributeData[] attributes = [];

            if (attributesCount > 0)
            {
                attributes = new DSharpAttributeData[attributesCount];

                for (int i = 0; i < attributesCount; i++)
                {
                    attributes[i] = DSharpAttributeDataFormatter.Read(assembly, stream);
                }
            }

            return new(memberType, access, name, flags, declaringTypeToken, attributes);
        }

        public static void WriteAuto(IDSharpAssembly assembly, IDSharpMemberInfo memberInfo, Stream stream)
        {
            if (Writers.TryGetValue(memberInfo.MemberType, out var writer))
            {
                writer(assembly, memberInfo, stream);
                return;
            }

            throw new ArgumentException($"Unable to get writer for \"{memberInfo}\"");
        }
        public static IDSharpMemberInfo ReadAuto(IDSharpAssembly assembly, Stream stream)
        {
            var startPosition = stream.Position;
            var tokenType = stream.Read<DSharpMetadataTokenType>();
            stream.Position = startPosition;

            if (Readers.TryGetValue(tokenType, out var reader))
            {
                return reader(assembly, stream);
            }

            throw new ArgumentException($"Unable to get writer for \"{tokenType}\"");
        }
    }
}
