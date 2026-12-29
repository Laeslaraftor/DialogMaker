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

        public override void Write(Stream stream) => DSharpReferenceFormatter.WriteMethod(CurrentAssembly, this, stream);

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
