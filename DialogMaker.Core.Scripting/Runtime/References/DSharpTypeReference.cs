using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.References
{
    internal sealed class DSharpTypeReference(IDSharpAssembly assembly, DSharpTypeReferenceFormattedData data)
        : DSharpTypeContainedMemberReference(assembly, data.MemberData), IDSharpTypeReference
    {
        public string? Namespace { get; } = data.Namespace;
        public int GenericTypesCount { get; } = data.GenericTypesCount;
        public IReadOnlyList<IDSharpTypeReference>? GenericParameters { get; } = data.GenericParameters;
        public int GenericIndex { get; } = data.GenericIndex;
        public IDSharpTypeReference? GenericTemplate { get; } = data.GenericTemplate;

        private readonly DSharpTypeReferenceFormattedData _formattedData = data;

        #region Controls

        public override void Write(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.WriteType(assembly, this, stream);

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
            if (GenericIndex != -1)
            {
                if (DeclaringTypeReference != null)
                {
                    var declaringMember = DeclaringTypeReference.Resolve();

                    if (declaringMember is IDSharpType declaringType &&
                        GenericIndex < declaringType.GenericTypes.Count)
                    {
                        return declaringType.GenericTypes[GenericIndex];
                    }
                }

                return Assembly.Resolve().MembersInfoProvider.GetMember(new(DSharpMetadataTokenType.TypeDefinition, GenericIndex));
            }

            var genericParameters = GenericParameters;

            if (genericParameters != null && genericParameters.Count > 0)
            {
                var genericTemplate = GenericTemplate;
                List<IDSharpType> types = [with(genericParameters.Count)];

                for (int i = 0; i < genericParameters.Count; i++)
                {
                    var resolvedMember = genericParameters[i].Resolve();

                    if (resolvedMember is not IDSharpType type)
                    {
                        goto Falloff;
                    }

                    types.Add(type);
                }

                IDSharpType? template = null;

                if (genericTemplate != null)
                {
                    var templateMember = genericTemplate.Resolve();
                    template = templateMember as IDSharpType;
                }
                if (template == null)
                {
                    var formattedData = _formattedData with { GenericParameters = null };
                    DSharpTypeReference referenceToTemplate = new(Assembly.Resolve(), formattedData);
                    var resolvedMember = referenceToTemplate.Resolve();
                    template = resolvedMember as IDSharpType;
                }
                if (template != null)
                {
                    return template.Assembly.MakeGenericType(template, types);
                }
            }

        Falloff:
            return base.ResolveMember(assembly);
        }

        #endregion
    }
}
