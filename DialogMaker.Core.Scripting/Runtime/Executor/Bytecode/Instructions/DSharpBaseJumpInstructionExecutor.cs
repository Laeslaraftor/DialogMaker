using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Class with base implementation for jump instructions
    /// </summary>
    public unsafe abstract class DSharpBaseJumpInstructionExecutor : DSharpInstructionExecutor
    {
        #region Controls

        public override int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            stream->Read<uint>();
            return 1;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            args.Arguments[0] = args.Stream->ReadSafePointer<uint>();
        }

        #endregion
    }
}
