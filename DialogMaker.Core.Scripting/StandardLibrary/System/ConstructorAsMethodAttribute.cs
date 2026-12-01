namespace System;

/// <summary>
/// Attribute for telling compiler to replace constructor to method with specified name.
/// Such method should have exactly same parameters and return constructing type.
/// This method also cannot have generic parameters and should always return new object instance
/// </summary>
[AttributeUsage(AttributeTargets.Constructor, Inherited = false)]
public sealed class ConstructorAsMethodAttribute : Attribute
{
    /// <summary>
    /// Tell compile to replace current constructor to replace it with method with specified name.
    /// Such method should have exactly same parameters and return constructing type.
    /// This method also cannot have generic parameters and should always return new object instance
    /// </summary>
    /// <param name="methodName">Name of replacing method</param>
    public ConstructorAsMethodAttribute(string methodName)
    {
        MethodName = methodName;
    }

    /// <summary>
    /// Name of method that should be replace constructor with current attribute
    /// </summary>
    public string MethodName { get; }
}