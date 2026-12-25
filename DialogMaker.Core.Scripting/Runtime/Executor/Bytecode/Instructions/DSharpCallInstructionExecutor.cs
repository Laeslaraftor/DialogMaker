using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Executor of <see cref="DSharpBytecodeOperation.Call"/> operation
    /// </summary>
    public unsafe class DSharpCallInstructionExecutor : DSharpCallingInstructionExecutor<DSharpRuntimeMethodInfo>
    {
        #region Controls

        public override delegate*<DSharpRuntimeInstruction*, ref DSharpExecutionContext, void> GetExecutorPointer()
        {
            return &InstanceExecute;
        }

        protected override void Execute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, CallingExecutionParameters parameters)
        {
            Call(instruction, ref context, parameters);
        }

        protected override DSharpRuntimeMethodInfo* ReplaceMember(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, DSharpRuntimeMethodInfo* member)
        {
            //return context.ReplaceMethod(member);
            return member;
        }
        protected override DSharpRuntimeMethodInfo* GetMember(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args, DSharpMetadataToken metadataToken)
        {
            return typesProvider.GetMethod(args.Assembly, metadataToken);
        }

        protected override int GetArgumentsCount(DSharpRuntimeMethodInfo* member)
        {
            return member->ParametersType.Length;
        }
        protected override bool IsStatic(DSharpRuntimeMethodInfo* member)
        {
            return member->IsStatic;
        }

        #endregion

        #region Static

        /// <summary>
        /// Global instance of <see cref="DSharpBytecodeOperation.Call"/> operation executor
        /// </summary>
        public static readonly DSharpCallInstructionExecutor Instance = new();

        internal static void Call(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, CallingExecutionParameters parameters, uint extraScopeOffset = 0, uint argumentsOffset = 0)
        {
            var instance = parameters.Instance;
            var method = parameters.Member;

            if (instance != null &&
                parameters.CallingType == DSharpMethodCallingType.Virtual)
            {
                if (instance->Type->TryGetOverridenMethod(method, out var endPointMethod))
                {
                    method = endPointMethod;
                }
                else if (method->DeclaringType->ObjectType == DSharpObjectType.Interface ||
                         method->IsAbstract)
                {
                    var methods = instance->Type->Methods;
                    *context.Callback = context.ThrowExecutionException($"Unable to find end-point method for \"{method->ToString()}\" in \"{instance->Type->ToString()}\"");
                    return;
                }
            }

            var argumentsInfo = CreateArguments(ref context, method, parameters.GenericParameters, argumentsOffset);

            if (!method->IsExtern && !method->HasBytecode)
            {
                *context.Callback = context.ThrowExecutionException($"Trying to call method \"{method->ToString()}\" without implementation");
                return;
            }

            *context.Callback = DSharpMethodExecutionCallback.Call(instance, method, argumentsInfo.GenericParameters, argumentsInfo.Arguments, extraScopeOffset);
        }

        private static void InstanceExecute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
            Instance.Execute(instruction, ref context);
        }

        #endregion

    }
}
