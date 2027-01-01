using Internal.System.Runtime;

namespace System;

public unsafe struct Span<T>
{
    public Span(T[] items)
    {
        _items = items;
    }
    public Span(T* items, int length)
    {
        _itemsPointer = items;
        _length = length;
    }

    public int Length
    {
        get
        {
            if (_items != null)
            {
                return _items.Length;
            }

            return _length;
        }
    }
    public T this[int index]
    {
        get
        {
            if (_items != null)
            {
                return _items[index];
            }
            if (0 > index || index >= _length)
            {
                throw new IndexOutOfRangeException();
            }

            return _itemsPointer[index];
        }
        set
        {
            if (_items != null)
            {
                _items[index] = value;
            }
            else
            {
                if (0 > index || index >= _length)
                {
                    throw new IndexOutOfRangeException();
                }

                _itemsPointer[index] = value;
            }
        }
    }

    private readonly T[] _items;
    private readonly T* _itemsPointer;
    private readonly int _length;

    public T[] ToArray()
    {
        if (_items != null)
        {
            return Array<T>.Copy(_items);
        }

        T[] result = new T[_length];

        for (int i = 0; i < _length; i++)
        {
            result[i] = _itemsPointer[i];
        }

        return result;
    }
    public Span<T> Slice(int startIndex, int length)
    {
        if (startIndex + length > Length)
        {
            throw new ArgumentOutOfRangeException();
        }
        if (_items != null)
        {
            T[] newItems = new T[length];
            Array<T>.Copy(_items, startIndex, newItems, 0, length);

            return new(newItems);
        }

        return new(_itemsPointer + startIndex, length);
    }
    public bool SequenceEqual(Span<T> other)
    {
        var length = Length;

        if (length != other.Length)
        {
            return false;
        }

        T* firstBuffer = null;
        T* secondBuffer = null;
        var items = _items;
        var otherItems = other._items;
        int size = 0;

        if (items == null && otherItems == null)
        {
            firstBuffer = _itemsPointer;
            secondBuffer = other._itemsPointer;
            size = length * sizeof(T);
        }
        else if (items != null && otherItems != null)
        {
            firstBuffer = CompilerServices.GetObjectContentAddress<T[], T>(items);
            secondBuffer = CompilerServices.GetObjectContentAddress<T[], T>(otherItems);
            size = CompilerServices.GetObjectContentSize(items);
        }
        else
        {
            for (int i = 0; i < length; i++)
            {
                if (Equals(this[i], other[i]))
                {
                    return false;
                }
            }

            return true;
        }

        if (0 >= size)
        {
            return true;
        }

        return Buffer.MemoryCompare(firstBuffer, secondBuffer, size);
    }
    public bool Contains(T value) => IndexOf(value) != -1;
    public int IndexOf(T value)
    {
        var length = Length;

        for (int i = 0; i < length; i++)
        {
            if (Equals(this[i], value))
            {
                return i;
            }
        }

        return -1;
    }

    public static implicit operator Span<T>(T[] items) => new(items);
}