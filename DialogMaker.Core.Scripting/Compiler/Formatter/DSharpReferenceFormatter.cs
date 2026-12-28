using DialogMaker.Core.Scripting.Runtime;
using DialogMaker.Core.Scripting.Runtime.References;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpReferenceFormatter
    {
        public static void WriteBase(IDSharpReference reference, Stream stream)
        {
            stream.Write(reference.MemberType);
            stream.WriteString(reference.AssemblyName);
        }
        public static void Write(IDSharpTypeContainedMemberReference reference, Stream stream)
        {
            WriteBase(reference, stream);
            stream.WriteString(reference.Name);
            WriteNullableType(reference.DeclaringTypeReference, stream);
        }

        public static void WriteNullableType(IDSharpTypeReference? reference, Stream stream)
        {
            stream.Write(reference != null);

            if (reference != null)
            {
                WriteType(reference, stream);
            }
        }
        public static void WriteAllTypes(IReadOnlyList<IDSharpTypeReference>? references, Stream stream)
        {
            if (references == null || references.Count == 0)
            {
                stream.Write(0);
                return;
            }

            stream.Write(references.Count);

            for (int i = 0; i < references.Count; i++)
            {
                WriteType(references[i], stream);
            }
        }
        public static void WriteType(IDSharpTypeReference reference, Stream stream)
        {
            Write(reference, stream);
            stream.WriteNullableString(reference.Namespace);
            stream.Write(reference.GenericTypesCount);
            WriteAllTypes(reference.GenericParameters, stream);
        }

        public static void WriteAllParameters(IReadOnlyList<IDSharpParameterReference> references, Stream stream)
        {
            stream.Write(references.Count);

            for (int i = 0; i < references.Count; i++)
            {
                WriteParameter(references[i], stream);
            }
        }
        public static void WriteParameter(IDSharpParameterReference reference, Stream stream)
        {
            WriteBase(reference, stream);
            stream.Write(reference.Mode);
            WriteType(reference.TypeReference, stream);
        }

        public static void WriteParameterized(IDSharpParameterizedMemberReference reference, Stream stream)
        {
            Write(reference, stream);
            WriteAllParameters(reference.Parameters, stream);
        }
        public static void WriteMethod(IDSharpMethodReference reference, Stream stream)
        {
            WriteParameterized(reference, stream);
            stream.Write(reference.GenericParametersCount);
        }
        public static void WriteOperator(IDSharpOperatorReference reference, Stream stream)
        {
            WriteParameterized(reference, stream);
            stream.Write(reference.OperatorType);
            stream.WriteNullable(reference.BinaryOperator);
            stream.WriteNullable(reference.UnaryOperator);
        }

        public static IDSharpTypeContainedMemberReference Read(IDSharpAssembly assembly, Stream stream)
        {
            var member = ReadMember(assembly, stream);

            return member.MemberType switch 
            { 
                DSharpMetadataTokenType.Invalid => throw new InvalidDataException($"Invalid metadat token type: {member.MemberType}"),
                DSharpMetadataTokenType.TypeDefinition => ReadType(assembly, member, stream),
                DSharpMetadataTokenType.Method => ReadMethod(assembly, member, stream),
                DSharpMetadataTokenType.Indexer => ReadParameterized(assembly, member, stream),
                DSharpMetadataTokenType.Operator => ReadOperator(assembly, member, stream),
                _ => new DSharpTypeContainedMemberReference(assembly, member)
            };
        }

        private static DSharpTypeContainedMemberReferenceFormattedData ReadMember(IDSharpAssembly assembly, Stream stream)
        {
            var type = stream.Read<DSharpMetadataTokenType>();
            var assemblyName = stream.ReadString();
            var name = stream.ReadString();
            var declaringTypeReference = ReadNullableType(assembly, stream);

            return new(type, assemblyName, name, declaringTypeReference);
        }

        private static ReadOnlyCollection<IDSharpParameterReference> ReadAllParameters(IDSharpAssembly assembly, Stream stream)
        {
            var count = stream.Read<int>();

            if (0 >= count)
            {
                return _emptyParametersList;
            }

            List<IDSharpParameterReference> references = [with(count)];

            for (int i = 0; i < count; i++)
            {
                references.Add(ReadParameter(assembly, stream));
            }

            return new(references);
        }
        private static DSharpParameterReference ReadParameter(IDSharpAssembly assembly, Stream stream)
        {
            var tokenType = stream.Read<DSharpMetadataTokenType>();

            if (tokenType != DSharpMetadataTokenType.Parameter)
            {
                throw new InvalidDataException($"Required parameter token, but got \"{tokenType}\"");
            }

            var mode = stream.Read<DSharpMethodParameterMode>();
            var member = ReadMember(assembly, stream);
            var type = ReadType(assembly, member, stream);

            return new(mode, type);
        }

        private static DSharpTypeReference? ReadNullableType(IDSharpAssembly assembly, Stream stream)
        {
            if (stream.Read<bool>())
            {
                var member = ReadMember(assembly, stream);
                return ReadType(assembly, member, stream);
            }

            return null;
        }
        private static IReadOnlyList<IDSharpTypeReference>? ReadAllTypes(IDSharpAssembly assembly, Stream stream)
        {
            var count = stream.Read<int>();

            if (count == 0)
            {
                return null;
            }

            IDSharpTypeReference[] references = new IDSharpTypeReference[count];

            for (int i = 0; i < count; i++)
            {
                var reference = Read(assembly, stream);

                if (reference is not IDSharpTypeReference typeReference)
                {
                    throw new InvalidDataException($"Type reference was required, but got \"{reference}\"");
                }

                references[i] = typeReference;
            }

            return [.. references];
        }
        private static DSharpTypeReference ReadType(IDSharpAssembly assembly, DSharpTypeContainedMemberReferenceFormattedData member, Stream stream)
        {
            var @namespace = stream.ReadString();
            var genericTypesCount = stream.Read<int>();
            var genericParameters = ReadAllTypes(assembly, stream);

            return new(assembly, new(member, @namespace, genericTypesCount, genericParameters));
        }

        private static DSharpParameterizedMemberReferenceFormattedData ReadParameterizedData(IDSharpAssembly assembly, DSharpTypeContainedMemberReferenceFormattedData member, Stream stream)
        {
            var parameters = ReadAllParameters(assembly, stream);
            return new(member, parameters);
        }
        private static DSharpParameterizedMemberReference ReadParameterized(IDSharpAssembly assembly, DSharpTypeContainedMemberReferenceFormattedData member, Stream stream)
        {
            return new(assembly, ReadParameterizedData(assembly, member, stream));
        }
        private static DSharpMethodReference ReadMethod(IDSharpAssembly assembly, DSharpTypeContainedMemberReferenceFormattedData member, Stream stream)
        {
            var parameterizedData = ReadParameterizedData(assembly, member, stream);
            int genericParametersCount = stream.Read<int>();

            return new(assembly, new(parameterizedData, genericParametersCount));
        }
        private static DSharpOperatorReference ReadOperator(IDSharpAssembly assembly, DSharpTypeContainedMemberReferenceFormattedData member, Stream stream)
        {
            var parameterizedData = ReadParameterizedData(assembly, member, stream);
            var operatorType = stream.Read<DSharpOperatorType>();
            var binaryOperator = stream.ReadNullable<DSharpBinaryOperator>();
            var unaryOperator = stream.ReadNullable<DSharpUnaryOperator>();

            return new(assembly, new(parameterizedData, operatorType, binaryOperator, unaryOperator));
        }

        private static readonly ReadOnlyCollection<IDSharpParameterReference> _emptyParametersList = new([]);
    }
}
