namespace System;

public struct Int64
{
    public override string ToString() => Numbers.Int64ToString(this);
    public override int GetHashCode() => (int)this ^ (int)(this >> 32);

    public static readonly long MaxValue = 9223372036854775807;
    public static readonly long MinValue = -9223372036854775808;

    public static bool TryParse(string value, out long result)
    {
        return TryParse(value.AsSpan(), out result);
    }
    public static bool TryParse(Span<char> value, out long result)
    {
        result = 0;

        if (value.Length == 0)
        {
            return false;
        }

        bool isNegative = false;

        for (int i = 0; i < value.Length; i++)
        {
            char symbol = value[i];

            if (symbol == '-')
            {
                if (isNegative)
                {
                    return false;
                }

                isNegative = true;
                continue;
            }
            if (i > 0)
            {
                result *= 10;
            }

            if (char.TryParseDigit(symbol, out int number))
            {
                result += number;
            }
            else
            {
                return false;
            }
        }

        if (isNegative)
        {
            result *= -1;
        }
        
        return true;
    }
}