using System;

namespace Internal.System;

internal static class ThrowHelper
{
    private static readonly string _timeSpanTooLong = "TimeSpan too long";
    private static readonly string _argumentCannotBeNaN = "Argument cannot be NaN";
    private static readonly string _threadMaxSizeIsLessThenZero = "maxStackSize is less than zero";
    private static readonly string _invalidStringConstructing = "System.String cannot created via constructor";

    public static void ThrowArgumentOutOfRange_TimeSpanTooLong()
    {
        throw new ArgumentOutOfRangeException(_timeSpanTooLong);
    }
    public static void ThrowOverflowException_TimeSpanTooLong()
    {
        throw new OverflowException(_timeSpanTooLong);
    }
    public static void ThrowArgumentException_Arg_CannotBeNaN()
    {
        throw new ArgumentException(_argumentCannotBeNaN);
    }
    public static void ThrowOverflowException()
    {
        throw new OverflowException();
    }

    public static void ThrowArgumentOutOfRange_ThreadMaxSizeIsLessThenZero()
    {
        throw new ArgumentOutOfRangeException(_threadMaxSizeIsLessThenZero);
    }

    public static void ThrowInvalidOperation_StringCreatedViaConstructor()
    {
        throw new InvalidOperationException(_invalidStringConstructing);
    }
}