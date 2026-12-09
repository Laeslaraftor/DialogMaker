using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// Objects instances container
    /// </summary>
    public unsafe class DSharpObjectsContainer : DSharpDisposable
    {
        public DSharpObjectsContainer(IDSharpAssembly assembly, DSharpVmMemoryManager memoryManager, DSharpRuntimeInformationProvider runtimeInformationProvider, IDSharpDotnetObjectsFabric dotnetObjectsFabric)
        {
            Assembly = assembly;
            _runtimeInformationProvider = runtimeInformationProvider;
            _memoryManager = memoryManager;
            _waitersPool = new(CreateWaiterThread);
            _resetEventsFabric = _resetEventsPool.GetElement;
            _dotnetObjectsFabric = dotnetObjectsFabric;
        }

        /// <summary>
        /// D# assembly
        /// </summary>
        public IDSharpAssembly Assembly { get; }

        private readonly Dictionary<nint, WaiterThread> _lockedObjectsWaiters = [];
        private readonly List<nint> _objects = [];
        private readonly DSharpRuntimeInformationProvider _runtimeInformationProvider;
        private readonly DSharpVmMemoryManager _memoryManager;
        private readonly ElementsPool<WaiterThread> _waitersPool;
        private readonly ElementsPool<AutoResetEvent> _resetEventsPool = new();
        private readonly Func<AutoResetEvent> _resetEventsFabric;
        private readonly IDSharpDotnetObjectsFabric _dotnetObjectsFabric;
        private readonly Dictionary<int, DSharpDotnetObject> _dotnetObjects = [];
#if NET9_0_OR_GREATER
        private readonly Lock _lockerLock = new();
#else
        private readonly object _lockerLock = new();
#endif
        private int _dotnetObjectIndex = int.MinValue;
        private DSharpObject* _emptyString;

        #region Controls

        /// <summary>
        /// Create new instance of object with specified type that lifecycle was controls by .NET
        /// </summary>
        /// <param name="type">Type of new instance</param>
        /// <returns>New instance of D# object</returns>
        internal DSharpObject* CreateDotnetHandled(DSharpRuntimeTypeInfo* type)
        {
            var obj = Create(type);
            obj->Attributes |= DSharpObjectAttributes.DotnetLifecycle;

            return obj;
        }
        /// <summary>
        /// Free D# object instance
        /// </summary>
        /// <param name="instance">D# object instance that should be cleared</param>
        /// <returns><c>True</c> when object instance was successfully cleared, otherwise - <c>False</c></returns>
        internal bool Free(DSharpObject* instance)
        {
            if (_objects.Remove((nint)instance))
            {
                return _memoryManager.Free(instance);
            }

            return false;
        }

        /// <summary>
        /// Create new instance of object with specified type
        /// </summary>
        /// <param name="type">Type of new instance</param>
        /// <returns>New instance of D# object</returns>
        public DSharpObject* Create(DSharpRuntimeTypeInfo* type)
        {
            return Create(type, type->Size);
        }
        /// <summary>
        /// Create new instance of array with specified type
        /// </summary>
        /// <param name="type">Type of new array</param>
        /// <param name="length">Array length</param>
        /// <param name="stack">Stack for creating array at stack (for span)</param>
        /// <returns>New instance of D# array</returns>
        public DSharpObject* CreateArray(DSharpRuntimeTypeInfo* type, int length, DSharpStack? stack)
        {
            var itemType = (DSharpRuntimeTypeInfo*)type->GenericParameters[0];
            var itemsSize = itemType->ItemSize;
            var size = itemsSize * length;
            DSharpObject* obj;

            if (type->IsValueType)
            {
                if (stack == null)
                {
                    throw new ArgumentException($"Stack not provided for creating span");
                }

                var buffer = stack.AllocateBuffer(size);
                var spanFrame = stack.PushStructureRef(type, true);

                buffer->FrameInfo = spanFrame;
                spanFrame->Buffer = buffer;
                obj = (DSharpObject*)spanFrame->StackPointer;

                Setup(obj, DSharpObjectAttributes.StoredInBuffer, type, false);

                if (!type->TryGetField("_itemsPointer", out var itemsPointerField) ||
                    !type->TryGetField("_length", out var lengthField) ||
                    !type->TryGetField("_items", out var itemsField))
                {
                    throw new InvalidOperationException($"Unable to find items pointer and/or length field at \"{type->ToString()}\"");
                }

                itemsField->Write(this, obj, null);

                stack.Push(buffer->StackPointer);
                itemsPointerField->Write(this, obj, stack, 0);
                stack.Pop();

                stack.Push(length);
                lengthField->Write(this, obj, stack, 0);
                stack.Pop();

                return obj;
            }
            else
            {
                obj = Create(type, size, true);
            }

            var array = (DSharpArray*)obj;
            array->ItemsType = itemType;
            array->Size = size;
            array->Length = length;

            return obj;
        }
        /// <summary>
        /// Create new instance of string
        /// </summary>
        /// <param name="str">String to create as D# string</param>
        /// <returns>New instance of D# string</returns>
        public DSharpObject* CreateString(string str)
        {
            fixed (char* chars = str)
            {
                UnmanagedArray<char> array = new(chars, str.Length);
                return CreateString(array);
            }
        }
        /// <summary>
        /// Create new instance of string
        /// </summary>
        /// <param name="chars">String characters</param>
        /// <param name="length">String length</param>
        /// <returns>New instance of D# string</returns>
        public DSharpObject* CreateString(char* chars, int length)
        {
            UnmanagedArray<char> array = new(chars, length);
            return CreateString(array);
        }
        /// <summary>
        /// Create new instance of string
        /// </summary>
        /// <param name="str">String characters</param>
        /// <returns>New instance of D# string</returns>
        public DSharpObject* CreateString(UnmanagedArray<char> str)
        {
            if (str.Length == 0 && _emptyString != null)
            {
                return _emptyString;
            }

            var obj = CreateString(str.Length);
            char* chars = DSharpObject.GetData<char>(obj);

            for (int i = 0; i < str.Length; i++)
            {
                chars[i] = str[i];
            }

            return obj;
        }
        /// <summary>
        /// Create new instance of empty string
        /// </summary>
        /// <param name="length">String length</param>
        /// <returns>New instance of D# string</returns>
        public DSharpObject* CreateString(int length)
        {
            if (length == 0 && _emptyString != null)
            {
                return _emptyString;
            }

            var runtimeStringType = _runtimeInformationProvider.String;
            var runtimeCharType = _runtimeInformationProvider.Char;

            var size = runtimeStringType->Size + runtimeCharType->Size * length;
            var obj = Create(runtimeStringType, size, true);
            var array = (DSharpArray*)obj;
            array->ItemsType = runtimeCharType;
            array->Size = size;
            array->Length = length;
            obj->Attributes |= DSharpObjectAttributes.String;

            if (length == 0 && _emptyString == null)
            {
                _emptyString = obj;
            }

            return obj;
        }

        /// <summary>
        /// Box structure into heap
        /// </summary>
        /// <param name="structure">Structure that need to boxed</param>
        /// <returns>Pointer to boxed structure</returns>
        public DSharpObject* Box(DSharpObject* structure)
        {
            if (structure->IsReferenceObject)
            {
                return structure;
            }

            var obj = _memoryManager.Allocate<DSharpObject>(DSharpMemoryBlockType.Object, DSharpObject.GetSize(structure));

            DSharpObject.Copy(structure, obj);

            obj->Placement = DSharpObjectPlacement.Heap;

            return obj;
        }
        /// <summary>
        /// Unbox D# object into buffer.
        /// It unboxes only structures
        /// </summary>
        /// <param name="instance">D# object instance to unboxing</param>
        /// <param name="buffer">Buffer for writing unboxed object</param>
        /// <returns>Is object unboxed</returns>
        public bool Unbox(DSharpObject* instance, UnmanagedArray<byte> buffer)
        {
            if (instance == null || buffer.Length == 0 ||
                !instance->Type->IsValueType)
            {
                return false;
            }

            var totalSize = DSharpObject.GetTotalSize(instance);

            if (totalSize > buffer.Length)
            {
                throw new ArgumentException($"Unable to unbox \"{instance->ToString()}\": buffer too small", nameof(buffer));
            }

            DSharpObject.Copy(instance, (DSharpObject*)buffer.GetItemReference(0));

            return true;
        }

        /// <summary>
        /// Write number to structure with number type
        /// </summary>
        /// <param name="obj">Structure with number type</param>
        /// <param name="value">Number to write. It will be automatically converted</param>
        /// <exception cref="InvalidOperationException">Unable to write number</exception>
        public void WriteNumber(DSharpObject* obj, decimal value)
        {
            var type = obj->Type;

            void Write<T>(T value) where T : unmanaged
            {
                *(T*)DSharpObject.GetData(obj) = value;
            }

            if (type == _runtimeInformationProvider.Byte)
            {
                value = Math.Clamp(value, byte.MinValue, byte.MaxValue);
                Write(decimal.ToByte(value));
            }
            else if (type == _runtimeInformationProvider.SByte)
            {
                value = Math.Clamp(value, sbyte.MinValue, sbyte.MaxValue);
                Write(decimal.ToSByte(value));
            }
            else if (type == _runtimeInformationProvider.Char)
            {
                value = Math.Clamp(value, char.MinValue, char.MaxValue);
                Write((char)decimal.ToInt16(value));
            }
            else if (type == _runtimeInformationProvider.Int16)
            {
                value = Math.Clamp(value, short.MinValue, short.MaxValue);
                Write(decimal.ToInt16(value));
            }
            else if (type == _runtimeInformationProvider.UInt16)
            {
                value = Math.Clamp(value, ushort.MinValue, ushort.MaxValue);
                Write(decimal.ToUInt16(value));
            }
            else if (type == _runtimeInformationProvider.Int32)
            {
                value = Math.Clamp(value, int.MinValue, int.MaxValue);
                Write(decimal.ToInt32(value));
            }
            else if (type == _runtimeInformationProvider.UInt32)
            {
                value = Math.Clamp(value, uint.MinValue, uint.MaxValue);
                Write(decimal.ToUInt32(value));
            }
            else if (type == _runtimeInformationProvider.Int64)
            {
                value = Math.Clamp(value, long.MinValue, long.MaxValue);
                Write(decimal.ToInt64(value));
            }
            else if (type == _runtimeInformationProvider.UInt64)
            {
                value = Math.Clamp(value, ulong.MinValue, ulong.MaxValue);
                Write(decimal.ToUInt64(value));
            }
            else if (type == _runtimeInformationProvider.IntPtr)
            {
                if (sizeof(nint) == sizeof(long))
                {
                    value = Math.Clamp(value, long.MinValue, long.MaxValue);
                    Write((nint)decimal.ToInt64(value));
                }
                else
                {
                    value = Math.Clamp(value, int.MinValue, int.MaxValue);
                    Write((nint)decimal.ToInt32(value));
                }
            }
            else if (type == _runtimeInformationProvider.UIntPtr)
            {
                if (sizeof(nuint) == sizeof(long))
                {
                    value = Math.Clamp(value, ulong.MinValue, ulong.MaxValue);
                    Write((nuint)decimal.ToUInt64(value));
                }
                else
                {
                    value = Math.Clamp(value, uint.MinValue, uint.MaxValue);
                    Write((nuint)decimal.ToUInt32(value));
                }
            }
            else if (type == _runtimeInformationProvider.Single)
            {
                Write(decimal.ToSingle(value));
            }
            else if (type == _runtimeInformationProvider.Double)
            {
                Write(decimal.ToDouble(value));
            }
            else if (type == _runtimeInformationProvider.Decimal)
            {
                Write(value);
            }
            else
            {
                throw new InvalidOperationException($"Unable to write number \"{value}\" to object with type \"{obj->Type->ToString()}\"");
            }
        }

        private DSharpObject* Create(DSharpRuntimeTypeInfo* type, int size, bool isArray = false)
        {
            if (type->IsValueType)
            {
                throw new ArgumentException($"Unable to create instance of \"{type->ToString()}\" because it value type", nameof(type));
            }
            if (isArray)
            {
                size += sizeof(DSharpArray);
            }
            else
            {
                size += sizeof(DSharpObject);
            }

            var obj = (DSharpObject*)_memoryManager.Allocate(DSharpMemoryBlockType.Object, size);
            Setup(obj, DSharpObjectAttributes.StoredInHeap, type, isArray);

            _objects.Add((nint)obj);

            return obj;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Setup(DSharpObject* obj, DSharpObjectAttributes baseAttributes, DSharpRuntimeTypeInfo* type, bool isArray)
        {
            obj->Type = type;
            obj->Attributes = baseAttributes;
            obj->DotnetId = 0;

            if (isArray)
            {
                obj->Attributes |= DSharpObjectAttributes.Array;
            }
            if (type->Initializer == null)
            {
                obj->Attributes |= DSharpObjectAttributes.Initialized;
            }
        }

        #endregion

        #region .NET wrappers

        /// <summary>
        /// Try to get .NET object wrapper with specified id
        /// </summary>
        /// <param name="id">Id of .NET wrapper that need to be found</param>
        /// <param name="result">.NET object wrapper that was found</param>
        /// <returns>Is wrapper successfully found</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetDotnetWrapper(int id, [NotNullWhen(true)] out DSharpDotnetObject? result)
        {
            return _dotnetObjects.TryGetValue(id, out result);
        }
        /// <summary>
        /// Create .NET object wrapper with specified full type name
        /// </summary>
        /// <param name="typeName">Full type name that need to be created</param>
        /// <param name="result">Created .NET object wrapper</param>
        /// <returns>Is .NET object wrapper successfully created</returns>
        public bool CreateDotnetWrapper(string typeName, [NotNullWhen(true)] out DSharpDotnetObject? result)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);

            var id = _dotnetObjectIndex;
            result = _dotnetObjectsFabric.Create(id, typeName);

            if (result == null)
            {
                return false;
            }

            _dotnetObjectIndex++;

            if (_dotnetObjectIndex == 0)
            {
                _dotnetObjectIndex++;
            }

            result.Disposed += OnDotnetWrapperDisposed;

            _dotnetObjects.Add(id, result);

            return true;
        }
        /// <summary>
        /// Dispose .NET object wrapper with specified id
        /// </summary>
        /// <param name="wrapperId">Id of .NET object wrapper</param>
        /// <returns>Is wrapper successfully disposed</returns>
        public bool DisposeDotnetWrapper(int wrapperId)
        {
            if (!_dotnetObjects.TryGetValue(wrapperId, out var wrapper) ||
                wrapper.IsDisposed)
            {
                return false;
            }

            wrapper.Dispose();

            return true;
        }

        #endregion

        #region Locking

        /// <summary>
        /// Lock object instance
        /// </summary>
        /// <param name="instance">Object instance to locking</param>
        /// <returns>Is locked</returns>
        public bool Lock(DSharpObject* instance)
        {
            if (instance == null || 
                !instance->IsReferenceObject ||
                instance->Attributes.HasFlag(DSharpObjectAttributes.RedirectData))
            {
                return false;
            }

            int currentThreadId = Environment.CurrentManagedThreadId;
            DSharpObjectLockInfo* lockInfo = instance->LockInfo;

            if (lockInfo != null && lockInfo->OwnerThreadId == currentThreadId)
            {
                lockInfo->RecursiveCount++;
                return false;
            }
            else if (lockInfo == null)
            {
                lockInfo = _memoryManager.Allocate<DSharpObjectLockInfo>(DSharpMemoryBlockType.TypeInformation);
                *lockInfo = new()
                {
                    OwnerThreadId = currentThreadId
                };
                instance->LockInfo = lockInfo;

                return false;
            }

            var waiterInfo = _waitersPool.GetElement();
            waiterInfo.ThreadId = currentThreadId;
            waiterInfo.Locked = true;
            waiterInfo.Next = null;
            waiterInfo.Last = null;

            lock (_lockerLock)
            {
                if (_lockedObjectsWaiters.TryGetValue((nint)instance, out var firstWaiter))
                {
                    if (firstWaiter.Next == null)
                    {
                        firstWaiter.Next = waiterInfo;
                        firstWaiter.Last = waiterInfo;
                    }
                    else
                    {
                        firstWaiter.Last?.Next = waiterInfo;
                        firstWaiter.Last = waiterInfo;
                    }
                }
                else
                {
                    _lockedObjectsWaiters.Add((nint)instance, waiterInfo);
                }
            }

            bool isMulticore = Environment.IsMulticoreProcessor;
            int iterationsCount = isMulticore ? DSharpThread.MulticoreWaitIterations : DSharpThread.WaitIterations;
            AutoResetEvent? resetEvent = null;

            while (true)
            {
                if (isMulticore)
                {
                    Thread.SpinWait(100);
                }
                else
                {
                    Thread.Yield();
                }

                iterationsCount--;

                if (!waiterInfo.Locked)
                {
                    break;
                }
                if (0 >= iterationsCount)
                {
                    lock (waiterInfo)
                    {
                        if (!waiterInfo.Locked)
                        {
                            break;
                        }

                        resetEvent = waiterInfo.RequestLockSleep();
                    }

                    resetEvent.WaitOne();
                    break;
                }
            }

            if (resetEvent != null)
            {
                _resetEventsPool.Free(resetEvent);
            }

            waiterInfo.Clear();
            _waitersPool.Free(waiterInfo);

            return true;
        }

        /// <summary>
        /// Unlock object instance
        /// </summary>
        /// <param name="instance">Object instance to unlocking</param>
        /// <returns>Is object successfully unlocked</returns>
        public bool Unlock(DSharpObject* instance)
        {
            if (instance == null || 
                instance->Attributes.HasFlag(DSharpObjectAttributes.RedirectData))
            {
                return false;
            }

            int currentThreadId = Environment.CurrentManagedThreadId;
            var lockInfo = instance->LockInfo;
            nint instanceAddress = (nint)instance;

            if (lockInfo == null || lockInfo->OwnerThreadId != currentThreadId)
            {
                return false;
            }
            if (lockInfo->RecursiveCount > 0)
            {
                lockInfo->RecursiveCount--;
                return false;
            }
            lock (_lockerLock)
            {
                if (_lockedObjectsWaiters.TryGetValue(instanceAddress, out var waiter))
                {
                    *lockInfo = new()
                    {
                        OwnerThreadId = waiter.ThreadId
                    };
                    var nextWaiter = waiter.Next;

                    if (nextWaiter != null)
                    {
                        nextWaiter.Last = waiter.Last;
                        _lockedObjectsWaiters[instanceAddress] = nextWaiter;
                    }
                    else
                    {
                        _lockedObjectsWaiters.Remove(instanceAddress);
                    }

                    lock (waiter)
                    {
                        var resetEvent = waiter.ResetEvent;

                        if (resetEvent == null)
                        {
                            waiter.Locked = false;
                        }
                        else
                        {
                            resetEvent.Reset();
                        }
                    }

                    return true;
                }
            }

            instance->LockInfo = null;
            _memoryManager.Free(lockInfo);

            return true;
        }

        private WaiterThread CreateWaiterThread()
        {
            return new(_resetEventsFabric);
        }

        #endregion

        #region Disposing

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (!_memoryManager.IsDisposed)
            {
                foreach (var obj in _objects)
                {
                    _memoryManager.Free(obj);
                }

                if (_emptyString != null)
                {
                    _memoryManager.Free(_emptyString);
                }
            }

            foreach (var wrapper in _dotnetObjects.Values)
            {
                wrapper.Dispose();
            }

            _dotnetObjects.Clear();
            _objects.Clear();
        }

        #endregion

        #region Events

        private void OnDotnetWrapperDisposed(object? sender, EventArgs e)
        {
            if (sender is DSharpDotnetObject wrapper)
            {
                wrapper.Disposed -= OnDotnetWrapperDisposed;
                _dotnetObjects.Remove(wrapper.Id);
            }
        }

        #endregion

        #region Static

        /// <summary>
        /// Create structure with specified type and data in buffer
        /// </summary>
        /// <param name="type">Type of structure for creating</param>
        /// <param name="buffer">Buffer that will be filled with structure</param>
        /// <param name="isArray">Is array structure</param>
        /// <returns>Pointer to structure</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DSharpObject* CreateStructure(DSharpRuntimeTypeInfo* type, in UnmanagedArray<byte> buffer, bool isArray)
        {
            return CreateStructure(type, default, buffer, isArray);
        }
        /// <summary>
        /// Create structure with specified type and data in buffer
        /// </summary>
        /// <param name="type">Type of structure for creating</param>
        /// <param name="data">Data for filling structure</param>
        /// <param name="buffer">Buffer that will be filled with structure</param>
        /// <param name="isArray">Is array structure</param>
        /// <returns>Pointer to structure</returns>
        public static DSharpObject* CreateStructure(DSharpRuntimeTypeInfo* type, in UnmanagedArray<byte> data, in UnmanagedArray<byte> buffer, bool isArray)
        {
            if (type->Size > buffer.Length)
            {
                throw new ArgumentException($"Provided buffer should have same size to type, got \"{buffer.Length}\" but required \"{type->Size}\"", nameof(buffer));
            }

            DSharpObject* obj = (DSharpObject*)buffer.GetItemReference(0);
            obj->Attributes = DSharpObjectAttributes.StoredInBuffer;
            obj->Type = type;
            obj->Extra = null;
            obj->DotnetId = 0;

            if (isArray)
            {
                obj->Attributes |= DSharpObjectAttributes.Array;
            }

            int sizeForData = buffer.Length - sizeof(DSharpObject);
            byte* objectDataBuffer = DSharpObject.GetData(obj);

            if (0 >= sizeForData)
            {
                return obj;
            }
            if (data.IsNull && sizeForData > 0)
            {
                RuntimeExtensions.FillZero(objectDataBuffer, sizeForData);
                return obj;
            }
            if (data.Length > 0)
            {
                var dataBuffer = data.GetItemReference(0);
                var dataLength = data.Length;
                Buffer.MemoryCopy(dataBuffer, objectDataBuffer, sizeForData, dataLength);

                if (sizeForData > dataLength)
                {
                    var delta = sizeForData - dataLength;
                    RuntimeExtensions.FillZero(dataBuffer + dataLength, delta);
                }
            }
            else
            {
                RuntimeExtensions.FillZero(objectDataBuffer, sizeForData);
            }

            return obj;
        }
        /// <summary>
        /// Create structure that placed in last value in stack.
        /// It will be created in provided buffer
        /// </summary>
        /// <param name="stack">Stack that contains structure or value type in last value</param>
        /// <param name="buffer">Buffer that will be used for creating structure</param>
        /// <returns>Created structure</returns>
        public static DSharpObject* CreateStructureFromStack(DSharpStack stack, in UnmanagedArray<byte> buffer)
        {
            if (stack.Count == 0)
            {
                throw new ArgumentException("Stack is empty");
            }

            var lastValue = stack.Peek();

            if (lastValue.ValueType == DSharpStackValueType.Structure)
            {
                if (lastValue.Size > buffer.Length)
                {
                    throw new ArgumentException($"Buffer size should be equals or greater size then structure size. Requires \"{lastValue.Size}\", got: \"{buffer.Length}\"");
                }

                for (int i = 0; i < lastValue.Size; i++)
                {
                    buffer[i] = lastValue[i];
                }

                return (DSharpObject*)buffer.GetItemReference(0);
            }

            throw new InvalidOperationException($"Unable to create structure: invalid value type \"{lastValue.ValueType}\"");
        }
        /// <summary>
        /// Try to get size for creating structure buffer
        /// </summary>
        /// <param name="stack">Stack that contains structure or value type in last value</param>
        /// <param name="result">Size of structure</param>
        /// <returns>Is size found successfully</returns>
        public static bool TryGetSizeForStructureFromStack(DSharpStack stack, out int result)
        {
            result = -1;

            if (stack.Count == 0)
            {
                return false;
            }

            var lastValue = stack.Peek();

            if (lastValue.ValueType == DSharpStackValueType.Structure)
            {
                result = lastValue.Size;
                return true;
            }

            return false;
        }

        #endregion

        #region Structs

        private class WaiterThread(Func<AutoResetEvent> resetEventFabric)
        {
            public int ThreadId;
            public bool Locked;
            public AutoResetEvent? ResetEvent;
            public WaiterThread? Next;
            public WaiterThread? Last;

            private readonly Func<AutoResetEvent> _resetEventFabric = resetEventFabric;

            public void Clear()
            {
                ResetEvent = null;
                Next = null;
                Last = null;
            }
            public AutoResetEvent RequestLockSleep()
            {
                var resetEvent = _resetEventFabric();
                ResetEvent = resetEvent;

                return resetEvent;
            }
        }

        #endregion
    }
}
