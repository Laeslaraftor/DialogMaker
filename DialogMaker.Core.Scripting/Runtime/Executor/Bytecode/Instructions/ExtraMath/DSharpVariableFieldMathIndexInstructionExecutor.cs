using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Base class of all math operations between variable and field instruction executors with index
    /// </summary>
    public abstract class DSharpVariableFieldMathIndexInstructionExecutor : DSharpVariableFieldMathInstructionExecutor
    {
        public override unsafe int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            base.GetArgumentsCount(typesProvider, stream);
            stream->Read<int>();
            return 3;
        }
        public override unsafe void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            base.ReadArguments(typesProvider, args);
            args.Arguments[2] = args.Stream->Read<int>();
        }
    }
}
