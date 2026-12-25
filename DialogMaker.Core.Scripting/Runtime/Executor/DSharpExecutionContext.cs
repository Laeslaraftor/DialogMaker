using DialogMaker.Core.Scripting.Runtime.Executor.Bytecode.Instructions;
using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
#if DEBUG
using System.Diagnostics;
using System.Runtime.CompilerServices;
#endif

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// D# execution context
    /// </summary>
    public unsafe struct DSharpExecutionContext(DSharpObjectsContainer objectsContainer, DSharpThread thread, DSharpRuntimeMethodInfo* currentMethod, DSharpMethodExecutor* executor, DSharpMethodExecutionCallback* callback)
    {
        /// <summary>
        /// Runtime types provider
        /// </summary>
        public DSharpRuntimeInformationProvider TypesProvider { get; } = thread.Executor.RuntimeTypesProvider;
        public IDSharpAssembly Assembly
        {
            get
            {
                _assembly ??= TypesProvider.GetManagedMember(CurrentMethod).Assembly;
                return _assembly;
            }
        }
        /// <summary>
        /// Current executing thread
        /// </summary>
        public DSharpStack Stack { get; } = thread.Stack;
        /// <summary>
        /// Current instruction index
        /// </summary>
        public readonly uint InstructionIndex
        {
            get => _executor->InstructionIndex;
            set => _executor->InstructionIndex = value;
        }
        /// <summary>
        /// Container of all created object
        /// </summary>
        public readonly DSharpObjectsContainer ObjectsContainer { get; } = objectsContainer;
        /// <summary>
        /// Current object instance. 
        /// It's property null when current member is static
        /// </summary>
        public readonly DSharpObject* ObjectInstance => _executor->ObjectInstance;
        /// <summary>
        /// Runtime information about current executing method
        /// </summary>
        public readonly DSharpRuntimeMethodInfo* CurrentMethod { get; } = currentMethod;
        /// <summary>
        /// <inheritdoc cref="DSharpMethodExecutor.ReferencedMembers"/>
        /// </summary>
        public readonly UnmanagedArray<Pointer<DSharpMetadataToken>> ReferencedMembers => _executor->ReferencedMembers;
        /// <summary>
        /// Current method local variables
        /// </summary>
        public readonly UnmanagedArray<DSharpExecutionLocalVariable>* LocalVariables => &_executor->LocalVariables;
        /// <summary>
        /// <inheritdoc cref="DSharpMethodExecutor.CurrentTryCatchFinallyId"/>
        /// </summary>
        public readonly int CurrentTryCatchFinallyId => _executor->CurrentTryCatchFinallyId;
        /// <summary>
        /// <inheritdoc cref="DSharpMethodExecutor.NextReturnInstructions"/>
        /// </summary>
        public readonly UnmanagedList<uint>* NextReturnInstructions => &_executor->NextReturnInstructions;
        /// <summary>
        /// <inheritdoc cref="DSharpMethodExecutor.NowClosingTryCatchFinallyBlock"/>
        /// </summary>
        public readonly bool NowClosingTryCatchFinallyBlock => _executor->NowClosingTryCatchFinallyBlock;
        /// <summary>
        /// <inheritdoc cref="DSharpMethodExecutor.HaveUnhandledException"/>
        /// </summary>
        public readonly bool HaveUnhandledException => _executor->HaveUnhandledException;
        /// <summary>
        /// <inheritdoc cref="DSharpMethodExecutor.UnhandledException"/>
        /// </summary>
        public readonly DSharpObject* UnhandledException => _executor->UnhandledException;
        /// <summary>
        /// Pointer to current operation executor callback
        /// </summary>
        public readonly DSharpMethodExecutionCallback* Callback = callback;

        private readonly DSharpMethodExecutor* _executor = executor;
        private IDSharpAssembly? _assembly;

        #region Controls

        /// <summary>
        /// Start new scope
        /// </summary>
        /// <returns>Started scope</returns>
        /// <exception cref="InvalidOperationException">Unable to get next scope because all allocated scopes already used</exception>
        public readonly DSharpStack.Scope StartScope()
        {
            var scopes = &_executor->LocalScopes;

            if (scopes->Count + 1 > scopes->Capacity)
            {
                throw new InvalidOperationException("Unable to get next scope because all allocated scopes already used");
            }

            var scope = Stack.StartScope();
            scopes->Add(scope);

            return scope;
        }
        /// <summary>
        /// Close current scope and remove all it values from stack
        /// </summary>
        public readonly void CloseCurrentScope()
        {
            var scopes = &_executor->LocalScopes;

            if (scopes->Count == 0)
            {
                return;
            }

            int lastIndex = scopes->Count - 1;
            var scope = _executor->LocalScopes[lastIndex];
            Stack.CloseScope(scope, 0);
            scopes->RemoveAt(lastIndex);
        }

        /// <summary>
        /// Start new try-catch-finally block
        /// </summary>
        /// <returns>Identifier of started try-catch-finally block</returns>
        public readonly int StartTryCatchFinally()
        {
            return _executor->CurrentTryCatchFinallyId++;
        }
        /// <summary>
        /// End current try-catch-finally block
        /// </summary>
        /// <returns>Is try-catch-finally block ended</returns>
        public readonly bool EndTryCatchFinally() => EndTryCatchFinally(_executor);

        /// <summary>
        /// Add finally block start instruction index for current try-catch-finally block
        /// </summary>
        /// <param name="instructionIndex">Index of instruction that represents start of finally block</param>
        /// <returns>Is finally block added</returns>
        public bool AddFinallyBlock(int instructionIndex)
        {
            int currentId = _executor->CurrentTryCatchFinallyId;

            for (int i = _executor->TryCatchFinallyDescriptions.Count - 1; i >= 0; i--)
            {
                var description = _executor->TryCatchFinallyDescriptions[i];

                if (description.TryCatchFinallyBlockId == currentId &&
                    description.IsFinallyBlock)
                {
                    return false;
                }
            }

            _executor->TryCatchFinallyDescriptions.Add(new()
            {
                TryCatchFinallyBlockId = currentId,
                InstructionIndex = (uint)instructionIndex,
                IsFinallyBlock = true
            });

            return true;
        }
        /// <summary>
        /// Add catch block for current try-catch-finally block
        /// </summary>
        /// <param name="exceptionType">Type of exception that specified catch block should handling</param>
        /// <param name="instructionIndex">Index of instruction that represents start of catch block</param>
        /// <returns>Is catch block added</returns>
        public readonly bool AddCatchBlock(DSharpRuntimeTypeInfo* exceptionType, int instructionIndex)
        {
            int currentId = _executor->CurrentTryCatchFinallyId;

            for (int i = _executor->TryCatchFinallyDescriptions.Count - 1; i >= 0; i--)
            {
                var description = _executor->TryCatchFinallyDescriptions[i];

                if (description.TryCatchFinallyBlockId == currentId &&
                    !description.IsFinallyBlock &&
                    description.ExceptionType == exceptionType)
                {
                    return false;
                }
            }

            _executor->TryCatchFinallyDescriptions.Add(new()
            {
                TryCatchFinallyBlockId = currentId,
                InstructionIndex = (uint)instructionIndex,
                IsFinallyBlock = false,
                ExceptionType = exceptionType
            });

            return true;
        }
        /// <summary>
        /// Try to get current try-catch-finally block finally start instruction index
        /// </summary>
        /// <param name="result">Instruction index of start finally block</param>
        /// <returns>Is instruction index successfully found</returns>
        public readonly bool TryGetCurrentFinallyBlockInstructionIndex(out uint result)
        {
            int currentId = _executor->CurrentTryCatchFinallyId;

            for (int i = _executor->TryCatchFinallyDescriptions.Count - 1; i >= 0; i--)
            {
                var description = _executor->TryCatchFinallyDescriptions[i];

                if (description.TryCatchFinallyBlockId == currentId &&
                    description.IsFinallyBlock)
                {
                    result = description.InstructionIndex;
                    return true;
                }
            }

            result = 0;
            return false;
        }

        /// <summary>
        /// Throw execution engine exception.
        /// This exception will be thrown in virtual machine, not in C#
        /// </summary>
        /// <param name="message">Exception message</param>
        public DSharpMethodExecutionCallback ThrowExecutionException(string message)
        {
            var throwMethod = TypesProvider.RuntimeHelperType.ThrowExecutionEngineExceptionMethod;
            var runtimeThrowMethod = TypesProvider.GetMethod(Assembly, throwMethod.MetadataToken);

            var messageInstance = ObjectsContainer.CreateString(message);
            Stack.PushReference(messageInstance);
            var args = DSharpCallInstructionExecutor.CreateArguments(ref this, runtimeThrowMethod);

            return DSharpMethodExecutionCallback.Call(null, runtimeThrowMethod, args);
        }
        /// <summary>
        /// Throw execution engine exception.
        /// This exception will be thrown in virtual machine, not in C#
        /// </summary>
        /// <param name="exception">Exception for throwing</param>
        public DSharpMethodExecutionCallback ThrowExecutionException(Exception exception)
        {
#if DEBUG
            Debug.WriteLine(exception);
#endif
            return ThrowExecutionException(exception.ToString());
        }
        /// <summary>
        /// Throw divide by zero exception
        /// </summary>
        public DSharpMethodExecutionCallback ThrowDivideByZeroException()
        {
            var throwMethod = TypesProvider.RuntimeHelperType.ThrowDivideByZeroExceptionMethod;
            var runtimeThrowMethod = TypesProvider.GetMethod(Assembly, throwMethod.MetadataToken);
            var args = DSharpCallInstructionExecutor.CreateArguments(ref this, runtimeThrowMethod);

            return DSharpMethodExecutionCallback.Call(null, runtimeThrowMethod, args);
        }

        /// <summary>
        /// Get referenced member at spcified index
        /// </summary>
        /// <typeparam name="T">Type of member</typeparam>
        /// <param name="index">Member reference index</param>
        /// <returns>Pointer to runtime information about referenced member</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly T* GetMemberInfo<T>(int index)
            where T : unmanaged
        {
            return (T*)_executor->ReferencedMembers[index].AsPointer();
        }

        /// <summary>
        /// Get type by metadata token. 
        /// This method automatically replace type that replaced by generic parameter
        /// </summary>
        /// <param name="metadataToken">Type metadata token</param>
        /// <returns>Runtime type info</returns>
        [Obsolete("Use types provider for getting runtime type", true)]
        public DSharpRuntimeTypeInfo* GetType(DSharpMetadataToken metadataToken)
        {
            //var genericParameters = _executor->GenericParameters;

            //if (genericParameters.Count > 0)
            //{
            //    for (int i = 0; i < genericParameters.Count; i++)
            //    {
            //        var pair = genericParameters[i];

            //        if (*pair.Key.AsPointer() == metadataToken)
            //        {
            //            return (DSharpRuntimeTypeInfo*)pair.Value.AsPointer();
            //        }
            //    }
            //}            

            return TypesProvider.GetRuntimeInfo(Assembly, metadataToken);
        }
        /// <summary>
        /// Replace specified type with generic parameter.
        /// If there no replaced type then it will return specified type back
        /// </summary>
        /// <param name="type">Type for replacing</param>
        /// <returns>Replaced type</returns>
        [Obsolete("Types replacing is outdated", true)]
        public readonly DSharpRuntimeTypeInfo* ReplaceType(DSharpRuntimeTypeInfo* type)
        {
            //if (_executor->GenericParameters.TryGetValue((DSharpMetadataToken*)type, out var result))
            //{
            //    return (DSharpRuntimeTypeInfo*)result.Value.AsPointer();
            //}

            return type;
        }
        /// <summary>
        /// Replace specified method with generic parameter.
        /// If there no replaced method then it will return specified method back
        /// </summary>
        /// <param name="method">Method for replacing</param>
        /// <returns>Replaced method</returns>
        [Obsolete("Methods replacing is outdated", true)]
        public readonly DSharpRuntimeMethodInfo* ReplaceMethod(DSharpRuntimeMethodInfo* method)
        {
            //if (_executor->GenericParameters.TryGetValue((DSharpMetadataToken*)method, out var result))
            //{
            //    return (DSharpRuntimeMethodInfo*)result.Value.AsPointer();
            //}

            return method;
        }
        /// <summary>
        /// Replace specified property with generic parameter.
        /// If there no replaced property then it will return specified property back
        /// </summary>
        /// <param name="property">Property for replacing</param>
        /// <returns>Replaced property</returns>
        [Obsolete("Properties replacing is outdated", true)]
        public readonly DSharpRuntimePropertyInfo* ReplaceProperty(DSharpRuntimePropertyInfo* property)
        {
            //if (_executor->GenericParameters.TryGetValue((DSharpMetadataToken*)property, out var result))
            //{
            //    return (DSharpRuntimePropertyInfo*)result.Value.AsPointer();
            //}

            return property;
        }
        /// <summary>
        /// Replace specified member with generic parameter.
        /// If there no replaced member then it will return specified member back
        /// </summary>
        /// <param name="memberToken">Member token for replacing</param>
        /// <returns>Replaced member</returns>
        [Obsolete("Members replacing is outdated", true)]
        public readonly DSharpMetadataToken* ReplaceMember(DSharpMetadataToken* memberToken)
        {
            //if (_executor->GenericParameters.TryGetValue(memberToken, out var result))
            //{
            //    return result.Value.AsPointer();
            //}

            return memberToken;
        }

        #endregion

        #region Static

        /// <summary>
        /// End current try-catch-finally block
        /// </summary>
        /// <returns>Is try-catch-finally block ended</returns>
        public static bool EndTryCatchFinally(DSharpMethodExecutor* executor)
        {
            int currentId = executor->CurrentTryCatchFinallyId;

            if (0 >= currentId)
            {
                return false;
            }

            while (true)
            {
                bool isDescriptionRemoved = false;

                for (int i = executor->TryCatchFinallyDescriptions.Count - 1; i >= 0; i--)
                {
                    var description = executor->TryCatchFinallyDescriptions[i];

                    if (description.TryCatchFinallyBlockId == currentId)
                    {
                        executor->TryCatchFinallyDescriptions.RemoveAt(i);
                        isDescriptionRemoved = true;
                        break;
                    }
                }

                if (!isDescriptionRemoved)
                {
                    break;
                }
            }

            executor->CurrentTryCatchFinallyId--;

            return true;
        }

        #endregion
    }
}
