using System.Collections.Generic;
using Internal.System;
using Internal.System.Runtime;

namespace System;

public sealed class String : IEnumerable<char>, IEquatable<string>
{
    [ConstructorAsMethod(nameof(Ctor))]
    public String()
    {
        ThrowHelper.ThrowInvalidOperation_StringCreatedViaConstructor();
    }
    [ConstructorAsMethod(nameof(Ctor))]
    public String(char[] chars)
    {
        ThrowHelper.ThrowInvalidOperation_StringCreatedViaConstructor();
    }
    [ConstructorAsMethod(nameof(Ctor))]
    public String(Span<char> chars)
    {
        ThrowHelper.ThrowInvalidOperation_StringCreatedViaConstructor();
    }

    public int Length => GetLength();
    public unsafe char this[int index]
    {
        get
        {
            if (0 > index || index >= Length)
            {
                throw new ArgumentOutOfRangeException("String character index is out of range. Index: " + index + ", string length: " + Length, nameof(index));
            }

            return CompilerServices.GetObjectContentAddress<string, char>(this)[index];
        }
    }

    public override string ToString() => this;
    public override bool Equals(object? obj)
    {
        return obj is string other && Equals(other);
    }
    public extern bool Equals(string other);

    public IEnumerator<char> GetEnumerator()
    {
        return new Enumerator(this);
        //var length = Length;

        //for (int i = 0; i < length; i++)
        //{
        //    yield return this[i];
        //}
    }

    public bool Contains(char symbol) => IndexOf(symbol) != -1;
    public unsafe int IndexOf(char symbol)
    {
        var chars = CompilerServices.GetObjectContentAddress<string, char>(this);
        var length = Length;

        for (int i = 0; i < length; i++)
        {
            if (chars[i] == symbol)
            {
                return i;
            }
        }

        return -1;
    }
    public string[] Split(char separator)
    {
        int partsCount = 1;
        int length = Length;

        for (int i = 0; i < length; i++)
        {
            if (this[i] == separator)
            {
                partsCount++;
            }
        }

        string[] result = new string[partsCount];
        int currentPart = 0;
        Span<char> tempBuffer = stackalloc char[512];
        int bufferIndex = 0;

        for (int i = 0; i < length; i++)
        {
            var value = this[i];

            if (value == separator)
            {
                result[currentPart] = new(tempBuffer.Slice(0, bufferIndex + 1));
                currentPart++;
                bufferIndex = 0;
                continue;
            }

            tempBuffer[bufferIndex] = value;
            bufferIndex++;

            if (bufferIndex >= tempBuffer.Length)
            {
                int tempBufferLength = tempBuffer.Length;
                char[] newBuffer = new char[tempBufferLength * 2];
                
                for (int b = 0; b < tempBufferLength; i++)
                {
                    newBuffer[b] = tempBuffer[b];
                }

                tempBuffer = newBuffer;
            }
        }

        result[currentPart] = new(tempBuffer.Slice(0, bufferIndex + 1));

        return result;
    }
    public string Replace(string oldValue, string newValue)
    {
        int length = Length;

        if (oldValue == null ||
            oldValue == newValue ||
            oldValue.Length > length)
        {
            return this;
        }

        int oldValueLength = oldValue.Length;
        int newValueLength = newValue.Length;
        int newLength = 0;
        int index = 0;

        while (index < length)
        {
            bool match = true;

            for (int v = 0; v < oldValueLength; v++)
            {
                if (oldValue[v] != this[index + v])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                index += oldValueLength;
                newLength += newValueLength;
                continue;
            }

            index++;
            newLength++;
        }

        Span<char> buffer = newLength > 1024 ? new char[newLength] : stackalloc char[newLength];
        index = 0;
        newLength = 0;

        while (index < length)
        {
            bool match = true;

            for (int v = 0; v < oldValueLength; v++)
            {
                if (oldValue[v] != this[index + v])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                for (int v = 0; v < newValueLength; v++)
                {
                    buffer[newLength + v] = newValue[v];
                }

                index += oldValueLength;
                newLength += newValueLength;
                continue;
            }

            buffer[newLength] = this[index];
            index++;
            newLength++;
        }

        return new(buffer);
    }
    public unsafe string Substring(int startIndex, int length)
    {
        if (startIndex + length > Length)
        {
            throw new ArgumentOutOfRangeException("Substring size is out of range");
        }

        var startPoint = CompilerServices.GetObjectContentAddress<string, char>(this) + startIndex;

        return Ctor(new Span<char>(startPoint, length));
    }
    public unsafe Span<char> AsSpan()
    {
        return new(CompilerServices.GetObjectContentAddress<string, char>(this), Length);
    }
    public string TrimStart() => TrimStart(new(this)).ToString();
    public string TrimEnd() => TrimEnd(new(this)).ToString();
    public string Trim() => TrimEnd(TrimStart(new(this))).ToString();

    private unsafe TextSpan TrimStart(TextSpan span)
    {
        int length = span.Length;

        if (length == 0)
        {
            return span;
        }

        var chars = span.Chars;
        span.Changed = true;

        for (int i = 0; i < length; i++)
        {
            if (chars[i] != ' ')
            {
                span.Length = length - i;
                span.Chars = &chars[i];
                return span;
            }
        }

        span.Length = 0;
        return span;
    }
    private unsafe TextSpan TrimEnd(TextSpan span)
    {
        int length = span.Length;

        if (length == 0)
        {
            return span;
        }

        var chars = span.Chars;
        span.Changed = true;

        for (int i = length - 1; i >= 0; i--)
        {
            if (chars[i] != ' ')
            {
                span.Length = i + 1;
                return span;
            }
        }

        span.Length = 0;
        return span;
    }

    private extern int GetLength();

    public static string operator +(string l, string r) => Ctor(l, r);
    public static string operator +(string l, object r) => Ctor(l, r.ToString());
    public static string operator +(object l, string r) => Ctor(l.ToString(), r);
    public static string operator +(string l, char r)
    {
        var length = l.Length;
        Span<char> buffer = stackalloc char[length + 1];

        for (int i = 0; i < length; i++)
        {
            buffer[i] = l[i];
        }

        buffer[length] = r;

        return Ctor(buffer);
    }
    public static string operator +(char l, string r)
    {
        int newLength = r.Length + 1;
        Span<char> buffer = stackalloc char[newLength];

        for (int i = 1; i < newLength; i++)
        {
            buffer[i] = r[i];
        }

        buffer[0] = l;

        return Ctor(buffer);
    }

    public static readonly string Empty = "";

    public static bool IsNullOrEmpty(string str) => str == null || str.Length == 0;
    public static string Concat(params object[] objects)
    {
        string? result = null;
        
        for (int i = 0; i < objects.Length; i++)
        {
            result += objects[i].ToString();
        }

        return result ?? Empty;
    }
    public static string Join(char separator, params string[] values)
    {
        string? result = null;

        for (int i = 0; i < values.Length; i++)
        {
            var currentValue = values[i];

            if (IsNullOrEmpty(currentValue))
            {
                continue;
            }
            if (result != null)
            {
                result += separator;
            }

            result += currentValue;
        }

        return result ?? Empty;
    }
    public static string Join(string separator, params string[] values)
    {
        string? result = null;

        for (int i = 0; i < values.Length; i++)
        {
            var currentValue = values[i];

            if (IsNullOrEmpty(currentValue))
            {
                continue;
            }
            if (result != null)
            {
                result += separator;
            }

            result += currentValue;
        }

        return result ?? Empty;
    }
    public static string Join(char separator, IEnumerable<string> values)
    {
        string? result = null;

        foreach (var currentValue in values)
        {
            if (IsNullOrEmpty(currentValue))
            {
                continue;
            }
            if (result != null)
            {
                result += separator;
            }

            result += currentValue;
        }

        return result ?? Empty;
    }
    public static string Join(string separator, IEnumerable<string> values)
    {
        string? result = null;

        foreach (var currentValue in values)
        {
            if (IsNullOrEmpty(currentValue))
            {
                continue;
            }
            if (result != null)
            {
                result += separator;
            }

            result += currentValue;
        }

        return result ?? Empty;
    }

    private static string Ctor() => Empty;
    private static extern string Ctor(char[] chars);
    private static extern string Ctor(Span<char> chars);
    private static extern string Ctor(string str1, string str2);
    private static extern string Ctor(string[] values);

    private unsafe struct TextSpan
    {
        public TextSpan(string str)
        {
            Original = str;
            Chars = CompilerServices.GetObjectContentAddress<string, char>(str);
            Length = str.Length;
        }

        public string Original;
        public char* Chars;
        public int Length;
        public bool Changed;

        public override string ToString()
        {
            if (Changed)
            {
                if (0 >= Length)
                {
                    return Empty;
                }

                return Ctor(new Span<char>(Chars, Length));
            }

            return Original;
        }
    }
    private class Enumerator : IEnumerator<char>
    {
        public Enumerator(string str)
        {
            _str = str;
        }

        public char Current { get; private set; }

        private readonly string _str;
        private int _currentIndex = -1;

        public bool MoveNext()
        {
            if (_currentIndex + 1 >= _str.Length)
            {
                return false;
            }

            _currentIndex++;
            Current = _str[_currentIndex];

            return true;
        }
        public void Reset()
        {
            Current = '\0';
            _currentIndex = -1;
        }
    }
}