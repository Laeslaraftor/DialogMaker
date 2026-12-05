using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.InteropServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode
{
    /// <summary>
    /// Runtime bytecode information
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DSharpRuntimeBytecode
    {
        /// <summary>
        /// Bytecode variables
        /// </summary>
        public UnmanagedArray<DSharpRuntimeParameterInfo> Variables;
        /// <summary>
        /// Bytecode instructions
        /// </summary>
        public UnmanagedArray<DSharpRuntimeInstruction> Instructions;
        /// <summary>
        /// Amount of catch blocks
        /// </summary>
        public uint CatchBlocksCount;
        /// <summary>
        /// Amount of finally blocks
        /// </summary>
        public uint FinallyBlocksCount;
        /// <summary>
        /// Amount of scopes
        /// </summary>
        public uint ScopesCount;

        #region Static

        /// <summary>
        /// Parse runtime bytecode from raw data
        /// </summary>
        /// <param name="memoryManager">Memory manager for allocating memory for bytecode</param>
        /// <param name="typesProvider">Types provider for getting runtime type information</param>
        /// <returns>Runtime bytecode</returns>
        public static DSharpRuntimeBytecode* Parse(DSharpVmMemoryManager memoryManager, DSharpRuntimeInformationProvider typesProvider, IDSharpMethodInfo methodInfo, DSharpRuntimeMethodInfo* runtimeMethodInfo)
        {
            UnmanagedArray<byte> bytecode = runtimeMethodInfo->Bytecode;
            UnmanagedStream stream = bytecode.ToStream();
            int variablesCount = stream.Read<int>();
            Span<DSharpRuntimeParameterInfo> variables = stackalloc DSharpRuntimeParameterInfo[variablesCount];
            int parametersCount = 0;
            var streamPointer = &stream;
            DSharpInstructionArgumentsParseArgs variableParseArgs = new(streamPointer, default, runtimeMethodInfo, methodInfo);

            for (int i = 0; i < variablesCount; i++)
            {
                variables[i] = DSharpRuntimeParameterInfo.Read(typesProvider, variableParseArgs);
            }

            int instructionsCount = stream.Read<int>();
            int instructionsStartPosition = stream.Position;

            while (stream.Position < stream.Length)
            {
                parametersCount += DSharpRuntimeInstruction.GetArgumentsCount(typesProvider, streamPointer);
            }

            int runtimeBytecodeSize = variablesCount * sizeof(DSharpRuntimeParameterInfo) +
                                      parametersCount * sizeof(nint) +
                                      instructionsCount * sizeof(DSharpRuntimeInstruction);
            var runtimeBytecode = memoryManager.Allocate<DSharpRuntimeBytecode>(DSharpMemoryBlockType.Bytecode, runtimeBytecodeSize);
            runtimeBytecodeSize += sizeof(DSharpRuntimeBytecode);
            MemoryBuilder builder = new((nint)runtimeBytecode, runtimeBytecodeSize);
            builder.Allocate(sizeof(DSharpRuntimeBytecode));

            runtimeBytecode->Variables = builder.AllocateArray<DSharpRuntimeParameterInfo>(variablesCount);
            runtimeBytecode->Instructions = builder.AllocateArray<DSharpRuntimeInstruction>(instructionsCount);
            runtimeBytecode->CatchBlocksCount = 0;
            runtimeBytecode->FinallyBlocksCount = 0;
            runtimeBytecode->ScopesCount = 0;

            for (int i = 0; i < variablesCount; i++)
            {
                runtimeBytecode->Variables[i] = variables[i];
            }

            stream.Position = instructionsStartPosition;

            for (int i = 0; i < instructionsCount; i++)
            {
                var instruction = DSharpRuntimeInstruction.Create(typesProvider, methodInfo, runtimeMethodInfo, ref builder, streamPointer);
                runtimeBytecode->Instructions[i] = instruction;

                if (instruction.Operation == DSharpBytecodeOperation.RegisterFinally)
                {
                    runtimeBytecode->FinallyBlocksCount++;
                }
                else if (instruction.Operation == DSharpBytecodeOperation.RegisterCatch ||
                         instruction.Operation == DSharpBytecodeOperation.RegisterTypedCatch)
                {
                    runtimeBytecode->CatchBlocksCount++;
                }
                else if (instruction.Operation == DSharpBytecodeOperation.StartScope)
                {
                    runtimeBytecode->ScopesCount++;
                }
            }

            return runtimeBytecode;
        }

        #endregion
    }
}
