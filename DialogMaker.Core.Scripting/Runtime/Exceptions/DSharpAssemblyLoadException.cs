namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# exception that occurs when assembly loading was failed
    /// </summary>
    public class DSharpAssemblyLoadException : DSharpException
    {
        public DSharpAssemblyLoadException()
        {
        }
        public DSharpAssemblyLoadException(string message) : base(message)
        {
        }
        public DSharpAssemblyLoadException(string message, Exception? innerException) : base(message, innerException)
        {
        }
    }
}
