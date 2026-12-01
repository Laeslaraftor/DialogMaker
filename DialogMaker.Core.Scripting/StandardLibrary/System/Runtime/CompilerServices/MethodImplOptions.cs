namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Specifies the details of how a method is implemented
    /// </summary>
    [Flags]
    public enum MethodImplOptions
    {
        /// <summary>
        /// No options
        /// </summary>
        None = 0,
        /// <summary>
        /// Disable inlining for current method
        /// </summary>
        NoInlining = 1 << 0,
        /// <summary>
        /// Disable all bytecode optimizations for current method
        /// </summary>
        NoOptimization = 1 << 1,
        /// <summary>
        /// Always inline current method.
        /// All callings in optimizing methods will be replaced with method body.
        /// </summary>
        AggressiveInlining = 1 << 2,
        /// <summary>
        /// The method can be executed by only one thread at a time. Static methods lock
        /// on the type, whereas instance methods lock on the instance. Only one thread can
        /// execute in any of the instance functions, and only one thread can execute in
        /// any of a class's static functions.
        /// </summary>
        Synchronized = 1 << 3
    }
}