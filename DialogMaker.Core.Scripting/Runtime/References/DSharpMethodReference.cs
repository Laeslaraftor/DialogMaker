using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpMethodReference(IDSharpAssembly assembly, DSharpMethodReferenceFormattedData data)
                : DSharpParameterizedMemberReference(assembly, data.ParameterizedData), IDSharpMethodReference
    {
        public int GenericParametersCount { get; } = data.GenericParametersCount;

        protected override char ParametersStart => '(';
        protected override char ParametersEnd => ')';

        #region Controls

        public override void Write(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteMethod(assembly, this, stream);

        protected override string GetIdentifier()
        {
            var result = base.GetIdentifier();

            if (GenericParametersCount > 0)
            {
                result += "`" + GenericParametersCount;
            }

            return result;
        }

        #endregion
    }
}
