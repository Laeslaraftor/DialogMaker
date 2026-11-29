using DialogMaker.Core.Scripting.Runtime.Executor;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Class that contains data for D# object handler
    /// </summary>
    /// <param name="vm">D# virtual machine that contains object instance</param>
    public sealed unsafe class DSharpObjectHandlerData(DSharpVm vm, DSharpObjectsContainer objectsContainer)
    {
        /// <summary>
        /// Assembly that currently executes by D# virtual machine
        /// </summary>
        public IDSharpAssembly Assembly { get; } = vm.Assembly;
        /// <summary>
        /// D# virtual machine that contains object instance
        /// </summary>
        public DSharpVm Vm { get; } = vm;
        /// <summary>
        /// Objects container from current D# virtual machine
        /// </summary>
        public DSharpObjectsContainer ObjectsContainer { get; } = objectsContainer;

        internal DSharpObject* Instance;
    }
}
