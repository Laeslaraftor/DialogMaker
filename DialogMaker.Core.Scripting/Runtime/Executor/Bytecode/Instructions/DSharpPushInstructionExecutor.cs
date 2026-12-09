using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    /// <summary>
    /// Executor of <see cref="DSharpBytecodeOperation.Push"/> operation
    /// </summary>
    public unsafe class DSharpPushInstructionExecutor : DSharpInstructionExecutor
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
            var value = DSharpLiteralValue.Read(stream);

            if (value.IsNull)
            {
                return 1;
            }
            else if (value.IsString)
            {
                return 2 + (int)Math.Ceiling((float)value.AsString().Length * sizeof(char) / sizeof(nint));
            }
            else if (value.IsNumber)
            {
                return 1 + (int)Math.Ceiling((float)value.AsDSharpNumber().Size / sizeof(nint));
            }

            throw new DSharpException($"Invalid literal value: {value}");
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            var value = DSharpLiteralValue.Read(args.Stream);
            args.Arguments[0] = (nint)value.Type;

            if (value.IsString)
            {
                var text = value.AsString();
                args.Arguments[1] = text.Length;

                if (text.Length > 0)
                {
                    fixed (char* data = text)
                    {
                        Unsafe.CopyBlockUnaligned(args.Arguments.GetItemReference(2), data, sizeof(char) * (uint)text.Length);
                    }
                }
            }
            else if (value.IsNumber)
            {
                var number = value.AsDSharpNumber();
                number.Write(args.Arguments.GetItemReference(1));
            }
        }

        #endregion

        #region Static

        /// <summary>
        /// Global instance of <see cref="DSharpBytecodeOperation.Push"/> operation executor
        /// </summary>
        public static readonly DSharpPushInstructionExecutor Instance = new();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void InstanceExecute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
            var firstArg = (nint)instruction->Arguments.GetItemReference(0);
            var type = *(DSharpLiteralType*)firstArg;

            if (type == DSharpLiteralType.Null)
            {
                context.Stack.PushNull();
                return;
            }

            nint valuePointer = firstArg + sizeof(nint);

            if (type == DSharpLiteralType.String)
            {
                int length = (int)instruction->Arguments[1];
                DSharpObject* str;

                if (length == 0)
                {
                    str = context.ObjectsContainer.CreateString(0);
                }
                else
                {
                    var chars = (char*)instruction->Arguments.GetItemReference(2);
                    str = context.ObjectsContainer.CreateString(chars, length);
                }

                context.Stack.PushReference(str);
            }
            else
            {
                context.Stack.Push(type, valuePointer);
            }
        }

        #endregion
    }
}
