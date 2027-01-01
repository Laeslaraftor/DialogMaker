using System.Collections;

namespace DialogMaker.Core.Scripting
{
    internal sealed class CombinedReadOnlyList<T>(params IReadOnlyList<T>[] other) : IReadOnlyList<T>
    {
        public T this[int index]
        {
            get
            {
                if (0 > index)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                foreach (var list in other)
                {
                    if (index < list.Count)
                    {
                        return list[index];
                    }

                    index -= list.Count;
                }

                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
        public int Count => other.Sum(static l => l.Count);

        #region Enumerable

        public IEnumerator<T> GetEnumerator()
        {
            foreach (var list in other)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    yield return list[i];
                }
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
