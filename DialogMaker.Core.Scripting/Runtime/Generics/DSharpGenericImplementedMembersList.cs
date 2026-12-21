using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal class DSharpGenericImplementedMembersList<T>(IDSharpGenericType genericType, IReadOnlyList<T> originalImplemented) : IReadOnlyList<T>
        where T : IDSharpMemberInfo
    {
        public T this[int index] => GetImplementedMember(index);
        public int Count => originalImplemented.Count;

        private readonly List<KeyValuePair<T, T?>> _replacedMembers = [];

        #region Controls

        private T GetImplementedMember(int index)
        {
            T result;
            var original = originalImplemented[index];

            if (index < _replacedMembers.Count)
            {
                var info = _replacedMembers[index];

                if (info.Value == null || !Equals(original, info.Key))
                {
                    var newMember = CreateImplementedMember(original);
                    info = new(info.Key, newMember);
                    _replacedMembers[index] = info;
                }

                result = info.Value!;
            }
            else
            {
                result = CreateImplementedMember(original);
                var startIndex = _replacedMembers.Count;

                for (int i = 0; i < index - _replacedMembers.Count; i++)
                {
                    _replacedMembers.Add(new(originalImplemented[startIndex + i], default));
                }

                _replacedMembers.Add(new(original, result));
            }

            return result;
        }

        private T CreateImplementedMember(T original)
        {
            throw new NotImplementedException();
        }

        #endregion

        #region Enumerable

        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < originalImplemented.Count; i++)
            {
                yield return this[i];
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
