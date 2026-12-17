using DialogMaker.Core.Scripting.Runtime;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Compiler
{
    internal class DSharpMembersDictionaryBuilder : IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>
    {
        public IReadOnlyList<IDSharpMemberInfo> this[DSharpMetadataTokenType key] => GetList(key);
        public IEnumerable<DSharpMetadataTokenType> Keys => DSharpMetadataTokenTypeHelper.Values.Skip(1);
        public IEnumerable<IReadOnlyList<IDSharpMemberInfo>> Values => Keys.Select(k => this[k]);
        public int Count => _members.Length - 1;

        private readonly List<IDSharpMemberInfo>?[] _members = new List<IDSharpMemberInfo>[DSharpMetadataTokenTypeHelper.Values.Length];

        #region Controls

        public int IndexOf(IDSharpMemberInfo memberInfo)
        {
            return _members[(int)memberInfo.MemberType]?.IndexOf(memberInfo) ?? -1;
        }
        public bool Add(IDSharpMemberInfo memberInfo)
        {
            var list = GetList(memberInfo.MemberType);

            if (list.Contains(memberInfo))
            {
                return false;
            }

            list.Add(memberInfo);

            return true;
        }
        public bool Remove(IDSharpMemberInfo memberInfo)
        {
            return _members[(int)memberInfo.MemberType]?.Remove(memberInfo) ?? false;
        }
        public bool Clear(DSharpMetadataTokenType type)
        {
            var list = _members[(int)type];

            if (list == null)
            {
                return false;
            }

            list.Clear();

            return true;
        }

        public bool Contains(KeyValuePair<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>> item)
        {
            return _members[(int)item.Key] == item.Value;
        }
        public bool ContainsKey(DSharpMetadataTokenType key) => key != DSharpMetadataTokenType.Invalid;
#pragma warning disable CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
        public bool TryGetValue(DSharpMetadataTokenType key, [NotNullWhen(true)] out IReadOnlyList<IDSharpMemberInfo>? value)
#pragma warning restore CS8767 // Допустимость значений NULL для ссылочных типов в типе параметра не соответствует неявно реализованному элементу (возможно, из-за атрибутов допустимости значений NULL).
        {
            if (key == DSharpMetadataTokenType.Invalid)
            {
                value = null;
                return false;
            }

            value = GetList(key);
            return true;
        }

        public void CopyTo(KeyValuePair<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>[] array, int arrayIndex)
        {
            int count = Math.Min(_members.Length, array.Length - arrayIndex);

            for (int i = 1; i < count; i++)
            {
                var type = (DSharpMetadataTokenType)i;
                array[arrayIndex + i] = new(type, GetList(type));
            }
        }

        private List<IDSharpMemberInfo> GetList(DSharpMetadataTokenType type)
        {
            if (type == DSharpMetadataTokenType.Invalid)
            {
                throw new ArgumentException("Invalid token type cannot be used", nameof(type));
            }

            var list = _members[(int)type];

            if (list == null)
            {
                list = [];
                _members[(int)type] = list;
            }

            return list;
        }

        #endregion

        #region Enumerator

        public IEnumerator<KeyValuePair<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>>> GetEnumerator()
        {
            for (byte i = 0; i < _members.Length; i++)
            {
                var type = (DSharpMetadataTokenType)i;
                yield return new(type, GetList(type));
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
       
    }
}
