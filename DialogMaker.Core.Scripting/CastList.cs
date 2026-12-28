using System.Collections;

namespace DialogMaker.Core.Scripting
{
    internal sealed class CastList<TOriginal, TValue>(IReadOnlyList<TOriginal> list, Func<TOriginal, TValue> cast) : IReadOnlyList<TValue>
    {
        public TValue this[int index] => cast(list[index]);
        public int Count => list.Count;

        #region Enumeration

        public IEnumerator<TValue> GetEnumerator()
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
    }
}
