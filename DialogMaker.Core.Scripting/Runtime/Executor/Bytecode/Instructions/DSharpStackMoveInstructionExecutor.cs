using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Executor of <see cref="DSharpBytecodeOperation.StackMove"/> operation
    /// </summary>
    public unsafe class DSharpStackMoveInstructionExecutor : DSharpInstructionExecutor
    {
        #region Controls

        public override void Execute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
            InstanceExecute(instruction, ref context);
        }

        public override delegate*<DSharpRuntimeInstruction*, ref DSharpExecutionContext, void> GetExecutorPointer()
        {
            return &InstanceExecute;
        }
        public override int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            stream->Read<uint>();
            stream->Read<int>();
            return 2;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            args.Arguments[0] = (nint)args.Stream->Read<uint>();
            args.Arguments[1] = (nint)args.Stream->Read<int>();
        }

        #endregion

        #region Static

        /// <summary>
        /// Global instance of <see cref="DSharpBytecodeOperation.StackMove"/> operation executor
        /// </summary>
        public static readonly DSharpStackMoveInstructionExecutor Instance = new();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void InstanceExecute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
#if DEBUG
            if (CheckArguments(instruction, ref context, 2))
            {
                return;
            }
#endif

            uint offset = (uint)instruction->Arguments[0];
            int moveOffset = (int)instruction->Arguments[1];

            context.Stack.Move(offset, moveOffset);
        }

        #endregion
    }
}
