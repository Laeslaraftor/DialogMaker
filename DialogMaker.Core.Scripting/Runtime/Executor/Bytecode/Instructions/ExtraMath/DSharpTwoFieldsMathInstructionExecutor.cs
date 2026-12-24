using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Base class of all math operations between two fields
    /// </summary>
    public abstract unsafe class DSharpTwoFieldsMathInstructionExecutor : DSharpInstructionExecutor
    {
        public override int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            stream->ReadMetadataTokenIndex();
            stream->ReadMetadataTokenIndex();
            return 2;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            args.Arguments[0] = args.ReadMetadataTokenIndex();
            args.Arguments[1] = args.ReadMetadataTokenIndex();
        }
    }
}
