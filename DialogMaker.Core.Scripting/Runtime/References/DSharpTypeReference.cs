using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpTypeReference(IDSharpAssembly assembly, DSharpTypeReferenceFormattedData data)
        : DSharpTypeContainedMemberReference(assembly, data.MemberData), IDSharpTypeReference
    {
        public string? Namespace { get; } = data.Namespace;
        public int GenericTypesCount { get; } = data.GenericTypesCount;
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters { get; } = data.GenericParameters;

        #region Controls

        public override void Write(Stream stream) => DSharpReferenceFormatter.WriteType(this, stream);

        public override string ToString()
        {
            var result = base.ToString();

            if (DeclaringTypeReference == null && Namespace != null)
            {
                result = $"{Namespace}.{result}";
            }

            if (GenericParameters != null && GenericParameters.Count > 0)
            {
                result += '<';
                result += string.Join(", ", GenericParameters);
                result += '>';
            }
            else if (GenericTypesCount > 0)
            {
                result += "`" + GenericTypesCount;
            }

            return result;
        }

        #endregion
    }
}
