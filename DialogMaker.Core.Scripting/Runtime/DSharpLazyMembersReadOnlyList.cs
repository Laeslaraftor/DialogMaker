using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyMembersReadOnlyList<T>(IDSharpAssembly assembly, DSharpMetadataToken[] memberTokens)
        : IReadOnlyList<T>
        where T : IDSharpMemberInfo
    {
        public T this[int index]
        {
            get
            {
                var member = _members[index];

                if (member == null)
                {
                    member = assembly.GetMember<T>(memberTokens[index]);
                    _members[index] = member;
                }

                return member;
            }
        }
        public int Count => _members.Length;

        private readonly T?[] _members = memberTokens.Length > 0 ? new T[memberTokens.Length] : [];

        #region Enumerator

        public IEnumerator<T> GetEnumerator()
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

        #endregion

        #region Static

        public static readonly DSharpLazyMembersReadOnlyList<T> Empty = new(null!, []);

        public static DSharpLazyMembersReadOnlyList<T> Create(IDSharpAssembly assembly, DSharpMetadataToken[] tokens)
        {
            if (tokens.Length == 0)
            {
                return Empty;
            }

            return new(assembly, tokens);
        }

        #endregion
    }
}
