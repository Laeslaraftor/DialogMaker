namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    [Flags]
    internal enum DSharpMemberFlags : byte
    {
        None = 0,
        Static = 1 << 0,
        Declaration = 1 << 1,
        Unsafe = 1 << 2
    }
}
