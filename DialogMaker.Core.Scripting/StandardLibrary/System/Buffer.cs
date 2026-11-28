namespace System;

public static unsafe class Buffer
{
    public static extern void MemoryCopy(void* source, void* destination, long destinationSizeInBytes, long sourceBytesToCopy);
    public static extern void MemoryCopy(void* source, void* destination, ulong destinationSizeInBytes, ulong sourceBytesToCopy);
    public static extern bool MemoryCompare(void* firstBuffer, void* secondBuffer, long size);
}