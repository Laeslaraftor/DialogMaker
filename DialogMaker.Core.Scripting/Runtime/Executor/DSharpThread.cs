using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using DialogMaker.Core.Scripting.Runtime.Generics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using static DialogMaker.Core.Scripting.Compiler.DSharpCaptureInfo;

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// D# thread
    /// </summary>
    /// <param name="executor">D# virtual machine</param>
    /// <param name="stackCapacity">Stack capacity in items</param>
    public unsafe class DSharpThread(DSharpVm executor, DSharpObjectsContainer objectsContainer, DSharpVmMemoryManager memoryManager, IDSharpExternalMethodsProvider externalMethodsProvider, int stackCapacity)
        : DSharpDisposable
    {
        /// <summary>
        /// Event that raises when thread state changes 
        /// </summary>
        public event EventHandler<ValueChangeEventArgs<DSharpThreadState>>? StateChanged;

        /// <summary>
        /// D# virtual machine
        /// </summary>
        public DSharpVm Executor { get; } = executor;
        /// <summary>
        /// Current thread stack
        /// </summary>
        public DSharpStack Stack { get; } = new(memoryManager, executor.RuntimeTypesProvider, stackCapacity);
        /// <summary>
        /// Is current thread executing
        /// </summary>
        public bool IsExecuting => State == DSharpThreadState.Started;
        /// <summary>
        /// Last exception that was thrown
        /// </summary>
        public ExceptionDispatchInfo? LastException { get; private set; }
        /// <summary>
        /// Current thread state
        /// </summary>
        public DSharpThreadState State
        {
            get;
            private set
            {
                if (field != value)
                {
                    DSharpThreadState oldValue;

                    lock (_lock)
                    {
                        oldValue = field;
                        field = value;
                    }

                    StateChanged?.Invoke(this, new(oldValue, value));
                }
            }
        }
        /// <summary>
        /// <inheritdoc cref="Thread.Name"/>
        /// </summary>
        public string? Name
        {
            get => _thread?.Name ?? field;
            set
            {
                if (_thread != null)
                {
                    _thread.Name = value;
                }
                else
                {
                    field = value;
                }
            }
        }
        /// <summary>
        /// <inheritdoc cref="Thread.IsBackground"/>
        /// </summary>
        public bool IsBackground
        {
            get => _thread?.IsBackground ?? field;
            set
            {
                if (_thread != null)
                {
                    _thread.IsBackground = value;
                }
                else
                {
                    field = value;
                }
            }
        }
        /// <summary>
        /// Value that returned by last executed thread
        /// </summary>
        public DSharpObject* LastReturnedValue { get; private set; }

        private readonly DSharpVmMemoryManager _memoryManager = memoryManager;
        private readonly DSharpObjectsContainer _objectsContainer = objectsContainer;
        private readonly IDSharpExternalMethodsProvider _externalMethodsProvider = externalMethodsProvider;
        private AutoResetEvent? _autoResetEvent;
        private Thread? _thread;
        private bool _isStopping;
#if NET9_0_OR_GREATER
        private readonly Lock _lock = new();
#else
        private readonly object _lock = new();
#endif

        private DSharpObject* _startInstance;
        private UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> _startGenericParameters;
        private UnmanagedArray<DSharpExecutionLocalVariable> _startArguments;
        private DSharpRuntimeMethodInfo* _startMethodInfo;

        #region Controls

        /// <summary>
        /// Wait for method completing execution.
        /// This method stops current thread and resumes it when
        /// thread state not <see cref="DSharpThreadState.Started"/>
        /// </summary>
        public void Wait()
        {
            while (!IsDisposed && IsExecuting)
            {
                Thread.Yield();
            }
        }

        /// <summary>
        /// Force stop thread
        /// </summary>
        public void Stop()
        {
            lock (_lock)
            {
                if (_isStopping || State == DSharpThreadState.Stopped)
                {
                    return;
                }

                _isStopping = true;

                if (_autoResetEvent != null)
                {
                    _autoResetEvent.Set();
                    _autoResetEvent.Dispose();
                    _autoResetEvent = null;
                }
            }
        }
        /// <summary>
        /// Start executing static method without parameters
        /// </summary>
        /// <param name="methodInfo">Static method without parameters for executing</param>
        public void Start(IDSharpMethodInfo methodInfo) => Start(null, methodInfo);
        /// <summary>
        /// Start executing method with specified D# object instance (for instance methods) and arguments
        /// </summary>
        /// <param name="instance">D# object instance for executing instance method. This parameters will be skipped for static methods</param>
        /// <param name="methodInfo">Method that need to execute</param>
        /// <param name="arguments">Execution arguments. Amount of argument should be equals to method parameters</param>
        /// <exception cref="ArgumentNullException">Non static method requires object instance</exception>
        /// <exception cref="InvalidOperationException">Unable to find runtime information about method</exception>
        public void Start(DSharpObject* instance, IDSharpMethodInfo methodInfo, params IEnumerable<DSharpLiteralValue>? arguments)
        {
            DSharpRuntimeMethodInfo* runtimeMethod = null;

            if (methodInfo.IsStatic)
            {
                var method = Executor.RuntimeTypesProvider.GetMethod(methodInfo);
            }
            else
            {
                if (instance == null)
                {
                    throw new ArgumentNullException($"Non static method \"{methodInfo}\" requires object instance", nameof(instance));
                }
                if (!instance->Type->TryGetMethod(methodInfo.MetadataToken, out runtimeMethod))
                {
                    throw new InvalidOperationException($"Unable to find runtime information about method \"{methodInfo}\" at \"{instance->Type->ToString()}\"");
                }
            }

            UnmanagedArray<DSharpExecutionLocalVariable> unmanagedArguments = default;
            var stack = Stack;
            int argumentsCount = 0;

            if (arguments != null)
            {
                foreach (var argument in arguments)
                {
                    Stack.Push(argument);
                    argumentsCount++;
                }
            }

            bool parametersBufferWasCreated = false;

            try
            {
                var parametersLength = runtimeMethod->ParametersType.Length;

                if (argumentsCount != parametersLength)
                {
                    throw new InvalidOperationException($"Method \"{runtimeMethod->ToString()}\" requires {parametersLength} parameters, but got {argumentsCount}");
                }

                parametersBufferWasCreated = true;
                var frame = stack.Push(DSharpStackValueType.MethodParametersBuffer, sizeof(DSharpExecutionLocalVariable) * parametersLength);
                var variables = (DSharpExecutionLocalVariable*)frame->StackPointer;

                for (int i = 0; i < parametersLength; i++)
                {
                    variables->ParameterInfo = runtimeMethod->ParametersType[i];
                    variables->Buffer = stack.PeekOnlyValues((uint)(parametersLength - i - 1));
                }

                unmanagedArguments = new(variables, parametersLength);
            }
            finally
            {
                if (argumentsCount > 0)
                {
                    stack.PopCount((uint)(argumentsCount + (parametersBufferWasCreated ? 1 : 0)));
                }
            }

            Start(instance, default, unmanagedArguments, runtimeMethod);
        }
        /// <summary>
        /// Start executing method with specified D# object instance (for instance methods) and arguments
        /// </summary>
        /// <param name="instance">D# object instance for executing instance method. This parameters will be skipped for static methods</param>
        /// <param name="methodInfo">Method that need to execute</param>
        /// <param name="arguments">Execution arguments. Amount of argument should be equals to method parameters</param>
        /// <exception cref="ArgumentNullException">Non static method requires object instance</exception>
        /// <exception cref="InvalidOperationException">Unable to find runtime information about method</exception>
        public void Start(DSharpObject* instance, IDSharpMethodInfo methodInfo, UnmanagedArray<DSharpExecutionLocalVariable> arguments = default)
        {
            if (methodInfo.IsStatic)
            {
                var method = Executor.RuntimeTypesProvider.GetMethod(methodInfo);
                Start(null, default, default, method);
                return;
            }
            if (instance == null)
            {
                throw new ArgumentNullException($"Non static method \"{methodInfo}\" requires object instance", nameof(instance));
            }
            if (!instance->Type->TryGetMethod(methodInfo.MetadataToken, out var runtimeMethod))
            {
                throw new InvalidOperationException($"Unable to find runtime information about method \"{methodInfo}\" at \"{instance->Type->ToString()}\"");
            }

            Start(instance, default, arguments, runtimeMethod);
        }
        /// <summary>
        /// Start method executing
        /// </summary>
        /// <param name="instance">Object instance that contains method for executing</param>
        /// <param name="genericParameters">Method generic parameters</param>
        /// <param name="arguments">Method calling arguments</param>
        /// <param name="methodInfo">Method for executing</param>
        /// <returns>Value that executed method returned</returns>
        /// <exception cref="InvalidOperationException">Thread already executing</exception>
        /// <exception cref="InvalidOperationException">Stopped thread cannot be started</exception>
        public void Start(DSharpObject* instance, UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> genericParameters, UnmanagedArray<DSharpExecutionLocalVariable> arguments, DSharpRuntimeMethodInfo* methodInfo)
        {
            lock (_lock)
            {
                if (IsExecuting)
                {
                    throw new InvalidOperationException("Thread already executing");
                }
                if (State == DSharpThreadState.Stopped)
                {
                    throw new InvalidOperationException("Stopped thread cannot be started");
                }

                State = DSharpThreadState.Started;
                Thread thread;

                if (_thread == null)
                {
                    thread = new(ThreadLoop)
                    {
                        Name = Name,
                        IsBackground = IsBackground
                    };

                    _thread = thread;
                }
                else
                {
                    thread = _thread;
                }

                _startInstance = instance;
                _startGenericParameters = genericParameters;
                _startArguments = arguments;
                _startMethodInfo = methodInfo;

                if (_autoResetEvent != null)
                {
                    _autoResetEvent.Set();
                }
                else
                {
                    thread.Start();
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            Stop();
        }

        private DSharpObject* ThreadLoop(DSharpObject* instance, UnmanagedArray<Pointer<DSharpRuntimeTypeInfo>> genericParameters, UnmanagedArray<DSharpExecutionLocalVariable> arguments, DSharpRuntimeMethodInfo* methodInfo)
        {
            var typesProvider = Executor.RuntimeTypesProvider;
            var objectContainer = _objectsContainer;
            var stack = Stack;
            var startMethod = methodInfo;
            DSharpMethodExecutor* methodExecutor = null;
            bool continueExecuting = false;

            do
            {
                if (_isStopping || IsDisposed)
                {
                    return null;
                }
                if (methodInfo->IsExtern)
                {
                    if (typesProvider.Assembly.GetType(methodInfo->MetadataToken) is not IDSharpMethodInfo assemblyMethodInfo)
                    {
                        throw new InvalidOperationException($"Unable to find information about method: {methodInfo->MetadataToken}");
                    }

                    DSharpExternalMethod? externalMethod = null;

                    if (instance != null && instance->DotnetId != 0 &&
                        objectContainer.TryGetDotnetWrapper(instance->DotnetId, out var wrapper))
                    {
                        externalMethod = wrapper.GetMethod(assemblyMethodInfo);
                    }

                    externalMethod ??= _externalMethodsProvider.GetMethod(assemblyMethodInfo);

                    if (externalMethod != null)
                    {
                        DSharpExternalCallingArgs args = new(instance, methodInfo, genericParameters, arguments, stack, Executor.Assembly);
                        var result = externalMethod(args);
                        uint popOffset = 0;

                        if (result != null)
                        {
                            popOffset = 1;

                            if (result != DSharpExternalMethodResult.Stack)
                            {
                                var resultValue = result.Value;

                                if (resultValue.IsObject)
                                {
                                    stack.PushReference(resultValue.AsObject());
                                }
                                else if (resultValue.IsLiteralValue)
                                {
                                    var literalValue = resultValue.AsLiteralValue();

                                    if (literalValue.IsString)
                                    {
                                        var strObject = objectContainer.CreateString(literalValue.AsString());
                                        stack.PushReference(strObject);
                                    }
                                    else
                                    {
                                        stack.Push(literalValue);
                                    }
                                }
                                else
                                {
                                    stack.PushNull();
                                }
                            }
                        }
                        if (stack.Count > popOffset)
                        {
                            var lastValue = stack.Peek(popOffset);

                            if (lastValue.ValueType == DSharpStackValueType.MethodParametersBuffer)
                            {
                                stack.Pop(popOffset);
                            }
                        }

                        instance = methodExecutor->ObjectInstance;
                        methodInfo = methodExecutor->MethodInfo;
                        arguments = methodExecutor->Arguments;
                        genericParameters = methodExecutor->GenericParameters;
                        continueExecuting = true;
                        continue;
                    }

                    throw new NotImplementedException($"External method for \"{assemblyMethodInfo}\" not found");
                }
                if (!methodInfo->IsStatic && instance == null)
                {
                    throw new InvalidOperationException("Unable to start executing non static method without object instance");
                }
                if (!methodInfo->IsStatic && !instance->Type->IsInheritFrom(methodInfo->DeclaringType))
                {
                    throw new DSharpException($"Unable to invoke method \"{methodInfo->ToString()}\" ({methodInfo->MetadataToken}){(methodExecutor->PreviousExecutor != null ? $" at {methodExecutor->PreviousExecutor->MethodInfo->Name} " : string.Empty)} with object instance \"{instance->Type->ToString()}\" ({instance->Type->MetadataToken}) that not declares calling method");
                }

                if (!continueExecuting)
                {
                    DSharpMethodExecutionCallback lastCallback = default;

                    if (methodExecutor != null)
                    {
                        lastCallback = methodExecutor->LastCallback.GetValueOrDefault();
                    }

                    var bytecode = typesProvider.GetRuntimeBytecode(methodInfo);
                    int variablesCount = bytecode->Variables.Length;
                    int referencedMembersCount = bytecode->ReferencedMembers.Length;
                    uint catchFinallyCount = bytecode->CatchBlocksCount + bytecode->FinallyBlocksCount;
                    int referencedMembersSize = 0;
                    DSharpRuntimeExecutingGenericParametersProvider? genericParametersProvider = null;
                    int firstReplacedReferencedMemberIndex = -1;
                    DSharpMetadataToken* firstReplacedReferencedMember = null;

                    if (!genericParameters.IsNull && genericParameters.Length > 0)
                    {
                        genericParametersProvider = new(typesProvider, methodInfo, genericParameters);
                        var normalProvider = genericParametersProvider.Value;

                        for (int i = 0; i < referencedMembersCount; i++)
                        {
                            var runtimeMember = bytecode->ReferencedMembers[i].AsPointer();
                            var managedMember = typesProvider.GetManagedMember(runtimeMember);

                            if (managedMember.TryMakeGenericRecursive(normalProvider, out var replacedMember))
                            {
                                firstReplacedReferencedMember = typesProvider.GetMember(replacedMember);
                                firstReplacedReferencedMemberIndex = i;
                                referencedMembersSize = referencedMembersCount * sizeof(Pointer<DSharpMetadataToken>);
                                break;
                            }
                        }
                    }

                    int extraSize = variablesCount * sizeof(DSharpExecutionLocalVariable) +
                                    referencedMembersSize +
                                    (int)bytecode->ScopesCount * sizeof(DSharpStack.Scope) +
                                    (int)catchFinallyCount * sizeof(DSharpTryCatchFinallyDescription) +
                                    (int)bytecode->FinallyBlocksCount * sizeof(uint);


                    var newMethodExecutor = stack.PushMethodExecutor(methodInfo, extraSize, lastCallback.ExtraScopeOffset);
                    MemoryBuilder builder = new((nint)newMethodExecutor + sizeof(DSharpMethodExecutor), extraSize);

                    if (arguments.Length > 0)
                    {
                        newMethodExecutor->Scope.StackCount--;
                    }

                    newMethodExecutor->ObjectInstance = instance;
                    newMethodExecutor->Bytecode = bytecode;
                    newMethodExecutor->GenericParameters = genericParameters;
                    newMethodExecutor->Arguments = arguments;
                    newMethodExecutor->PreviousExecutor = methodExecutor;
                    newMethodExecutor->LocalVariables = builder.AllocateArray<DSharpExecutionLocalVariable>(variablesCount);
                    newMethodExecutor->TryCatchFinallyDescriptions = builder.AllocateArray<DSharpTryCatchFinallyDescription>((int)catchFinallyCount);
                    newMethodExecutor->NextReturnInstructions = builder.AllocateArray<uint>((int)bytecode->FinallyBlocksCount);
                    newMethodExecutor->LocalScopes = builder.AllocateArray<DSharpStack.Scope>((int)bytecode->ScopesCount);
                    newMethodExecutor->InstructionIndex = 0;
                    newMethodExecutor->HaveUnhandledException = false;
                    newMethodExecutor->UnhandledException = null;
                    newMethodExecutor->CurrentTryCatchFinallyId = 0;
                    newMethodExecutor->NowClosingTryCatchFinallyBlock = false;

                    if (methodInfo->MethodType == DSharpMethodType.Initializer &&
                        !methodInfo->IsStatic)
                    {
                        if (instance->IsInitialized)
                        {
                            throw new InvalidOperationException($"Unable to call initialized on initialized object: {instance->ToString()}");
                        }

                        instance->IsInitialized = true;
                    }

                    if (firstReplacedReferencedMember != null && genericParametersProvider != null)
                    {
                        var normalProvider = genericParametersProvider.Value;
                        var referencedMembers = builder.AllocateArray<Pointer<DSharpMetadataToken>>(referencedMembersCount);

                        if (firstReplacedReferencedMemberIndex > 0)
                        {
                            Unsafe.CopyBlockUnaligned(referencedMembers.GetItemReference(0), bytecode->ReferencedMembers.GetItemReference(0), (uint)(firstReplacedReferencedMemberIndex * sizeof(Pointer<DSharpMetadataToken>)));
                        }

                        referencedMembers[firstReplacedReferencedMemberIndex] = firstReplacedReferencedMember;

                        for (int i = firstReplacedReferencedMemberIndex + 1; i < referencedMembersCount; i++)
                        {
                            var runtimeMember = bytecode->ReferencedMembers[i].AsPointer();
                            var managedMember = typesProvider.GetManagedMember(runtimeMember);

                            if (managedMember.TryMakeGenericRecursive(normalProvider, out var replacedMember))
                            {
                                referencedMembers[i] = typesProvider.GetMember(replacedMember);
                            }
                            else
                            {
                                referencedMembers[i] = runtimeMember;
                            }
                        }

                        newMethodExecutor->ReferencedMembers = referencedMembers;
                    }
                    else
                    {
                        newMethodExecutor->ReferencedMembers = bytecode->ReferencedMembers;
                    }

                    for (int i = arguments.Length; i < bytecode->Variables.Length; i++)
                    {
                        var variable = bytecode->Variables[i];

                        if (variable.TypeReferenceIndex != -1)
                        {
                            variable.Type = (DSharpRuntimeTypeInfo*)newMethodExecutor->ReferencedMembers[variable.TypeReferenceIndex].AsPointer();
                        }

                        newMethodExecutor->LocalVariables[i] = DSharpExecutionLocalVariable.Create(stack, variable);
                    }
                    for (int i = 0; i < arguments.Length; i++)
                    {
                        newMethodExecutor->LocalVariables[i] = arguments[i];
                    }

                    methodExecutor = newMethodExecutor;
                }
                else
                {
                    continueExecuting = false;

                    if (methodExecutor->HaveUnhandledException && !methodExecutor->NowClosingTryCatchFinallyBlock)
                    {
                        if (!HandleException(methodExecutor->UnhandledException))
                        {
                            continue;
                        }
                    }

                    var lastCallback = methodExecutor->LastCallback;

                    if (lastCallback != null &&
                        lastCallback.Value.Type == DSharpMethodExecutionCallbackType.InitializeObject &&
                        lastCallback.Value.ObjectInstance->Type->Initializer != null)
                    {
                        var newCallback = lastCallback.Value;
                        newCallback.Type = DSharpMethodExecutionCallbackType.RequiredCallingNextMethod;
                        methodExecutor->LastCallback = newCallback;
                        SetNextMethod(newCallback);
                        continue;
                    }
                }

                var callback = DSharpMethodExecutor.Execute(methodExecutor, objectContainer, this);

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                void Unwind(uint offset = 0)
                {
                    var methodScope = methodExecutor->Scope;
                    var unhandledException = methodExecutor->UnhandledException;
                    var haveUnhandledException = methodExecutor->HaveUnhandledException;

                    methodExecutor = methodExecutor->PreviousExecutor;

                    if (methodExecutor != null)
                    {
                        genericParameters = methodExecutor->GenericParameters;
                        instance = methodExecutor->ObjectInstance;
                        methodInfo = methodExecutor->MethodInfo;
                        arguments = methodExecutor->Arguments;
                        methodExecutor->HaveUnhandledException |= haveUnhandledException;

                        if (unhandledException != null)
                        {
                            methodExecutor->UnhandledException = unhandledException;
                        }
                    }

                    continueExecuting = true;
                    stack.CloseScope(methodScope, offset);

                    if (unhandledException != null)
                    {
                        stack.PushReference(unhandledException);
                    }
                }
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                void SetException(DSharpObject* exception)
                {
                    methodExecutor->HaveUnhandledException = true;
                    methodExecutor->UnhandledException = exception;
                }
                bool HandleException(DSharpObject* exception)
                {
                    if (methodExecutor->NowClosingTryCatchFinallyBlock)
                    {
                        methodExecutor->NowClosingTryCatchFinallyBlock = false;
                        exception = methodExecutor->UnhandledException;
                    }
                    if (DSharpMethodExecutor.TryFindCatchBlockForException(methodExecutor, exception, out var catchBlock) &&
                        !catchBlock->AlreadyUsed)
                    {
                        catchBlock->AlreadyUsed = true;

                        if (catchBlock->IsFinallyBlock)
                        {
                            SetException(exception);
                            methodExecutor->NowClosingTryCatchFinallyBlock = true;
                            (&methodExecutor->NextReturnInstructions)->Add(methodExecutor->InstructionIndex + 1);
                            methodExecutor->InstructionIndex = catchBlock->InstructionIndex;
                            continueExecuting = true;
                            return true;
                        }
                        if (exception != null)
                        {
                            var frame = stack.Peek();

                            if (frame.ValueType != DSharpStackValueType.Reference ||
                                frame.ReadReference() != (nint)exception)
                            {
                                stack.PushReference(exception);
                            }
                        }

                        methodExecutor->HaveUnhandledException = false;
                        methodExecutor->InstructionIndex = catchBlock->InstructionIndex;
                        stack.PushReference(exception);

                        if (!methodExecutor->ContainsFinallyBlock(catchBlock->TryCatchFinallyBlockId, out _))
                        {
                            DSharpExecutionContext.EndTryCatchFinally(methodExecutor);
                        }

                        continueExecuting = true;

                        return true;
                    }
                    else if (methodExecutor->PreviousExecutor != null)
                    {
                        SetException(exception);
                        Unwind();

                        return false;
                    }
                    else
                    {
                        if (exception == null)
                        {
                            throw new DSharpExecutionEngineException($"Unhandled exception at \"{methodInfo->ToString()}\":{methodExecutor->InstructionIndex}");
                        }

                        var message = DSharpObjectConverter.GetMessage(exception);
                        throw new DSharpExecutionEngineException($"Unhandled exception \"{exception->ToString()}\": {message}{Environment.NewLine}   at \"{methodInfo->ToString()}\":{methodExecutor->InstructionIndex}", exception);
                    }
                }
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                void SetNextMethod(DSharpMethodExecutionCallback callback)
                {
                    methodInfo = callback.NextMethod;
                    instance = callback.ObjectInstance;
                    arguments = callback.CallingArguments;
                    genericParameters = callback.CallingGenericParameters;
                    continueExecuting = false;
                }

                if (callback.Type == DSharpMethodExecutionCallbackType.ExecutionComplete)
                {
                    Unwind(0);
                }
                else if (callback.Type == DSharpMethodExecutionCallbackType.Returned)
                {
                    uint offset = methodInfo->ReturnType != null ? 1u : 0u;
                    Unwind(offset);
                }
                else if (callback.Type == DSharpMethodExecutionCallbackType.InitializeObject)
                {
                    if (callback.ObjectInstance == null)
                    {
                        throw new InvalidOperationException("Unable initialize object instance when instance not provided");
                    }
                    if (callback.ObjectInstance->Type->Initializer != null)
                    {
                        methodInfo = callback.ObjectInstance->Type->Initializer;
                        instance = callback.ObjectInstance;
                        arguments = default;
                        genericParameters = default;

                        continue;
                    }

                    SetNextMethod(callback);
                }
                else if (callback.Type == DSharpMethodExecutionCallbackType.RequiredCallingNextMethod)
                {
                    SetNextMethod(callback);
                }
                else if (callback.Type == DSharpMethodExecutionCallbackType.UnhandledException)
                {
                    HandleException(callback.UnhandledException);
                }
            }
            while (methodExecutor != null);

            if (startMethod == methodInfo &&
                startMethod->ReturnType != null && stack.Count > 0)
            {
                return stack.PeekOnlyValues().ReadAsObject();
            }

            return null;
        }

        private void ThreadLoop()
        {
            try
            {
                while (!IsDisposed)
                {
                    State = DSharpThreadState.Started;
                    var instance = _startInstance;
                    var genericParameters = _startGenericParameters;
                    var arguments = _startArguments;
                    var methodInfo = _startMethodInfo;

                    if (methodInfo == null)
                    {
                        throw new InvalidOperationException("Unable to start thread without method info");
                    }

                    _startInstance = null;
                    _startGenericParameters = default;
                    _startArguments = default;
                    _startMethodInfo = null;

                    LastReturnedValue = ThreadLoop(instance, genericParameters, arguments, methodInfo);

                    lock (_lock)
                    {
                        if (_isStopping)
                        {
                            break;
                        }

                        _autoResetEvent ??= new(false);
                        State = DSharpThreadState.Suspended;
                        _autoResetEvent.WaitOne();
                    }
                }
            }
            catch (Exception error)
            {
#if DEBUG
                Console.WriteLine(error);
#endif
                LastException = ExceptionDispatchInfo.Capture(error);
            }
            finally
            {
                lock (_lock)
                {
                    State = DSharpThreadState.Stopped;

                    if (_isStopping)
                    {
                        _isStopping = false;
                    }
                }
            }
        }

        #endregion

        #region Constants

        /// <summary>
        /// Default size of stack for thread in frames.
        /// 1KB per frame
        /// </summary>
        public const int DefaultStackCapacity = 1024;
        internal const int MulticoreWaitIterations = 10;
        internal const int WaitIterations = 1;

        #endregion
    }
}
