namespace System;

public class FormatException : SystemException
{
    public FormatException() : base("Invalid format.")
    {
    }
    public FormatException(string message) : base(message)
    {
    }
    public FormatException(string message, Exception innerException) : base(message, innerException)
    {
    }
}