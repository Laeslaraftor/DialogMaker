using DialogMaker.Core.Scripting.Compiler.Builders;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericBytecode(IDSharpGenericType genericType, IDSharpMethodBytecode original) : IDSharpMethodBytecode
    {
        public int Size => original.Size;
        public int InstructionsCount => original.InstructionsCount;
        public DSharpGenericMembersDictionary<IDSharpMemberInfo, IDSharpMemberInfo> ReferencedMembers
        {
            get
            {
                field ??= new(null!, genericType, original.ReferencedMembers, static (r, t, m) =>
                {
                    if (m.TryMakeGenericRecursive(t, out var genericMember))
                    {
                        return genericMember;
                    }

                    return m;
                });

                return field;
            }
        }
        public IReadOnlyList<IDSharpParameterInfo> Variables
        {
            get
            {
                field ??= new DSharpGenericParametersList(genericType, original.Variables);
                return field;
            }
        }

        IReadOnlyList<IDSharpMemberInfo> IDSharpMethodBytecode.ReferencedMembers => ReferencedMembers.Values;

        #region Controls

        public ReadOnlySpan<byte> GetBytes() => original.GetBytes();

        public void CopyTo(DSharpBytecodeBuilder builder)
        {
            throw new NotImplementedException();
        }
        public void Write(Stream stream)
        {
            var referencedMembers = ReferencedMembers.Values;
            DSharpBytecodeBuilderWriteContext context = new(genericType.Assembly, stream, [.. referencedMembers.Select(static p => new KeyValuePair<IDSharpMemberInfo, DSharpMetadataToken>(p, p.MetadataToken))]);

            stream.Write(referencedMembers.Count);

            for (int i = 0; i < referencedMembers.Count; i++)
            {
                referencedMembers[i].MetadataToken.Write(stream);
            }

            stream.Write(Variables.Count);

            for (int i = 0; i < Variables.Count; i++)
            {
                Variables[i].Write(genericType.Assembly, context, stream);
            }

            stream.Write(GetBytes());
        }

        public override string ToString()
        {
            if (original is DSharpBytecodeBuilder builder)
            {
                DSharpBytecodeBuilder newBuilder = new(builder.Method);
                builder.CopyTo(newBuilder);
                newBuilder.ReplaceMembers(ReferencedMembers);

                return newBuilder.ToString();
            }

            return original.ToString() ?? "Empty bytecode";
        }

        #endregion
    }
}
