using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode
{
    /// <summary>
    /// Information about runtime instruction
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DSharpRuntimeInstruction
    {
        /// <summary>
        /// D# operation
        /// </summary>
        public DSharpBytecodeOperation Operation;
        /// <summary>
        /// Array of pointers to operation arguments
        /// </summary>
        public UnmanagedArray<nint> Arguments;
        /// <summary>
        /// Pointer to executor method that implements <see cref="DSharpInstructionExecutor.Execute(DSharpRuntimeInstruction*, ref DSharpExecutionContext)"/>
        /// </summary>
        public delegate*<DSharpRuntimeInstruction*, ref DSharpExecutionContext, void> Executor;

        #region Static

        /// <summary>
        /// Execute instruction
        /// </summary>
        /// <param name="context">Execution context</param>
        /// <exception cref="InvalidOperationException">Executor not specified</exception>
        /// <returns>Instruction execution callback</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Execute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
#if DEBUG
            if (instruction->Executor == null)
            {
                throw new InvalidOperationException($"Executor not specified for \"{instruction->Operation}\"");
            }
#endif
            // Console.WriteLine($"{context.CurrentMethod->ToString()}: {instruction->Operation}:{context.InstructionIndex}");

            instruction->Executor(instruction, ref context);
        }

        /// <summary>
        /// Get arguments count of current instruction
        /// </summary>
        /// <param name="typesProvider">Types provider for getting runtime type information</param>
        /// <param name="stream">Bytecode stream</param>
        /// <returns>Arguments count of current instruction</returns>
        public static int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            var operation = stream->Read<DSharpBytecodeOperation>();

            if (!DSharpOperationExecutorInfos.Operations.TryGetValue(operation, out var executorInfo))
            {
                throw new DSharpException($"Executor for \"{operation}\" not found");
            }

#if DEBUG
            var result = executorInfo.ExecutorInstance.GetArgumentsCount(typesProvider, stream);

            if (DSharpBytecodeOperationHelper.Values.TryGetValue(operation, out var info) &&
                info.ArgsCount != null && info.ArgsCount.Count == 0 && result != 0)
            {
                throw new DSharpException($"Operation executor for \"{operation}\" returned {result} arguments when 0 is required");
            }

            return result;
#else
            return executorInfo.ExecutorInstance.GetArgumentsCount(typesProvider, stream);
#endif
        }
        /// <summary>
        /// Create base runtime information about instruction.
        /// </summary>
        /// <param name="typesProvider">Types provider for searching necessary types</param>
        /// <param name="stream">Bytecode stream from which instruction will be read</param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static DSharpRuntimeInstruction Create(DSharpRuntimeInformationProvider typesProvider, IDSharpMethodInfo methodInfo, IDSharpMethodBytecode bytecode, DSharpRuntimeMethodInfo* runtimeMethodInfo, ref MemoryBuilder memoryBuilder, UnmanagedStream* stream)
        {
            var operation = stream->Read<DSharpBytecodeOperation>();
            int argumentsCount = 0;
            
            if (!DSharpOperationExecutorInfos.Operations.TryGetValue(operation, out var executorInfo))
            {
                throw new DSharpException($"Executor for \"{operation}\" not found");
            }
            if (DSharpBytecodeOperationHelper.Values.TryGetValue(operation, out var info) &&
                info.ArgsCount != null)
            {
                argumentsCount = info.ArgsCount.Count;
            }

            var executor = executorInfo.ExecutorInstance;

            if (argumentsCount > 0)
            {
                int startArgumentsPosition = stream->Position;
                argumentsCount = executor.GetArgumentsCount(typesProvider, stream);
                
                if (memoryBuilder.Pointer != 0)
                {
                    stream->Position = startArgumentsPosition;
                }
            }

            DSharpRuntimeInstruction instruction = new()
            {
                Operation = operation,
                Executor = executorInfo.ExecutorMethod
            };

            if (argumentsCount != 0 && memoryBuilder.Pointer != 0)
            {
                instruction.Arguments = memoryBuilder.AllocateArray<nint>(argumentsCount);
                DSharpInstructionArgumentsParseArgs args = new(stream, instruction.Arguments, runtimeMethodInfo, methodInfo, bytecode);
                executor.ReadArguments(typesProvider, args);
            }
            else
            {
                instruction.Arguments = new(0, argumentsCount);
            }

            return instruction;
        }

        #endregion
    }
}
