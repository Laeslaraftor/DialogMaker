using DialogMaker.Core.Scripting.Runtime.Executor.TypesInfo;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// Class with extensions for D# runtime
    /// </summary>
    public static unsafe class RuntimeExtensions
    {
        private static bool? _isMulticoreProcessor;

        extension(DSharpVmMemoryManager memoryManager)
        {
            /// <summary>
            /// <inheritdoc cref="DSharpVmMemoryManager.Free(nint)"/>
            /// </summary>
            /// <param name="pointer">Pointer to memory that need to free</param>
            /// <returns><inheritdoc cref="DSharpVmMemoryManager.Free(nint)"/></returns>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Free(void* pointer) => memoryManager.Free((nint)pointer);
            /// <summary>
            /// Allocate memory for structure with extra size
            /// </summary>
            /// <typeparam name="T">Type of structure</typeparam>
            /// <param name="type">Type of memory for allocation</param>
            /// <param name="extraSize">Extra size that will be added to structure size</param>
            /// <returns>Pointer to allocated memory</returns>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T* Allocate<T>(DSharpMemoryBlockType type, int extraSize = 0) where T : unmanaged
            {
                return (T*)memoryManager.Allocate(type, sizeof(T) + extraSize);
            }
        }
        extension<T>(UnmanagedArray<T> array) where T : unmanaged
        {
            /// <summary>
            /// Check array equals
            /// </summary>
            /// <param name="other">Other array</param>
            /// <returns>Is array equals</returns>
            public bool SequenceEqual(UnmanagedArray<T> other)
            {
                if (array.Length != other.Length)
                {
                    return false;
                }

                for (int i = 0; i < array.Length; i++)
                {
                    if (!Equals(array[i], other[i]))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
        extension<TValue>(UnmanagedDictionary<Pointer<DSharpRuntimeTypeInfo>, TValue> dictionary) where TValue : unmanaged
        {
            public bool TryGetValue(DSharpMetadataToken metadataToken, [NotNullWhen(true)] out TValue? result)
            {
                for (int i = 0; i < dictionary.Count; i++)
                {
                    var pair = dictionary[i];

                    if (pair.Key.AsPointer()->MetadataToken == metadataToken)
                    {
                        result = pair.Value;
                        return true;
                    }
                }

                result = null;
                return false;
            }
        }
        extension(Environment)
        {
            internal static bool IsMulticoreProcessor
            {
                get
                {
                    _isMulticoreProcessor ??= Environment.ProcessorCount > 1;
                    return _isMulticoreProcessor.Value;
                }
            }

        }
        extension(float)
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float operator |(float left, float right)
            {
                return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(left) | BitConverter.SingleToInt32Bits(right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float operator &(float left, float right)
            {
                return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(left) & BitConverter.SingleToInt32Bits(right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float operator >>(float left, float right)
            {
                return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(left) >> unchecked((int)right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float operator <<(float left, float right)
            {
                return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(left) << unchecked((int)right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float operator ^(float left, float right)
            {
                return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(left) ^ BitConverter.SingleToInt32Bits(right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static float operator ~(float value)
            {
                return BitConverter.Int32BitsToSingle(~BitConverter.SingleToInt32Bits(value));
            }
        }
        extension(double)
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double operator |(double left, double right)
            {
                return BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(left) | BitConverter.DoubleToInt64Bits(right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double operator &(double left, double right)
            {
                return BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(left) & BitConverter.DoubleToInt64Bits(right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double operator >>(double left, double right)
            {
                return BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(left) >> unchecked((int)right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double operator <<(double left, double right)
            {
                return BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(left) << unchecked((int)right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double operator ^(double left, double right)
            {
                return BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(left) ^ BitConverter.DoubleToInt64Bits(right));
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double operator ~(double value)
            {
                return BitConverter.Int64BitsToDouble(~BitConverter.DoubleToInt64Bits(value));
            }
        }
        extension(decimal)
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static decimal operator |(decimal left, decimal right)
            {
                decimal result = 0;
                decimal* v = &result;
                int* l = (int*)&left;
                int* r = (int*)&right;

                for (int i = 0; i < sizeof(decimal) / sizeof(int); i++)
                {
                    v[i] = l[i] | r[i];
                }

                return result;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static decimal operator &(decimal left, decimal right)
            {
                decimal result = 0;
                decimal* v = &result;
                int* l = (int*)&left;
                int* r = (int*)&right;

                for (int i = 0; i < sizeof(decimal) / sizeof(int); i++)
                {
                    v[i] = l[i] & r[i];
                }

                return result;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static decimal operator >>(decimal left, decimal right)
            {
                decimal result = 0;
                decimal* v = &result;
                int* l = (int*)&left;
                int shift = unchecked((int)right);

                for (int i = 0; i < sizeof(decimal) / sizeof(int); i++)
                {
                    v[i] = l[i] >> shift;
                }

                return result;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static decimal operator <<(decimal left, decimal right)
            {
                decimal result = 0;
                decimal* v = &result;
                int* l = (int*)&left;
                int shift = unchecked((int)right);

                for (int i = 0; i < sizeof(decimal) / sizeof(int); i++)
                {
                    v[i] = l[i] << shift;
                }

                return result;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static decimal operator ^(decimal left, decimal right)
            {
                decimal result = 0;
                decimal* v = &result;
                int* l = (int*)&left;
                int* r = (int*)&right;

                for (int i = 0; i < sizeof(decimal) / sizeof(int); i++)
                {
                    v[i] = l[i] ^ r[i];
                }

                return result;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static decimal operator ~(decimal value)
            {
                decimal result = 0;
                decimal* v = &result;
                int* l = (int*)&value;

                for (int i = 0; i < sizeof(decimal) / sizeof(int); i++)
                {
                    v[i] = ~l[i];
                }

                return result;
            }
        }

        /// <summary>
        /// Check specified is buffer empty (all values is 0)
        /// </summary>
        /// <param name="buffer">Buffer to check</param>
        /// <param name="bufferSize">Buffer size</param>
        /// <returns>Is buffer empty</returns>
        public static bool IsEmpty(void* buffer, int bufferSize)
        {
            if (0 >= bufferSize)
            {
                return true;
            }

            var pointer = (byte*)buffer;
            int vectorSize = Vector<byte>.Count;
            int vectorCount = bufferSize / vectorSize;
            Vector<byte> zeroVector = Vector<byte>.Zero;

            for (int i = 0; i < vectorCount; i++)
            {
                Vector<byte> vector = Unsafe.ReadUnaligned<Vector<byte>>(pointer + i * vectorSize);

                if (!Vector.EqualsAll(vector, zeroVector))
                {
                    return false;
                }
            }

            pointer += vectorCount * vectorSize;
            int remaining = bufferSize % vectorSize;
            int longCount = remaining / 8;
            long* longPointer = (long*)pointer;

            for (int i = 0; i < longCount; i++)
            {
                if (longPointer[i] != 0)
                {
                    return false;
                }
            }

            pointer += longCount * 8;
            remaining %= 8;

            for (int i = 0; i < remaining; i++)
            {
                if (pointer[i] != 0)
                {
                    return false;
                }
            }

            return true;
        }
        /// <summary>
        /// Fill specified buffer with zeroes
        /// </summary>
        /// <param name="buffer">Buffer to filling</param>
        /// <param name="bufferSize">Buffer size</param>
        public static void FillZero(void* buffer, int bufferSize)
        {
            Span<byte> span = new(buffer, bufferSize);
            span.Clear();
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Equals(void* left, void* right, int bufferSize)
        {
            if (left == right || bufferSize == 0)
            {
                return true;
            }

            ReadOnlySpan<byte> leftSpan = new(left, bufferSize);
            ReadOnlySpan<byte> rightSpan = new(right, bufferSize);

            return leftSpan.SequenceEqual(rightSpan);
        }
    }
}
