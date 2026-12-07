namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# attribute usage flags
    /// </summary>
    [Flags]
    public enum DSharpAttributeUsageFlags
    {
        /// <summary>
        /// Attribute can be applied to a assembly.
        /// </summary>
        /// <remarks>
        /// D# not supports attributes for assembly.
        /// </remarks>
        TargetAssembly = 1 << 0,
        /// <summary>
        /// Attribute can be applied to a module.
        /// </summary>
        /// <remarks>
        /// D# not supports because concept as "Module" not exists 
        /// </remarks>
        TargetModule = 1 << 1,
        /// <summary>
        /// Attribute can be applied to a class.
        /// </summary>
        TargetClass = 1 << 2,
        /// <summary>
        /// Attribute can be applied to a structure; that is, a value type.
        /// </summary>
        TargetStruct = 1 << 3,
        /// <summary>
        /// Attribute can be applied to an enumeration.
        /// </summary>
        TargetEnum = 1 << 4,
        /// <summary>
        /// Attribute can be applied to a constructor.
        /// </summary>
        TargetConstructor = 1 << 5,
        /// <summary>
        /// Attribute can be applied to a method.
        /// </summary>
        TargetMethod = 1 << 6,
        /// <summary>
        /// Attribute can be applied to a property.
        /// </summary>
        TargetProperty = 1 << 7,
        /// <summary>
        /// Attribute can be applied to a field.
        /// </summary>
        TargetField = 1 << 8,
        /// <summary>
        /// Attribute can be applied to an event.
        /// </summary>
        TargetEvent = 1 << 9,
        /// <summary>
        /// Attribute can be applied to an interface.
        /// </summary>
        TargetInterface = 1 << 10,
        /// <summary>
        /// Attribute can be applied to a parameter.
        /// </summary>
        TargetParameter = 1 << 11,
        /// <summary>
        /// Attribute can be applied to a delegate.
        /// </summary>
        TargetDelegate = 1 << 12,
        /// <summary>
        /// Attribute can be applied to a return value.
        /// </summary>
        TargetReturnValue = 1 << 13,
        /// <summary>
        /// Attribute can be applied to a generic parameter. Currently, this attribute can
        /// be applied only in C#, Microsoft intermediate language (MSIL), and emitted code.
        /// </summary>
        TargetGenericParameter = 1 << 14,
        /// <summary>
        /// Attribute can be applied to any application element.
        /// </summary>
        TargetAll = TargetAssembly | TargetModule | TargetClass | TargetStruct | TargetEnum |
                    TargetConstructor | TargetMethod | TargetProperty | TargetField | TargetEvent |
                    TargetInterface | TargetParameter | TargetDelegate | TargetReturnValue | TargetGenericParameter,
        /// <summary>
        /// Allow multiple same attributes on one member
        /// </summary>
        AllowMultiple = 1 << 15,
        /// <summary>
        /// Attribute can be inherited from base type or overriden member
        /// </summary>
        Inherited = 1 << 16,
        /// <summary>
        /// Default attribute usage value
        /// </summary>
        Default = TargetAll | Inherited
    }
}
