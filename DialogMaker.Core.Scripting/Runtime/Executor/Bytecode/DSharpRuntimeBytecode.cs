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
        /// Array of pointer referenced members in current bytecode
        /// </summary>
        public UnmanagedArray<Pointer<DSharpMetadataToken>> ReferencedMembers;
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
            var bytecode = methodInfo.Bytecode
                ?? throw new ArgumentException($"Method \"{methodInfo}\" does not have bytecode", nameof(methodInfo));
            var bytes = bytecode.GetBytes();

            fixed (byte* data = bytes)
            {
                UnmanagedStream stream = new((nint)data, bytes.Length);
                return Parse(memoryManager, typesProvider, methodInfo, runtimeMethodInfo, bytecode, stream);
            }
        }

        private static DSharpRuntimeBytecode* Parse(DSharpVmMemoryManager memoryManager, DSharpRuntimeInformationProvider typesProvider, IDSharpMethodInfo methodInfo, DSharpRuntimeMethodInfo* runtimeMethodInfo, IDSharpMethodBytecode bytecode, UnmanagedStream stream)
        {
            var streamPointer = &stream;
            int variablesCount = bytecode.Variables.Count;
            int parametersCount = 0;
            int variablesNameLength = 0;
            var variables = bytecode.Variables;
            var typeTokens = bytecode.ReferencedMembers;

            for (int i = 0; i < variablesCount; i++)
            {
                variablesNameLength += variables[i].Name.Length;
            }

            int instructionsCount = bytecode.InstructionsCount;
            int typesCount = typeTokens.Count;

            try
            {
                while (stream.Position < stream.Length)
                {
                    parametersCount += DSharpRuntimeInstruction.GetArgumentsCount(typesProvider, streamPointer);
                }
            }
            catch (Exception error)
            {
                throw new DSharpException($"Unable to read instruction parameters in method bytecode: \"{methodInfo}\"", error);
            }

            int runtimeBytecodeSize = typesCount * sizeof(DSharpMetadataToken) +
                                      variablesCount * sizeof(DSharpRuntimeParameterInfo) +
                                      parametersCount * sizeof(nint) +
                                      variablesNameLength * sizeof(char) +
                                      instructionsCount * sizeof(DSharpRuntimeInstruction);
            var runtimeBytecode = memoryManager.Allocate<DSharpRuntimeBytecode>(DSharpMemoryBlockType.Bytecode, runtimeBytecodeSize);
            runtimeBytecodeSize += sizeof(DSharpRuntimeBytecode);
            MemoryBuilder builder = new((nint)runtimeBytecode, runtimeBytecodeSize);
            builder.Allocate(sizeof(DSharpRuntimeBytecode));

            runtimeBytecode->ReferencedMembers = builder.AllocateArray<Pointer<DSharpMetadataToken>>(typesCount);
            runtimeBytecode->Variables = builder.AllocateArray<DSharpRuntimeParameterInfo>(variablesCount);
            runtimeBytecode->Instructions = builder.AllocateArray<DSharpRuntimeInstruction>(instructionsCount);
            runtimeBytecode->CatchBlocksCount = 0;
            runtimeBytecode->FinallyBlocksCount = 0;
            runtimeBytecode->ScopesCount = 0;

            for (int i = 0; i < typesCount; i++)
            {
                runtimeBytecode->ReferencedMembers[i] = typesProvider.GetMember(typeTokens[i]);
            }
            for (int i = 0; i < variablesCount; i++)
            {
                var variable = variables[i];
                var info = DSharpRuntimeParameterInfo.Create(typesProvider, variable, ref builder);
                info.TypeReferenceIndex = bytecode.ReferencedMembers.IndexOf(variable.Type);

                runtimeBytecode->Variables[i] = info;
            }

            stream.Position = 0;

            for (int i = 0; i < instructionsCount; i++)
            {
                var instruction = DSharpRuntimeInstruction.Create(typesProvider, methodInfo, bytecode, runtimeMethodInfo, ref builder, streamPointer);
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
