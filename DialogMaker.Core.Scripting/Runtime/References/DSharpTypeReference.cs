using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Buffers;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpTypeReference(IDSharpAssembly assembly, DSharpTypeReferenceFormattedData data)
        : DSharpTypeContainedMemberReference(assembly, data.MemberData), IDSharpTypeReference
    {
        public string? Namespace { get; } = data.Namespace;
        public int GenericTypesCount { get; } = data.GenericTypesCount;
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters { get; } = data.GenericParameters;

        private readonly DSharpTypeReferenceFormattedData _formattedData = data;

        #region Controls

        public override void Write(Stream stream) => DSharpReferenceFormatter.WriteType(CurrentAssembly, this, stream);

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

        protected override IDSharpMemberInfo? ResolveMember(IDSharpAssembly assembly)
        {
            IDSharpMemberInfo? result;

            var genericParameters = GenericParameters;

            if (genericParameters != null && genericParameters.Count > 0)
            {
                List<IDSharpType> types = [with(genericParameters.Count)];

                for (int i = 0; i < genericParameters.Count; i++)
                {
                    var type = (IDSharpType)genericParameters[i].Resolve();
                    types.Add(type);
                }

                var formattedData = _formattedData with { GenericParameters = null };
                DSharpTypeReference newReference = new(Assembly.Resolve(), formattedData);
                var template = (IDSharpType)newReference.Resolve();

                result = CurrentAssembly.MakeGenericType(template, types);
            }
            else
            {
                result = base.ResolveMember(assembly);
            }

            return result;
        }

        #endregion
    }
}
