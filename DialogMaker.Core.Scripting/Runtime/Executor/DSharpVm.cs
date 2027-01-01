using DialogMaker.Core.Scripting.Runtime.Executor.Api;
using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel.Design;

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// D# virtual machine
    /// </summary>
    public class DSharpVm : DSharpDisposable
    {
        /// <param name="runtimeInformationProvider">Runtime information provider</param>
        /// <param name="stackCapacity">Stack capacity in items</param>
        /// <param name="memoryManager">Memory manager</param>
        public DSharpVm(DSharpVmMemoryManager memoryManager, DSharpRuntimeInformationProvider runtimeInformationProvider, int stackCapacity)
        {
            RuntimeTypesProvider = runtimeInformationProvider;
            StackCapacity = stackCapacity;
            _memoryManager = memoryManager;
            _standardLibraryDotnetObjectsFabric = new();
            _multiDotnetObjectFabrics = new();
            _multiDotnetObjectFabrics.Fabrics.Add(_standardLibraryDotnetObjectsFabric);
            ObjectsContainer = new(runtimeInformationProvider.Assembly, memoryManager, runtimeInformationProvider, _multiDotnetObjectFabrics);
            _multiExternalMethodsProviders = new();
            _standardLibraryExternalMethodsProvider = new(ObjectsContainer);
            _multiExternalMethodsProviders.Providers.Add(_standardLibraryExternalMethodsProvider);
            runtimeInformationProvider.Vm ??= this;
        }

        /// <summary>
        /// Create new instance of D# virtual machine
        /// </summary>
        /// <param name="assembly">Assembly to executing</param>
        /// <param name="memoryManager">Memory manager</param>
        /// <param name="stackCapacity">Stack capacity in items</param>
        public DSharpVm(IDSharpAssembly assembly, DSharpVmMemoryManager memoryManager, int stackCapacity)
            : this(memoryManager, new DSharpRuntimeInformationProvider(assembly, memoryManager), stackCapacity)
        {
        }
        /// <summary>
        /// Create new instance of D# virtual machine
        /// </summary>
        /// <param name="assembly">Assembly to executing</param>
        public DSharpVm(IDSharpAssembly assembly)
            : this(assembly, new(), DSharpThread.DefaultStackCapacity)
        {
        }

        /// <summary>
        /// Assembly to executing
        /// </summary>
        public IDSharpAssembly Assembly => RuntimeTypesProvider.Assembly;
        /// <summary>
        /// D# runtime types provider
        /// </summary>
        public DSharpRuntimeInformationProvider RuntimeTypesProvider { get; }
        /// <summary>
        /// Stack capacity in items
        /// </summary>
        public int StackCapacity { get; }
        /// <summary>
        /// External methods provider for injecting custom api
        /// </summary>
        public ObservableCollection<IDSharpExternalMethodsProvider> ExternalMethodsProviders
        {
            get
            {
                if (field == null)
                {
                    field = [];
                    field.CollectionChanged += OnExternalMethodsProvidersCollectionChanged;
                }

                return field;
            }
        }
        /// <summary>
        /// .NET object wrapper fabrics
        /// </summary>
        public ObservableCollection<IDSharpDotnetObjectsFabric> DotnetObjectFabrics
        {
            get
            {
                if (field == null)
                {
                    field = [];
                    field.CollectionChanged += OnDotnetObjectFabricsCollectionChanged;
                }

                return field;
            }
        }
        /// <summary>
        /// D# object container
        /// </summary>
        public DSharpObjectsContainer ObjectsContainer { get; }
        /// <summary>
        /// Mark all thread after creating as background thread
        /// </summary>
        public bool ThreadsIsBackgroundByDefault { get; set; }

        private readonly DSharpMultiExternalMethodsProviders _multiExternalMethodsProviders;
        private readonly DSharpMultiDotnetObjectFabrics _multiDotnetObjectFabrics;
        private readonly StandardLibraryExternalMethodsProvider _standardLibraryExternalMethodsProvider;
        private readonly StandardLibraryDotnetObjectsFabric _standardLibraryDotnetObjectsFabric;
        private readonly DSharpVmMemoryManager _memoryManager = new();
        private readonly List<DSharpThread> _threads = [];
#if NET9_0_OR_GREATER
        private readonly Lock _lock = new();
#else
        private readonly object _lock = new();
#endif

        #region Controls

        /// <summary>
        /// Create new D# thread
        /// </summary>
        /// <returns>D# thread</returns>
        public DSharpThread CreateThread() => CreateUnstartedThread();
        /// <summary>
        /// Call method with specified invocation info
        /// </summary>
        /// <param name="invocationInfo">Invocation info that contains method for execute, instance and parameters</param>
        /// <returns>Thread that executes provided method</returns>
        public unsafe DSharpThread Call(DSharpMethodInvocationInfo invocationInfo)
        {
            return Call(invocationInfo.Instance, invocationInfo.Method, invocationInfo.Parameters);
        }
        /// <summary>
        /// Call method with specified object instance and parameters
        /// </summary>
        /// <param name="objectHandler">D# object handler for executing instance method</param>
        /// <param name="method">Method that need to execute</param>
        /// <param name="parameters">Calling parameters. Amount of parameters should be equals to methods parameters</param>
        /// <returns>Thread that executes provided method</returns>
        public unsafe DSharpThread Call(DSharpObjectHandler? objectHandler, IDSharpMethodInfo method, IEnumerable<DSharpLiteralValue>? parameters)
        {
            return Call(objectHandler?.Data.Instance, method, parameters);
        }
        /// <summary>
        /// Call static method with specified parameters
        /// </summary>
        /// <param name="method">Method that need to execute</param>
        /// <param name="parameters">Calling parameters. Amount of parameters should be equals to methods parameters</param>
        /// <returns>Thread that executes provided method</returns>
        /// <exception cref="ArgumentException">Method requires D# object instance</exception>
        public unsafe DSharpThread Call(IDSharpMethodInfo method, IEnumerable<DSharpLiteralValue>? parameters = null)
        {
            if (!method.IsStatic)
            {
                throw new ArgumentException($"Method \"{method}\" requires D# object instance", nameof(method));
            }

            return Call(DSharpObject.Null, method, parameters);
        }
        /// <summary>
        /// Call method with specified object instance and parameters
        /// </summary>
        /// <param name="instance">D# object instance for executing instance method</param>
        /// <param name="method">Method that need to execute</param>
        /// <param name="parameters">Calling parameters. Amount of parameters should be equals to methods parameters</param>
        /// <returns>Thread that executes provided method</returns>
        public unsafe DSharpThread Call(DSharpObject* instance, IDSharpMethodInfo method, params IEnumerable<DSharpLiteralValue>? parameters)
        {
            var thread = GetOrCreateFreeThread();
            thread.Start(instance, method, parameters);

            return thread;
        }

        private DSharpThread GetOrCreateFreeThread()
        {
            lock (_lock)
            {
                if (_threads.Count > 0)
                {
                    foreach (var thread in _threads)
                    {
                        if (thread.State == DSharpThreadState.Suspended)
                        {
                            return thread;
                        }
                    }
                }

                return CreateUnstartedThread();
            }
        }
        private DSharpThread CreateUnstartedThread()
        {
            DSharpThread thread = new(this, ObjectsContainer, _memoryManager, _multiExternalMethodsProviders, StackCapacity)
            {
                IsBackground = ThreadsIsBackgroundByDefault
            };
            thread.Disposed += OnThreadDisposed;
            thread.StateChanged += OnThreadStateChanged;

            lock (_lock)
            {
                _threads.Add(thread);
            }

            return thread;
        }
        private void RemoveThread(DSharpThread thread)
        {
            thread.Disposed -= OnThreadDisposed;
            thread.StateChanged -= OnThreadStateChanged;
            _threads.Remove(thread);
        }

        #endregion

        #region Events handlers

        private void OnExternalMethodsProvidersCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            void Add(IList? items)
            {
                if (items == null)
                {
                    return;
                }

                foreach (var item in items)
                {
                    if (item is IDSharpExternalMethodsProvider provider)
                    {
                        _multiExternalMethodsProviders.Providers.Add(provider);
                    }
                }
            }
            void Remove(IList? items)
            {
                if (items == null)
                {
                    return;
                }

                foreach (var item in items)
                {
                    if (item is IDSharpExternalMethodsProvider provider)
                    {
                        _multiExternalMethodsProviders.Providers.Remove(provider);
                    }
                }
            }

            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                Add(e.NewItems);
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove)
            {
                Remove(e.OldItems);
            }
            else if (e.Action == NotifyCollectionChangedAction.Replace)
            {
                Remove(e.OldItems);
                Add(e.NewItems);
            }
            else if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                Remove(e.OldItems);
            }
        }
        private void OnDotnetObjectFabricsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            void Add(IList? items)
            {
                if (items == null)
                {
                    return;
                }

                foreach (var item in items)
                {
                    if (item is IDSharpDotnetObjectsFabric fabric)
                    {
                        _multiDotnetObjectFabrics.Fabrics.Add(fabric);
                    }
                }
            }
            void Remove(IList? items)
            {
                if (items == null)
                {
                    return;
                }

                foreach (var item in items)
                {
                    if (item is IDSharpDotnetObjectsFabric fabric)
                    {
                        _multiDotnetObjectFabrics.Fabrics.Remove(fabric);
                    }
                }
            }

            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                Add(e.NewItems);
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove)
            {
                Remove(e.OldItems);
            }
            else if (e.Action == NotifyCollectionChangedAction.Replace)
            {
                Remove(e.OldItems);
                Add(e.NewItems);
            }
            else if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                Remove(e.OldItems);
            }
        }

        private void OnThreadDisposed(object? sender, EventArgs e)
        {
            if (sender is DSharpThread thread)
            {
                RemoveThread(thread);
            }
        }
        private void OnThreadStateChanged(object? sender, ValueChangeEventArgs<DSharpThreadState> e)
        {
            if (sender is DSharpThread thread && 
                e.NewValue == DSharpThreadState.Stopped)
            {
                RemoveThread(thread);
            }
        }

        #endregion
    }
}
