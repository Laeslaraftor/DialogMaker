namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// Information for invoking D# method
    /// </summary>
    /// <param name="instance">D# object instance for invoking method</param>
    /// <param name="method">Invoking method</param>
    /// <param name="parameters">Invocation parameters</param>
    public unsafe readonly struct DSharpMethodInvocationInfo(DSharpObject* instance, IDSharpMethodInfo method, IEnumerable<DSharpLiteralValue>? parameters)
    {
        public DSharpMethodInvocationInfo(IDSharpMethodInfo method, IEnumerable<DSharpLiteralValue>? parameters)
            : this(DSharpObject.Null, method, parameters)
        {
        }
        public DSharpMethodInvocationInfo(DSharpObjectHandler objectHandler, IDSharpMethodInfo method, IEnumerable<DSharpLiteralValue>? parameters)
            : this(objectHandler.Data.Instance, method, parameters)
        {
        }

        /// <summary>
        /// D# object instance for invoking method
        /// </summary>
        internal readonly DSharpObject* Instance = instance;
        /// <summary>
        /// Invoking method
        /// </summary>
        public readonly IDSharpMethodInfo Method = method;
        /// <summary>
        /// Invocation parameters
        /// </summary>
        public readonly IEnumerable<DSharpLiteralValue>? Parameters = parameters;
    }
}
