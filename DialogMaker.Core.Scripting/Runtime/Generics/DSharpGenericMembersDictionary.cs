using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal class DSharpGenericMembersDictionary<TMember, TGeneric>(IDSharpGenericMemberRegistration registration, IDSharpGenericType genericType, IReadOnlyList<TMember> members, Func<IDSharpGenericMemberRegistration, IDSharpGenericType, TMember, TGeneric> fabric)
        : IReadOnlyDictionary<TMember, TGeneric>
        where TMember : notnull, IDSharpMemberInfo
        where TGeneric : IDSharpMemberInfo
    {
        public TGeneric this[TMember key]
        {
            get
            {
                for (int i = 0; i < Keys.Count; i++)
                {
                    if (Equals(Keys[i], key))
                    {
                        return GetMember(i);
                    }
                }

                throw new KeyNotFoundException($"Generic member not found for \"{key}\"");
            }
        }
        public IReadOnlyList<TMember> Keys { get; } = members;
        public IReadOnlyList<TGeneric> Values
        {
            get
            {
                field ??= new ValuesList(this);
                return field;
            }
        }
        public int Count => Keys.Count;

        IEnumerable<TMember> IReadOnlyDictionary<TMember, TGeneric>.Keys => Keys;
        IEnumerable<TGeneric> IReadOnlyDictionary<TMember, TGeneric>.Values => Values;

        private readonly List<TGeneric?> _genericMembers = [];
#if NET9_0_OR_GREATER
        private readonly Lock _lock = new();
#else
        private readonly object _lock = new();
#endif

        #region Controls

        public bool ContainsKey(TMember key) => Keys.Contains(key);
#pragma warning disable CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
        public bool TryGetValue(TMember key, [MaybeNullWhen(false)] out TGeneric value)
#pragma warning restore CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
        {
            for (int i = 0; i < Keys.Count; i++)
            {
                if (Equals(Keys[i], key))
                {
                    value = GetMember(i);
                    return true;
                }
            }

            value = default;
            return false;
        }

        private TGeneric GetMember(int index)
        {
            lock (_lock)
            {
                TGeneric genericMember;
                var member = Keys[index];

                if (index < _genericMembers.Count)
                {
                    var currentGeneric = _genericMembers[index];

                    if (currentGeneric == null ||
                        !Equals(currentGeneric.GenericTemplate, member))
                    {
                        currentGeneric = fabric(registration, genericType, member);
                        _genericMembers[index] = currentGeneric;
                    }

                    genericMember = currentGeneric;
                }
                else
                {
                    genericMember = fabric(registration, genericType, member);

                    for (int i = 0; i < index - _genericMembers.Count; i++)
                    {
                        _genericMembers.Add(default);
                    }

                    _genericMembers.Add(genericMember);
                }

                return genericMember;
            }
        }

        #endregion

        #region Enumerable

        public IEnumerator<KeyValuePair<TMember, TGeneric>> GetEnumerator()
        {
            for (int i = 0; i < Keys.Count; i++)
            {
                yield return new(Keys[i], GetMember(i));
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Classes

        private class ValuesList(DSharpGenericMembersDictionary<TMember, TGeneric> members) : IReadOnlyList<TGeneric>
        {
            public TGeneric this[int index] => members.GetMember(index);
            public int Count => members.Count;

            public IEnumerator<TGeneric> GetEnumerator()
            {
                for (int i = 0; i < Count; i++)
                {
                    yield return this[i];
                }
            }
            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }
        }

        #endregion
    }
}
