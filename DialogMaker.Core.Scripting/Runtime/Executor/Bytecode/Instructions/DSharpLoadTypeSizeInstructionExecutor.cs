using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Executor of <see cref="DSharpBytecodeOperation.LoadTypeSize"/> operation
    /// </summary>
    public unsafe class DSharpLoadTypeSizeInstructionExecutor : DSharpTypeInstructionExecutor
    {
        #region Controls

        public override delegate*<DSharpRuntimeInstruction*, ref DSharpExecutionContext, void> GetExecutorPointer()
        {
            return &InstanceExecute;
        }

        public override int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            base.GetArgumentsCount(typesProvider, stream);
            stream->Read<DSharpLoadTypeSizeMode>();

            return 2;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            base.ReadArguments(typesProvider, args);
            args.Arguments[1] = (nint)args.Stream->Read<DSharpLoadTypeSizeMode>();
        }

        protected override void Execute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, DSharpRuntimeTypeInfo* runtimeInfo)
        {
            var mode = (DSharpLoadTypeSizeMode)instruction->Arguments[1];

            if (mode == DSharpLoadTypeSizeMode.TotalSize && runtimeInfo->IsValueType)
            {
                context.Stack.Push(runtimeInfo->Size);
            }
            else
            {
                context.Stack.Push(runtimeInfo->ItemSize);
            }
        }

        #endregion

        #region Static

        /// <summary>
        /// Global instance of <see cref="DSharpBytecodeOperation.LoadTypeSize"/> operation executor
        /// </summary>
        public static readonly DSharpLoadTypeSizeInstructionExecutor Instance = new();

        private static void InstanceExecute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
            Instance.Execute(instruction, ref context);
        }

        #endregion
    }
}
