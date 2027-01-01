using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal class DSharpParameterizedMemberReference(IDSharpAssembly assembly, DSharpParameterizedMemberReferenceFormattedData data)
                : DSharpTypeContainedMemberReference(assembly, data.Member), IDSharpParameterizedMemberReference
    {
        public IReadOnlyList<IDSharpParameterReference> Parameters { get; } = data.Parameters;

        protected virtual char ParametersStart => '[';
        protected virtual char ParametersEnd => ']';

        #region Controls

        public override void Write(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteParameterized(assembly, this, stream);

        public override string ToString()
        {
            var result = GetIdentifier();
            result += ParametersStart;
            result += string.Join(", ", Parameters);
            result += ParametersEnd;

            return result;
        }

        protected virtual string GetIdentifier() => base.ToString();

        #endregion
    }
}
