namespace System;

[AttributeUsage(AttributeTargets.Constructor)]
public sealed class ConstructorAsMethodAttribute : Attribute
{
    public ConstructorAsMethodAttribute(string methodName)
    {
        MethodName = methodName;
    }

    public string MethodName { get; }
}