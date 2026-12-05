using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode
{
    /// <summary>
    /// Arguments for parsing D# instruction arguments
    /// </summary>
    public unsafe readonly struct DSharpInstructionArgumentsParseArgs(UnmanagedStream* stream, UnmanagedArray<nint> arguments, DSharpRuntimeMethodInfo* runtimeMethodInfo, IDSharpMethodInfo methodInfo)
    {
        /// <summary>
        /// Assembly that contains current method
        /// </summary>
        public readonly IDSharpAssembly Assembly = methodInfo.Assembly;
        /// <summary>
        /// Method that contains current bytecode
        /// </summary>
        public readonly IDSharpMethodInfo MethodInfo = methodInfo;
        /// <summary>
        /// Runtime information about current method
        /// </summary>
        public readonly DSharpRuntimeMethodInfo* RuntimeMethodInfo = runtimeMethodInfo;
        /// <summary>
        /// Bytecode stream from which need to parse arguments
        /// </summary>
        public readonly UnmanagedStream* Stream = stream;
        /// <summary>
        /// Buffer for writing parsed arguments
        /// </summary>
        public readonly UnmanagedArray<nint> Arguments = arguments;
    }
}
