namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# type member that can be called
    /// </summary>
    public interface IDSharpCallableMember : IDSharpMemberInfo
    {
        /// <summary>
        /// Amount of required parameters
        /// </summary>
        [Obsolete($"Use \"{nameof(Parameters)}\" property")]
        public int ParametersCount { get; }
        /// <summary>
        /// Amount of generic types for replacing on calling
        /// </summary>
        [Obsolete($"Use \"{nameof(GenericParameters)}\" property")]
        public int GenericParametersCount { get; }
        /// <summary>
        /// Type that return by current member
        /// </summary>
        public IDSharpType? ReturnType { get; }
        /// <summary>
        /// Callable that was overriden by current callable
        /// </summary>
        public IDSharpCallableMember? OverridenCallable { get; }
        /// <summary>
        /// Flag that indicates direct calling availability.
        /// Members that can be called directly returns only 1 method in <see cref="GetMethods"/>.
        /// For example, methods and operators can be called directly, 
        /// and indexers can not because they contains 2 methods (getter and setter)
        /// </summary>
        public bool CanBeCalledDirectly { get; }
        /// <summary>
        /// Collection of parameters that required for calling
        /// </summary>
        public IReadOnlyList<IDSharpParameterInfo> Parameters { get; }
        /// <summary>
        /// Collection of generic parameters that required for calling
        /// </summary>
        public IReadOnlyList<IDSharpType> GenericParameters { get; }

        /// <summary>
        /// Get array of required for calling parameters
        /// </summary>
        /// <returns>Array of required for calling parameters</returns>
        [Obsolete($"Use \"{nameof(Parameters)}\" property")]
        public IDSharpParameterInfo[] GetParameters();
        /// <summary>
        /// Get array of generic types
        /// </summary>
        /// <returns>Array of generic types</returns>
        [Obsolete($"Use \"{nameof(GenericParameters)}\" property")]
        public IDSharpType[] GetGenericParameters();
        /// <summary>
        /// Get enumeration of methods that represents current callable.
        /// It can be empty
        /// </summary>
        /// <returns>Enumeration of methods</returns>
        public IEnumerable<IDSharpMethodInfo> GetMethods();
    }
}
