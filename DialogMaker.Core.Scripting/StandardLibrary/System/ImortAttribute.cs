namespace System;

/// <summary>
/// Attribute for setting name of importing method.
/// By default methods uses itself name
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ImportAttribute : Attribute
{
    /// <summary>
    /// Set importing method name
    /// </summary>
    /// <param name="name">Name of importing method</param>
    public ImportAttribute(string name)
    {
        Name = name;
    }

    /// <summary>
    /// Name of importing method
    /// </summary>
    public string Name { get; }
}