namespace DialogMaker.Core.Scripting
{
    internal class CommonList<T, TBase> : List<T>, IList<TBase>
        where T : TBase
    {
        public CommonList()
        {
        }
        public CommonList(IEnumerable<T> collection) : base(collection)
        {
        }
        public CommonList(int capacity) : base(capacity)
        {
        }

        public List<T> List => this;

        TBase IList<TBase>.this[int index]
        {
            get
            {
                if (0 > index || index >= Count)
                {
                    throw new ArgumentOutOfRangeException();
                }

                return this[index];
            }
            set
            {
                if (value is not T typedValue)
                {
                    throw new InvalidCastException();
                }

                this[index] = typedValue;
            }
        }
        bool ICollection<TBase>.IsReadOnly => false;

        #region Controls

        void ICollection<TBase>.Add(TBase item)
        {
            CastValue(item, out var value);
            Add(value);
        }
        int IList<TBase>.IndexOf(TBase item)
        {
            CastValue(item, out var value);
            return IndexOf(value);
        }
        void IList<TBase>.Insert(int index, TBase item)
        {
            CastValue(item, out var value);
            Insert(index, value);
        }
        bool ICollection<TBase>.Remove(TBase item)
        {
            CastValue(item, out var value);
            return Remove(value);
        }

        bool ICollection<TBase>.Contains(TBase item)
        {
            CastValue(item, out var value);
            return Contains(value);
        }
        void ICollection<TBase>.CopyTo(TBase[] array, int arrayIndex)
        {
            for (int i = 0; i < Math.Min(Count, array.Length - arrayIndex); i++)
            {
                array[i + arrayIndex] = this[i];
            }
        }

        private void CastValue(TBase item, out T castedValue)
        {
            if (item is not T typedValue)
            {
                throw new InvalidCastException();
            }

            castedValue = typedValue;
        }

        #endregion

        #region Enumeration

        IEnumerator<TBase> IEnumerable<TBase>.GetEnumerator()
        {
            foreach (var item in this)
            {
                yield return item;
            }
        }

        #endregion
    }
}
