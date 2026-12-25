using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Base implementation of instruction executor that have type metadata token as single argument
    /// </summary>
    public abstract unsafe class DSharpTypeInstructionExecutor : DSharpMetadataTokenInstructionExecutor<DSharpRuntimeTypeInfo>
    {
        #region Controls

        protected override DSharpRuntimeTypeInfo* GetRuntimeInformation(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args, DSharpMetadataToken metadataToken)
        {
            return typesProvider.GetRuntimeInfo(args.Assembly, metadataToken);
        }

        protected override DSharpRuntimeTypeInfo* RuntimeInformationHandler(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, DSharpRuntimeTypeInfo* runtimeInfo)
        {
            //return context.ReplaceType(runtimeInfo);
            return runtimeInfo;
        }

        #endregion
    }
}
