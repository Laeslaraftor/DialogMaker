namespace System;

public struct Double
{
    public override string ToString() => Numbers.DecimalToString((decimal)this);

    public static readonly double NaN = 0xFFF8000000000000;

    public static bool IsNaN(double value) => value != value;

    public static bool TryParse(string value, out double result)
    {
        return TryParse(value.AsSpan(), out result);
    }
    public static bool TryParse(Span<char> value, out double result)
    {
        result = 0;
        var length = value.Length;

        if (length == 0)
        {
            return false;
        }

        int dotIndex = value.IndexOf('.');

        if (dotIndex == -1)
        {
            if (long.TryParse(value, out var longResult))
            {
                result = longResult;
                return true;
            }

            return false;
        }

        var firstPartSpan = value.Slice(0, dotIndex);

        if (!long.TryParse(firstPartSpan, out var firstPart))
        {
            return false;
        }

        if (dotIndex + 1 >= length)
        {
            result = (double)firstPart;
            return true;
        }

        var secondPartSpan = value.Slice(dotIndex + 1, length - 1 - dotIndex);

        if (!long.TryParse(secondPartSpan, out var secondPart))
        {
            return false;
        }
        if (0 > secondPart)
        {
            return false;
        }

        double doublePart = (double)secondPart / Math.Pow(10, secondPartSpan.Length);
        result = (double)firstPart + doublePart;
        return true;        
    }
    public static double Parse(string value)
    {
        if (TryParse(value.AsSpan(), out var result))
        {
            return result;
        }

        throw new FormatException("Invalid double format");
    }
}