using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode
{
    /// <summary>
    /// Arguments for parsing D# instruction arguments
    /// </summary>
    public unsafe readonly struct DSharpInstructionArgumentsParseArgs(UnmanagedStream* stream, UnmanagedArray<nint> arguments, DSharpRuntimeMethodInfo* runtimeMethodInfo, IDSharpMethodInfo methodInfo, IDSharpMethodBytecode bytecode)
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
        /// Bytecode that contains current instruction
        /// </summary>
        public readonly IDSharpMethodBytecode Bytecode = bytecode;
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

        /// <summary>
        /// Read metadata token index from stream
        /// </summary>
        /// <returns>Index of metadata token at bytecode</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ReadMetadataTokenIndex() => Stream->ReadMetadataTokenIndex();
        /// <summary>
        /// Read metadata token index from stream and get token
        /// </summary>
        /// <returns>Metadata token at index that was read from stream</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete("Не надо так. Лучше получать тип во время выполнения", true)]
        public DSharpMetadataToken ReadMetadataToken()
        {
            var index = ReadMetadataTokenIndex();
            return Bytecode.ReferencedMembers[index].MetadataToken;
        }
    }
}
