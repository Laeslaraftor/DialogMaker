namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# disposable object
    /// </summary>
    public interface IDSharpDisposable : IDisposable
    {
        /// <summary>
        /// Event that raises when current object is disposing
        /// </summary>
        public event EventHandler? Disposed;

        /// <summary>
        /// Is current object already disposed
        /// </summary>
        public bool IsDisposed { get; }
    }
}
