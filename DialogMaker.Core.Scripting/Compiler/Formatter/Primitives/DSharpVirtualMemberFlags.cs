namespace DialogMaker.Core.Scripting.Compiler.Formatter.Primitives
{
    [Flags]
    internal enum DSharpVirtualMemberFlags : byte
    {
        None = 0,
        Abstract = 1 << 0,
        Virtual = 1 << 1,
        Sealed = 1 << 2,
    }
}
