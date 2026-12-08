using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyMembersReadOnlyDictionary<TKey, TValue>(IDSharpAssembly assembly, KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[] pairs)
        : IReadOnlyDictionary<TKey, TValue>, IDictionary<TKey, TValue>
        where TKey : notnull, IDSharpMemberInfo
        where TValue : IDSharpMemberInfo
    {
        public TValue this[TKey key]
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
        public ICollection<TKey> Keys
        {
            get
            {
                field ??= GetValues().Values.Keys;
                return field;
            }
        }
        public ICollection<TValue> Values
        {
            get
            {
                field ??= new ValuesCollection(this);
                return field;
            }
        }
        public int Count => _pairs.Length;

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;
        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;
        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => true;
        TValue IDictionary<TKey, TValue>.this[TKey key]
        {
            get => this[key];
            set => ThrowReadOnlyException();
        }

        private readonly KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[] _pairs = pairs;
        private Dictionary<TKey, DSharpMetadataToken>? _tokensMap;
        private Dictionary<TKey, TValue?>? _values;

        #region Controls

        public bool Contains(KeyValuePair<TKey, TValue> item)
        {
            return TryGetValue(item.Key, out var value) && Equals(value, item.Value);
        }
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
        {
            int count = Math.Min(array.Length - arrayIndex, _pairs.Length);

            if (0 >= count)
            {
                return;
            }

            int i = 0;

            foreach (var key in Keys)
            {
                if (i >= count)
                {
                    break;
                }

                array[arrayIndex + i] = new(key, this[key]);
                i++;
            }
        }

        public bool ContainsKey(TKey key) => GetValues().Values.ContainsKey(key);
#pragma warning disable CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
        public bool TryGetValue(TKey key, [NotNullWhen(true)] out TValue? value)
#pragma warning restore CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
        {
            var data = GetValues();

            if (data.Values.TryGetValue(key, out var currentValue))
            {
                if (currentValue == null)
                {
                    currentValue = assembly.GetMember<TValue>(data.TokensMap[key]);
                    data.Values[key] = currentValue;
                }

                value = currentValue;
                return true;
            }

            value = default;
            return false;
        }

        void IDictionary<TKey, TValue>.Add(TKey key, TValue value) => ThrowReadOnlyException();
        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => ThrowReadOnlyException();
        void ICollection<KeyValuePair<TKey, TValue>>.Clear() => ThrowReadOnlyException();
        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
        {
            ThrowReadOnlyException();
            return false;
        }
        bool IDictionary<TKey, TValue>.Remove(TKey key)
        {
            ThrowReadOnlyException();
            return false;
        }

        #endregion

        #region Extra

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ValuesData GetValues()
        {
            if (_values == null)
            {
                _values = new(_pairs.Length);
                _tokensMap = new(_pairs.Length);

                foreach (var pair in _pairs)
                {
                    var key = assembly.GetMember<TKey>(pair.Key);
                    _values.Add(key, default);
                    _tokensMap.Add(key, pair.Value);
                }
            }
            if (_tokensMap == null)
            {
                throw new InvalidOperationException("Members dictionary in have invalid state");
            }

            return new(_values, _tokensMap);
        }

        [DoesNotReturn, MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static TValue ThrowReadOnlyException()
        {
            throw new InvalidOperationException("Dictionary is readonly");
        }

        #endregion

        #region Enumerator

        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
        {
            foreach (var key in Keys)
            {
                yield return new(key, this[key]);
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Static

        public static readonly DSharpLazyMembersReadOnlyDictionary<TKey, TValue> Empty = new(null!, []);

        public static DSharpLazyMembersReadOnlyDictionary<TKey, TValue> Create(IDSharpAssembly assembly, KeyValuePair<DSharpMetadataToken, DSharpMetadataToken>[] tokens)
        {
            if (tokens.Length == 0)
            {
                return Empty;
            }

            return new(assembly, tokens);
        }

        #endregion

        #region Types

        private record struct ValuesData(Dictionary<TKey, TValue?> Values, Dictionary<TKey, DSharpMetadataToken> TokensMap);

        private class ValuesCollection(DSharpLazyMembersReadOnlyDictionary<TKey, TValue> dictionary) : ICollection<TValue>
        {
            public int Count => dictionary.Count;
            public bool IsReadOnly => true;

            #region Controls

            public bool Contains(TValue item)
            {
                foreach (var value in this)
                {
                    if (Equals(value, item))
                    {
                        return true;
                    }
                }

                return false;
            }
            public void CopyTo(TValue[] array, int arrayIndex)
            {
                int count = Math.Min(array.Length - arrayIndex, Count);

                if (0 >= count)
                {
                    return;
                }

                int i = 0;

                foreach (var value in this)
                {
                    if (i >= count)
                    {
                        break;
                    }

                    array[arrayIndex + i] = value;
                    i++;
                }
            }

            public void Add(TValue item) => ThrowReadOnlyException();
            public void Clear() => ThrowReadOnlyException();
            public bool Remove(TValue item)
            {
                ThrowReadOnlyException();
                return false;
            }

            [DoesNotReturn, MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static TValue ThrowReadOnlyException()
            {
                throw new InvalidOperationException("Collection is readonly");
            }

            #endregion

            #region Enumerator

            public IEnumerator<TValue> GetEnumerator()
            {
                foreach (var info in dictionary.GetValues().Values)
                {
                    if (info.Value == null)
                    {
                        yield return dictionary[info.Key];
                        continue;
                    }

                    yield return info.Value;
                }
            }
            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            #endregion
        }

        #endregion
    }
}