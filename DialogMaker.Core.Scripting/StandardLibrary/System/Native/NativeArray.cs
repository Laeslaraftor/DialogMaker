namespace System.Native;

public unsafe struct NativeArray<T> where T : struct
{
    public NativeArray(T* items, int length)
    {
        _items = items;
        _length = length;
    }

    public int Length => _length;
    public T this[int index]
    {
        get
        {
            if (0 > index || index >= _length)
            {
                throw new IndexOutOfRangeException();
            }

            return _items[index];
        }
        set
        {
            if (0 > index || index >= _length)
            {
                throw new IndexOutOfRangeException();
            }

            _items[index] = value;
        }
    }

    private readonly T* _items;
    private readonly int _length;

    public Span<T> ToSpan() => new(_items, _length);
    public NativeArray<T> Slice(int startIndex, int length)
    {
        if (0 > startIndex || startIndex + length >= _length)
        {
            throw new ArgumentOutOfRangeException();
        }

        return new(_items + startIndex, _length);
    }
    public T[] ToArray() => ToSpan().ToArray();
    public bool SequenceEquals(T* buffer, int size)
    {
        return Buffer.MemoryCompare(_items, buffer, size);
    }
    public bool SequenceEquals(NativeArray<T> other)
    {
        if (_length != other._length)
        {
            return false;
        }

        return Buffer.MemoryCompare(_items, other._items, _length * sizeof(T));
    }
    public bool SequenceEquals(Span<T> other)
    {
        Span<T> currentSpan = new(_items, _length);
        return currentSpan.SequenceEqual(other);
    }

    public static explicit operator T*(NativeArray<T> array) => array._items;
}