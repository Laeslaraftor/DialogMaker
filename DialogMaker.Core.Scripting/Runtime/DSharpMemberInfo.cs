using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpMemberInfo(IDSharpAssembly assembly, DSharpMemberFormattedInfo memberInfo) : IDSharpMemberInfo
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
        public DSharpMetadataTokenType MemberType { get; } = memberInfo.MetadataType;
        public string Name { get; } = memberInfo.Name;
        public IDSharpType? DeclaringType => GetMember(memberInfo.DeclaringTypeToken, ref field);
        public DSharpAccessModifier Access { get; } = memberInfo.Access;
        public bool IsStatic { get; } = memberInfo.Flags.HasFlag(DSharpMemberFlags.Static);
        public bool IsDeclaration { get; } = memberInfo.Flags.HasFlag(DSharpMemberFlags.Declaration);
        public bool IsUnsafe { get; } = memberInfo.Flags.HasFlag(DSharpMemberFlags.Unsafe);
        public IReadOnlyList<IDSharpAttributeData> Attributes
        {
            get
            {
                field ??= memberInfo.Attributes.Length > 0 ? new(memberInfo.Attributes) : _emptyAttributes;
                return field;
            }
        }
        public IDSharpMemberInfo? GenericTemplate => null;

        private DSharpMetadataToken? _metadataToken;

        #region Controls

        public override string ToString()
        {
            var declaringType = DeclaringType;

            if (declaringType != null)
            {
                return $"{declaringType}.{Name}";
            }

            return Name;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected IReadOnlyList<T> GetMembers<T>(DSharpMetadataToken[] memberTokens, ref IReadOnlyList<T>? currentValue)
            where T : IDSharpMemberInfo
        {
            currentValue ??= DSharpLazyMembersReadOnlyList<T>.Create(Assembly, memberTokens);
            return currentValue;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected T GetMember<T>(DSharpMetadataToken memberToken, ref T? currentValue)
            where T : IDSharpMemberInfo
        {
            currentValue ??= Assembly.GetMember<T>(memberToken);
            return currentValue;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected T? GetMember<T>(DSharpMetadataToken? memberToken, ref T? currentValue)
            where T : IDSharpMemberInfo
        {
            if (memberToken == null)
            {
                return default;
            }

            return GetMember(memberToken.Value, ref currentValue);
        }

        #endregion

        #region Static

        private static readonly ReadOnlyCollection<IDSharpAttributeData> _emptyAttributes = new([]);

        #endregion
    }
}
