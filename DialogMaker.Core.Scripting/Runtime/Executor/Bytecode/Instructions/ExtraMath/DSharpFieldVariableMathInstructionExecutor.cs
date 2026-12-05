using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Base class of all math instruction between field and variable
    /// </summary>
    public abstract unsafe class DSharpFieldVariableMathInstructionExecutor : DSharpInstructionExecutor
    {
        public override int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            stream->Read<DSharpMetadataToken>();
            stream->Read<uint>();
            return 2;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            args.Arguments[0] = (nint)typesProvider.GetField(args.Assembly, args.Stream->Read<DSharpMetadataToken>());
            args.Arguments[1] = (int)args.Stream->Read<uint>();
        }
    }
}
