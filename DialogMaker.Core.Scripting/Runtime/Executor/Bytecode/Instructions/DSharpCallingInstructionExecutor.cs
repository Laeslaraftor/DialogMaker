using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Runtime.CompilerServices;
using static DialogMaker.Core.Scripting.Runtime.Executor.DSharpStack;

namespace DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions
{
    public unsafe abstract class DSharpCallingInstructionExecutor<T> : DSharpInstructionExecutor
        where T : unmanaged
    {
        #region Controls

        public override void Execute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context)
        {
            var args = instruction->Arguments;
            var memberIndex = (int)args[0];
            var member = context.GetMemberInfo<T>(memberIndex);
            var callingType = (DSharpMethodCallingType)args[1];
            UnmanagedArray<nint> genericParameters;

            if (args.Length > 2)
            {
                genericParameters = args.Slice(2);
            }
            else
            {
                genericParameters = default;
            }

            member = ReplaceMember(instruction, ref context, member);

            DSharpObject* instance = null;
            var argumentsCount = (uint)GetArgumentsCount(member);

            if (!IsStatic(member))
            {
#if DEBUG
                if (CheckStackValues(instruction, ref context, (int)argumentsCount + 1))
                {
                    return;
                }
#endif

                instance = GetInstance(ref context, argumentsCount, throwOnError: true);

                if (instance == null)
                {
                    return;
                }
            }

            Execute(instruction, ref context, new()
            {
                Member = member,
                Instance = instance,
                CallingType = callingType,
                GenericParameters = genericParameters,
                ArgumentsCount = argumentsCount
            });
        }

        public override int GetArgumentsCount(DSharpRuntimeInformationProvider typesProvider, UnmanagedStream* stream)
        {
            stream->ReadMetadataTokenIndex();
            stream->Read<DSharpMethodCallingType>();
            bool hasGenerics = stream->Read<bool>();
            int replacesCount = 0;

            if (hasGenerics)
            {
                replacesCount += stream->Read<int>();

                for (int i = 0; i < replacesCount; i++)
                {
                    stream->ReadMetadataTokenIndex();
                }
            }

            return replacesCount + 2;
        }
        public override void ReadArguments(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args)
        {
            var methodToken = args.ReadMetadataTokenIndex();
            var callingType = args.Stream->Read<DSharpMethodCallingType>();
            bool hasGenerics = args.Stream->Read<bool>();

            args.Arguments[0] = methodToken;
            args.Arguments[1] = (nint)callingType;

            if (hasGenerics)
            {
                var replacesCount = args.Stream->Read<int>();

                for (int i = 2; i < replacesCount + 2; i++)
                {
                    args.Arguments[i] = args.ReadMetadataTokenIndex();
                }
            }
        }

        protected abstract void Execute(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, CallingExecutionParameters parameters);

        protected abstract T* GetMember(DSharpRuntimeInformationProvider typesProvider, in DSharpInstructionArgumentsParseArgs args, DSharpMetadataToken metadataToken);
        protected abstract T* ReplaceMember(DSharpRuntimeInstruction* instruction, ref DSharpExecutionContext context, T* member);
        protected abstract bool IsStatic(T* member);
        protected virtual int GetArgumentsCount(T* member)
        {
            return 0;
        }

        #endregion

        #region Static

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static UnmanagedArray<DSharpExecutionLocalVariable> CreateArguments(ref DSharpExecutionContext context, DSharpRuntimeMethodInfo* methodInfo, uint offset = 0)
        {
            return CreateArguments(ref context, methodInfo, default, offset).Arguments;
        }
        internal static ArgumentsInfo CreateArguments(ref DSharpExecutionContext context, DSharpRuntimeMethodInfo* methodInfo, UnmanagedArray<nint> genericParameters, uint offset = 0)
        {
            var parametersCount = methodInfo->ParametersType.Length;
            var genericParametersCount = genericParameters.Length;
            var genericTypes = methodInfo->GenericTypes.Cast<Pointer<DSharpRuntimeTypeInfo>>();

            if (parametersCount == 0 && genericParametersCount == 0)
            {
                return new();
            }

            int variablesExtraSize = 0;

            for (int i = 0; i < parametersCount; i++)
            {
                var parameterInfo = methodInfo->ParametersType[i];

                if (parameterInfo.Mode == DSharpMethodParameterMode.Ref)
                {
                    variablesExtraSize += parameterInfo.Type->IsValueType ? sizeof(DSharpObject) : sizeof(nint);
                }
                else if (parameterInfo.Type->IsValueType &&
                         !parameterInfo.Type->ConverterInfo.IsNumber)
                {
                    variablesExtraSize += parameterInfo.Type->ItemSize +  sizeof(DSharpObject);
                }

            }

            int variablesSize = sizeof(DSharpExecutionLocalVariable) * parametersCount;
            var argsFrame = *context.Stack.Push(DSharpStackValueType.MethodParametersBuffer, variablesSize + variablesExtraSize +
                                                                                             sizeof(Pointer<DSharpRuntimeTypeInfo>) * genericParametersCount);
            UnmanagedArray<DSharpExecutionLocalVariable> arguments = new(argsFrame.StackPointer, parametersCount);
            UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> generics = new(argsFrame.StackPointer + variablesSize + variablesExtraSize, genericParametersCount);
            MemoryBuilder parametersBuilder = new(argsFrame.StackPointer + variablesSize, variablesExtraSize);

            for (int i = 0; i < parametersCount; i++)
            {
                var peekOffset = (uint)(parametersCount - 1 - i) + offset;
                var frame = context.Stack.PeekOnlyValues(peekOffset);
                var parameterInfo = methodInfo->ParametersType[i];

                if (parameterInfo.Mode == DSharpMethodParameterMode.Ref)
                {
                    var addressPointer = frame.ReadAsObject();
                    nint buffer;

                    if (parameterInfo.Type->IsValueType)
                    {
                        buffer = parametersBuilder.Allocate(sizeof(DSharpObject));
                        frame.ValueType = DSharpStackValueType.Structure;
                        frame.IsNumber = parameterInfo.Type->ConverterInfo.IsNumber;
                        var obj = (DSharpObject*)buffer;
                        *obj = new()
                        {
                            Type = parameterInfo.Type,
                            Attributes = DSharpObjectAttributes.StoredInBuffer |
                                         DSharpObjectAttributes.Initialized |
                                         DSharpObjectAttributes.RedirectData,
                            Extra = (void*)DSharpObjectConverter.ToIntPtr(addressPointer)
                        };
                    }
                    else
                    {
                        buffer = DSharpObjectConverter.ToIntPtr(addressPointer);
                        frame.ValueType = DSharpStackValueType.Reference;
                        frame.IsNumber = false;
                    }

                    frame.StackPointer = buffer;
                }
                else if (frame.ValueType == DSharpStackValueType.Reference &&
                         parameterInfo.Type->IsValueType)
                {
                    var original = frame.ReadAsObject();
                    var buffer = parametersBuilder.Allocate(sizeof(DSharpObject));
                    frame.ValueType = DSharpStackValueType.Structure;
                    frame.IsNumber = parameterInfo.Type->ConverterInfo.IsNumber;
                    var obj = (DSharpObject*)buffer;
                    *obj = new()
                    {
                        Type = parameterInfo.Type,
                        Attributes = DSharpObjectAttributes.StoredInBuffer |
                                     DSharpObjectAttributes.Initialized
                    };

                    DSharpObject.Copy(original, obj);

                    frame.StackPointer = buffer;
                }

                arguments[i] = new()
                {
                    ParameterInfo = parameterInfo,
                    Buffer = frame
                };
            }

            for (int i = 0; i < genericParametersCount; i += 2)
            {
                generics[i] = context.GetMemberInfo<DSharpRuntimeTypeInfo>((int)genericParameters[i]);
            }

            return new()
            {
                Arguments = arguments,
                GenericParameters = generics
            };
        }


        #endregion

        #region Structs

        public struct CallingExecutionParameters
        {
            public T* Member;
            public DSharpObject* Instance;
            public DSharpMethodCallingType CallingType;
            public UnmanagedArray<nint> GenericParameters;
            public uint ArgumentsCount;
        }
        internal struct ArgumentsInfo
        {
            public UnmanagedArray<DSharpExecutionLocalVariable> Arguments;
            public UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> GenericParameters;
        }

        #endregion
    }
}
