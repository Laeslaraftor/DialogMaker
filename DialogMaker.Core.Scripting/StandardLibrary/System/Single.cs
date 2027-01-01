namespace System;

public struct Single
{
    public override string ToString() => Numbers.DecimalToString((decimal)this);

    public static bool TryParse(string value, out float result)
    {
        if (double.TryParse(value.AsSpan(), out var doubleResult))
        {
            result = (float)doubleResult;
            return true;
        }

        result = 0;
        return false;
    }
    public static bool TryParse(Span<char> value, out float result)
    {
        if (double.TryParse(value, out var doubleResult))
        {
            result = (float)doubleResult;
            return true;
        }

        result = 0;
        return false;
    }
}