using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal abstract class DSharpGenericMember<T>(IDSharpGenericMemberRegistration registration, T genericTemplate, IDSharpGenericType? newDeclaringType)
        : IDSharpMemberInfo, IDSharpGenericMember, IDSharpTypeContainedMemberReference
        where T : IDSharpMemberInfo
    {
        public IDSharpAssembly Assembly => Registration.Assembly;
        public DSharpMetadataToken MetadataToken
        {
            get
            {
                lock (_lock)
                {
                    _metadataToken ??= Registration.Register(this);
                    return _metadataToken.Value;
                }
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

        protected IDSharpGenericMemberRegistration Registration { get; } = registration;

        IDSharpMemberInfo? IDSharpMemberInfo.GenericTemplate => GenericTemplate;
        IDSharpAssembly IDSharpGenericReplacedTypesProvider.CurrentAssembly => Assembly;
        IDSharpTypeReference? IDSharpTypeContainedMemberReference.DeclaringTypeReference
        {
            get
            {
                var declaringType = DeclaringType;

                if (declaringType == null)
                {
                    return null;
                }
                if (declaringType is IDSharpTypeReference reference)
                {
                    return reference;
                }

                return Assembly.MembersInfoProvider.GetReference<IDSharpTypeReference>(declaringType);
            }
        }
        IDSharpAssemblyDescription IDSharpReference.Assembly => Assembly;

        private DSharpMetadataToken? _metadataToken;
#if NET9_0_OR_GREATER
        private readonly Lock _lock = new();
#else
        private readonly object _lock = new();
#endif

        #region Controls

        IDSharpMemberInfo IDSharpMemberReference.Resolve() => this;
        void IDSharpMemberReference.Write(IDSharpAssembly assembly, Stream stream) => WriteAsReference(assembly, stream);

        public bool TryGetReplacedType(IDSharpType genericType, [NotNullWhen(true)] out IDSharpType? result)
        {
            IDSharpMemberInfo? currentMember = this;

            while (currentMember != null)
            {
                if (currentMember is IDSharpType typeMember)
                {
                    if (typeMember.GenericTemplate == genericType)
                    {
                        result = typeMember;
                        return true;
                    }
                    if (typeMember.GenericTypes.Count > 0 &&
                        typeMember.GenericTypes.Count == typeMember.GenericParameters.Count)
                    {
                        var genericIndex = typeMember.GenericTypes.IndexOf(genericType);

                        if (genericIndex != -1)
                        {
                            result = typeMember.GenericParameters[genericIndex];
                            return true;
                        }
                    }
                }

                currentMember = currentMember.DeclaringType;
            }

            result = null;
            return false;
        }

        public override string ToString() => DSharpMembersStringFormatter.MemberToString(this);

        protected TMember GetGenericMember<TMember>(TMember memberInfo)
            where TMember : IDSharpMemberInfo
        {
            if (DeclaringType is not IDSharpGenericType genericDeclaringType)
            {
                throw new InvalidOperationException($"Unable to get other generic member on member that not declated in generic type");
            }

            return (TMember)genericDeclaringType.GetGenericMember(memberInfo);
        }
        protected TMember? GetGenericMemberOrDefault<TMember>(TMember? memberInfo)
            where TMember : IDSharpMemberInfo
        {
            if (memberInfo == null || DeclaringType is not IDSharpGenericType genericDeclaringType)
            {
                return default;
            }

            return (TMember)genericDeclaringType.GetGenericMember(memberInfo);
        }

        protected abstract void WriteAsReference(IDSharpAssembly assembly, Stream stream);

        #endregion
    }
}
