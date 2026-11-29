namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// Base class of all D# object handlers. It controls object lifecycle
    /// </summary>
    public unsafe abstract class DSharpObjectHandler : DSharpDisposable
    {
        public DSharpObjectHandler(DSharpVm vm)
            : this(new DSharpObjectHandlerData(vm, vm.ObjectsContainer))
        {
        }
        protected DSharpObjectHandler(DSharpObjectHandlerData data)
        {
            Data = data;

            var vm = data.Vm;
            var type = Type;
            var runtimeType = vm.RuntimeTypesProvider.GetRuntimeInfo(type);
            data.Instance = data.ObjectsContainer.CreateDotnetHandled(runtimeType);

            Initialize(type);
        }

        /// <summary>
        /// Assembly that currently executes
        /// </summary>
        public IDSharpAssembly Assembly => Data.Assembly;
        /// <summary>
        /// Current object type
        /// </summary>
        public abstract IDSharpType Type { get; }

        /// <summary>
        /// Size of raw object data in bytes
        /// </summary>
        protected int Size
        {
            get
            {
                GetNotNullInstance(out var instance);
                return DSharpObject.GetSize(instance);
            }
        }
        /// <summary>
        /// <inheritdoc cref="DSharpObjectHandlerData.Vm"/>
        /// </summary>
        protected DSharpVm Vm => Data.Vm;
        /// <summary>
        /// <inheritdoc cref="DSharpObjectHandlerData.ObjectsContainer"/>
        /// </summary>
        protected DSharpObjectsContainer ObjectsContainer => Data.ObjectsContainer;

        internal readonly DSharpObjectHandlerData Data;

        #region Controls

        /// <summary>
        /// Get current object instance raw data
        /// </summary>
        /// <returns>Pointer to raw object data</returns>
        protected byte* GetObjectDataUnsafe()
        {
            GetNotNullInstance(out var instance);
            return DSharpObject.GetData(instance);
        }
        /// <summary>
        /// Get current object instance raw data
        /// </summary>
        /// <returns>Span of raw object data</returns>
        protected Span<byte> GetObjectData()
        {
            GetNotNullInstance(out var instance);

            var data = DSharpObject.GetData(instance);
            var size = DSharpObject.GetSize(instance);

            return new(data, size);
        }
        /// <summary>
        /// Set bytes array as object raw data
        /// </summary>
        /// <param name="rawData">Bytes array that represents raw object data</param>
        /// <exception cref="ArgumentException">Provided data should have equals size to object</exception>
        protected void SetObjectData(byte[] rawData)
        {
            GetNotNullInstance(out var instance);

            var data = DSharpObject.GetData(instance);
            var size = DSharpObject.GetSize(instance);

            if (rawData.Length != size)
            {
                throw new ArgumentException("Provided data should have equals size to object", nameof(rawData));
            }

            fixed (byte* rawDataPointer = rawData)
            {
                Buffer.MemoryCopy(rawDataPointer, data, size, size);
            }
        }
        /// <summary>
        /// Set bytes span as object raw data
        /// </summary>
        /// <param name="rawData">Bytes span that represents raw object data</param>
        protected void SetObjectData(ReadOnlySpan<byte> rawData)
        {
            var data = GetObjectData();
            rawData.CopyTo(data);
        }

        /// <summary>
        /// Get constructor invocation info for initializing object instance.
        /// By default it returns constructor with no parameters if it exists
        /// </summary>
        /// <param name="type">Created type of object</param>
        /// <returns>Information for invoking constructor or null when initializing should be skipped</returns>
        /// <exception cref="InvalidOperationException">Type does not contains constructor without parameters</exception>
        protected virtual DSharpMethodInvocationInfo? GetConstructor(IDSharpType type)
        {
            var constructors = Type.GetConstructors();

            if (constructors.Length == 0)
            {
                return null;
            }

            foreach (var constructor in constructors)
            {
                if (constructor.ParametersCount == 0)
                {
                    return new(this, constructor, null);
                } 
            }

            throw new InvalidOperationException($"Type \"{Type}\" does not contains constructor without parameters");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            var data = Data;

            lock (data)
            {
                var instance = data.Instance;

                if (instance == null)
                {
                    return;
                }

                Data.ObjectsContainer.Free(instance);
                data.Instance = null;
            }
        }

        private void Initialize(IDSharpType type)
        {
            var constructorInfo = GetConstructor(type);

            if (constructorInfo == null)
            {
                return;
            }

            var constructor = constructorInfo.Value;

            Data.Vm.Call(Data.Instance, constructor.Method, constructor.Parameters);
        }
        private void GetNotNullInstance(out DSharpObject* instance)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);

            instance = Data.Instance;

            if (instance == null)
            {
                throw new InvalidOperationException("Object not initialized yet");
            }
        }

        #endregion
    }
}
