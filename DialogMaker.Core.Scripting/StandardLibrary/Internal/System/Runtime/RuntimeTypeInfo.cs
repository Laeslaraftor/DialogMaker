using System.Native;
using System;
using System.Reflection;

namespace Internal.System.Runtime;

internal unsafe struct RuntimeTypeInfo
{
    public MetadataToken MetadataToken;
    public ObjectType ObjectType;
    public int Size;
    public int BuildInValueTypeIndex;
    public RuntimeTypeConverterInfo Converter;
    public bool IsGeneric;
    public NativeArray<char> Name;
    public NativeArray<char> Namespace;
    public RuntimeTypeInfo* BaseType;
    public RuntimeTypeInfo* DeclaringType;
    public NativeArray<Pointer<RuntimeTypeInfo>> GenericParameters;
    public NativeArray<Pointer<RuntimeTypeInfo>> Intefaces;
    public NativeArray<nint> Constructors;
    public NativeArray<RuntimeMethodInfo> Methods;
    public NativeArray<nint> Properties;
    public NativeArray<nint> Fields;
    public nint Finalizer;
    public nint Initializer;
    public nint StaticInitializer;

    public static bool TryGetMethod(RuntimeTypeInfo* type, string methodName, out RuntimeMethodInfo* result)
    {
        result = null;
        var methods = type->Methods;
        var methodsPointer = (RuntimeMethodInfo*)methods;
        var methodsLength = methods.Length;
        var nameChars = CompilerServices.GetObjectContentAddress<string, char>(methodName);
        NativeArray<char> nativeName = new(nameChars, methodName.Length);

        for (int i = 0; i < methodsLength; i++)
        {
            if (methodsPointer->Name.SequenceEquals(nativeName))
            {
                result = methodsPointer;
                return true;
            }

            methodsPointer++;
        }

        return false;
    }
}