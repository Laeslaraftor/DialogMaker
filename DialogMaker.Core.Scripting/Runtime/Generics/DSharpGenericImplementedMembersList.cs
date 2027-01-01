using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal class DSharpGenericImplementedMembersList<T>(IDSharpGenericMember genericMember, IReadOnlyList<T> originalImplemented) : IReadOnlyList<T>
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

                while (_replacedMembers.Count < index)
                {
                    _replacedMembers.Add(new(originalImplemented[_replacedMembers.Count], default));
                }

                _replacedMembers.Add(new(original, result));
            }

            return result;
        }

        private T CreateImplementedMember(T original)
        {
            var declaringType = original.DeclaringType;

            if (declaringType == null ||
                !declaringType.TryMakeGenericRecursive(genericMember, out declaringType))
            {
                return original;
            }

            var memberTemplate = original.GenericTemplate ?? original;

            if (declaringType is DSharpGenericType declaringGenericType)
            {
                return (T)declaringGenericType.GetGenericMember(memberTemplate);
            }
            else
            {
                var declaringTypeMembers = declaringType[original.MemberType];

                for (int i = 0; i < declaringTypeMembers.Count; i++)
                {
                    var member = declaringTypeMembers[i];

                    if (Equals(member.GenericTemplate, memberTemplate))
                    {
                        return (T)member;
                    }
                }

                throw new DSharpException($"Unable to find member with \"{memberTemplate}\" as generic template at \"{declaringType}\"");
            }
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
