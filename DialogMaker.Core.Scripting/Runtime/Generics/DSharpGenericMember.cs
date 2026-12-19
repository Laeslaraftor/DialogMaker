using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal abstract class DSharpGenericMember<T>(IDSharpAssembly assembly, T genericTemplate, IDSharpType? newDeclaringType) 
        : IDSharpMemberInfo, IDSharpGenericMember
        where T : IDSharpMemberInfo
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public DSharpMetadataToken MetadataToken
        {
            get
            {
                _metadataToken ??= Assembly.CreateToken(this);
                return _metadataToken.Value;
            }
        }
        public DSharpMetadataTokenType MemberType => GenericTemplate.MemberType;
        public string Name => GenericTemplate.Name;
        public IDSharpType? DeclaringType { get; } = newDeclaringType ?? genericTemplate.DeclaringType;
        public DSharpAccessModifier Access => GenericTemplate.Access;
        public bool IsStatic => GenericTemplate.IsStatic;
        public bool IsDeclaration => GenericTemplate.IsDeclaration;
        public bool IsUnsafe => GenericTemplate.IsUnsafe;
        public IReadOnlyList<IDSharpAttributeData> Attributes => GenericTemplate.Attributes;
        public T GenericTemplate { get; } = genericTemplate;

        private DSharpMetadataToken? _metadataToken;

        #region Controls

        public bool TryGetReplacedType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result)
        {
            IDSharpMemberInfo? currentMember = this;

            while (currentMember != null)
            {
                if (currentMember is IDSharpType typeMember &&
                    typeMember.GenericTypes.Count > 0 &&
                    typeMember.GenericTypes.Count == typeMember.GenericParameters.Count)
                {
                    var genericIndex = typeMember.GenericTypes.IndexOf(genericType);

                    if (genericIndex != -1)
                    {
                        result = typeMember.GenericParameters[genericIndex];
                        return true;
                    }
                }

                currentMember = currentMember.DeclaringType;
            }

            result = null;
            return false;
        }

        #endregion
    }
}
