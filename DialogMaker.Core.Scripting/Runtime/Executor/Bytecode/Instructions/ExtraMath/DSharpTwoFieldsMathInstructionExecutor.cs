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
            stream->Read<DSharpMetadataToken>();
            stream->Read<DSharpMetadataToken>();
            return 2;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            var leftFieldToken = args.Stream->Read<DSharpMetadataToken>();
            var rightFieldToken = args.Stream->Read<DSharpMetadataToken>();

            args.Arguments[0] = (nint)typesProvider.GetField(args.Assembly, leftFieldToken);
            args.Arguments[1] = (nint)typesProvider.GetField(args.Assembly, rightFieldToken);
        }
    }
}
