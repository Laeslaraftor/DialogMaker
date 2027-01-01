using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpExternalMembersRegistration(IDSharpAssembly assembly, IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>>? baseDictionary = null) 
        : IDSharpGenericMemberRegistration
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public IDSharpMemberInfo this[DSharpMetadataToken token] => _members[(int)token.Type]?[token.Index - GetTokenStartIndex(token.Type)]
            ?? throw new ArgumentException($"Member with token \"{token}\" not found", nameof(token));
        public IReadOnlyList<IDSharpType> Types
        {
            get
            {
                var typesList = _members[(int)DSharpMetadataTokenType.TypeDefinition];

                if (typesList == null)
                {
                    typesList = [];
                    _members[(int)DSharpMetadataTokenType.TypeDefinition] = typesList;
                }

                field ??= new CastList<IDSharpGenericMember, IDSharpType>(typesList, static m => (IDSharpType)m);
                return field;
            }
        }
        public IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>> References
        {
            get
            {
                field ??= new ReferencesList(this);
                return field;
            }
        }

        private readonly List<IDSharpGenericMember>?[] _members = new List<IDSharpGenericMember>[DSharpMetadataTokenTypeHelper.Values.Length];
        private readonly Dictionary<IDSharpMemberInfo, DSharpMetadataToken> _memberTokens = [];
#if NET9_0_OR_GREATER
        private readonly Lock _lock = new();
#else
        private readonly object _lock = new();
#endif

        #region Controls

        public DSharpMetadataToken Register(IDSharpGenericMember memberInfo)
        {
            //if (memberInfo.GenericTemplate != null &&
            //    memberInfo.Assembly != Assembly)
            //{
            //    return memberInfo.GenericTemplate.Assembly.CreateToken(memberInfo);
            //}

            lock (_lock)
            {
                if (_memberTokens.TryGetValue(memberInfo, out var token))
                {
                    return token;
                }

                var members = _members[(int)memberInfo.MemberType];

                if (members == null)
                {
                    members = [];
                    _members[(int)memberInfo.MemberType] = members;
                }

                var index = members.Count + GetTokenStartIndex(memberInfo.MemberType);
                members.Add(memberInfo);
                token = new(memberInfo.MemberType, DSharpMetadataTokenMode.Local, true, index);
                _memberTokens.Add(memberInfo, token);

                return token;
            }
        }

        private int GetTokenStartIndex(DSharpMetadataTokenType type)
        {
            if (baseDictionary != null && baseDictionary.TryGetValue(type, out var list))
            {
                return list.Count;
            }

            return 0;
        }

        #endregion

        #region Classes

        private sealed class ReferencesList(DSharpExternalMembersRegistration registration) : IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>>
        {
            public IReadOnlyList<IDSharpMemberReference> this[DSharpMetadataTokenType key]
            {
                get
                {
                    if (TryGetValue(key, out var result))
                    {
                        return result;
                    }

                    throw new KeyNotFoundException();
                }
            }
            public int Count
            {
                get
                {
                    int count = 0;

                    foreach (var members in registration._members)
                    {
                        if (members != null)
                        {
                            count++;
                        }
                    }

                    return count;
                }
            }
            public IEnumerable<DSharpMetadataTokenType> Keys
            {
                get
                {
                    field ??= GetAvailableKeys();
                    return field;
                }
            }
            public IEnumerable<IReadOnlyList<IDSharpMemberReference>> Values
            {
                get
                {
                    field ??= Keys.Select(k => this[k]);
                    return field;
                }
            }

            private readonly CastList<IDSharpGenericMember, IDSharpMemberReference>?[] _references = new CastList<IDSharpGenericMember, IDSharpMemberReference>[DSharpMetadataTokenTypeHelper.Values.Length];

            #region Controls

            public bool ContainsKey(DSharpMetadataTokenType key) => key != DSharpMetadataTokenType.Invalid && registration._members[(int)key] != null;
#pragma warning disable CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
            public bool TryGetValue(DSharpMetadataTokenType key, [NotNullWhen(true)] out IReadOnlyList<IDSharpMemberReference>? value)
#pragma warning restore CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
            {
                if (key == DSharpMetadataTokenType.Invalid)
                {
                    value = null;
                    return false;
                }

                var refereces = _references[(int)key];

                if (refereces == null)
                {
                    var members = registration._members[(int)key];

                    if (members == null)
                    {
                        value = null;
                        return false;
                    }

                    refereces = new(members, static m => m);
                    _references[(int)key] = refereces;
                }

                value = refereces;
                return true;
            }

            #endregion

            #region Enumerable

            public IEnumerator<KeyValuePair<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberReference>>> GetEnumerator()
            {
                for (int i = 1; i < DSharpMetadataTokenTypeHelper.Values.Length; i++)
                {
                    var key = DSharpMetadataTokenTypeHelper.Values[i];

                    if (TryGetValue(key, out var references))
                    {
                        yield return new(key, references);
                    }
                }
            }
            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            private IEnumerable<DSharpMetadataTokenType> GetAvailableKeys()
            {
                for (int i = 0; i < registration._members.Length; i++)
                {
                    if (registration._members[i] != null)
                    {
                        yield return (DSharpMetadataTokenType)i;
                    }
                }
            }

            #endregion
        }

        #endregion
    }
}
