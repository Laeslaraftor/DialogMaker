using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Lexer;
using DialogMaker.Core.Scripting.Runtime.Executor;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Class with constants of build-in types information
    /// </summary>
    public unsafe static class DSharpBuildInTypes
    {
        /// <summary>
        /// Class with extra build-in types
        /// </summary>
        public static class Extra
        {
            /// <summary>
            /// Base type of all attributes
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Attribute = new("System.Attribute");
            /// <summary>
            /// Class with information about type
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Type = new("System.Type");
            /// <summary>
            /// Types that was base of all arrays
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Array = new("System.Array`1");
            /// <summary>
            /// Types that was base of all arrays
            /// </summary>
            public static readonly DSharpBuildInTypeInfo ArrayBase = new("System.Array");
            /// <summary>
            /// Base type of all enums
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Enum = new("System.Enum");
            /// <summary>
            /// Standard exception type
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Exception = new("System.Exception");
            /// <summary>
            /// IDisposable interface
            /// </summary>
            public static readonly DSharpBuildInTypeInfo IDisposable = new("System.IDisposable");
            /// <summary>
            /// Standard enumerator interface
            /// </summary>
            public static readonly DSharpBuildInTypeInfo IEnumerator = new("System.Collections.IEnumerator");
            /// <summary>
            /// Typed enumerator interface
            /// </summary>
            public static readonly DSharpBuildInTypeInfo TypedIEnumerator = new("System.Collections.Generic.IEnumerator`1");
            /// <summary>
            /// Standard enumerable interface
            /// </summary>
            public static readonly DSharpBuildInTypeInfo IEnumerable = new("System.Collections.IEnumerable");
            /// <summary>
            /// Typed enumerable interface
            /// </summary>
            public static readonly DSharpBuildInTypeInfo TypedIEnumerable = new("System.Collections.Generic.IEnumerable`1");
            /// <summary>
            /// Type that represents pointer with unknown type (void*)
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Pointer = new("System.Native.Pointer");
            /// <summary>
            /// Type that represents typed pointer
            /// </summary>
            public static readonly DSharpBuildInTypeInfo TypedPointer = new("System.Native.Pointer`1");
            /// <summary>
            /// Class with static helper methods for
            /// </summary>
            public static readonly DSharpBuildInTypeInfo RuntimeHelper = new("Internal.System.Runtime.RuntimeHelper");
            /// <summary>
            /// Base type for all delegates
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Delegate = new("System.Delegate");
            /// <summary>
            /// Structure that contains invocation info
            /// </summary>
            public static readonly DSharpBuildInTypeInfo DelegateInvocationInfo = new("System.Delegate.InvocationInfo");
            /// <summary>
            /// Action delegate without parameters
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Action = new("System.Action");
            /// <summary>
            /// Func delegate without parameters
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Func = new(FuncFullNameTemplate + "`1");
            /// <summary>
            /// Attribute for setting up usage availability for attribute
            /// </summary>
            public static readonly DSharpBuildInTypeInfo AttributeUsage = new("System.AttributeUsageAttribute");
            /// <summary>
            /// Attribute for marks enum as flags
            /// </summary>
            public static readonly DSharpBuildInTypeInfo Flags = new("System.FlagsAttribute");
            /// <summary>
            /// Enum with attribute available targets
            /// </summary>
            public static readonly DSharpBuildInTypeInfo AttributeTargets = new("System.AttributeTargets");
            /// <summary>
            /// Attribute for redirecting constructors to methods
            /// </summary>
            public static readonly DSharpBuildInTypeInfo ConstructorAsMethodAttribute = new("System.ConstructorAsMethodAttribute");

            private const string FuncFullNameTemplate = "System.Func";

            /// <summary>
            /// Get information about <c>Action</c> delegate with specified amount of parameters
            /// </summary>
            /// <param name="parametersCount">Amount of required parameters</param>
            /// <returns>Information about <c>Action</c> delegate</returns>
            public static DSharpBuildInTypeInfo GetAction(int parametersCount)
            {
                if (0 >= parametersCount)
                {
                    return Action;
                }

                return new(Action.FullName + $"`{parametersCount}");
            }
            /// <summary>
            /// Get information about <c>Func</c> delegate with specified amount of parameters
            /// </summary>
            /// <param name="parametersCount">Amount of required parameters</param>
            /// <returns>Information about <c>Func</c> delegate</returns>
            public static DSharpBuildInTypeInfo GetFunc(int parametersCount)
            {
                if (0 >= parametersCount)
                {
                    return Func;
                }

                return new(FuncFullNameTemplate + $"`{parametersCount + 1}");
            }
        }

        /// <summary>
        /// Boolean/bool: true, false (1 byte)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Boolean = new("System.Boolean", sizeof(bool), DSharpTokenType.Bool, DSharpLiteralType.Bool, &ToBoolean);
        /// <summary>
        /// Unsigned byte: 0-255 (1 byte)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Byte = new("System.Byte", sizeof(byte), DSharpTokenType.Byte, DSharpLiteralType.Byte, &ToByte, new(byte.MinValue, byte.MaxValue, typeof(byte)));
        /// <summary>
        /// Signed byte: -128-127 (1 byte)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo SByte = new("System.SByte", sizeof(sbyte), DSharpTokenType.SByte, DSharpLiteralType.SByte, &ToSByte, new(sbyte.MinValue, sbyte.MaxValue, typeof(sbyte)));
        /// <summary>
        /// UTF-16 character is unsigned short (2 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Char = new("System.Char", sizeof(char), DSharpTokenType.Char, DSharpLiteralType.Char, &ToChar, new(char.MinValue, char.MaxValue, typeof(char)));
        /// <summary>
        /// Decimal: ±1.0 x 10^-28 to ±7.9228 x 10^28, 28-29 digits (16 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Decimal = new("System.Decimal", sizeof(decimal), DSharpTokenType.Decimal, DSharpLiteralType.Decimal, &ToDecimal, new((double)decimal.MinValue, (double)decimal.MaxValue, typeof(decimal)));
        /// <summary>
        /// Double precision floating-point number: ±5.0 × 10^−324 to ±1.7 × 10^308, ~15-17 digits (8 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Double = new("System.Double", sizeof(double), DSharpTokenType.Double, DSharpLiteralType.Double, &ToDouble, new(double.MinValue, double.MaxValue, typeof(double)));
        /// <summary>
        /// Single precision floating-point number: ±1.5 x 10^−45 to ±3.4 x 10^38, ~6-9 digits (4 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Single = new("System.Single", sizeof(float), DSharpTokenType.Float, DSharpLiteralType.Float, &ToSingle, new(float.MinValue, float.MaxValue, typeof(float)));
        /// <summary>
        /// Integer: -2,147,483,648 to 2,147,483,647 (4 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Int32 = new("System.Int32", sizeof(int), DSharpTokenType.Int, DSharpLiteralType.Int, &ToInt32, new(int.MinValue, int.MaxValue, typeof(int)));
        /// <summary>
        /// Unsigned integer: 0 to 4,294,967,295 (4 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo UInt32 = new("System.UInt32", sizeof(uint), DSharpTokenType.UInt, DSharpLiteralType.UInt, &ToUInt32, new(uint.MinValue, uint.MaxValue, typeof(uint)));
        /// <summary>
        /// Native integer which size depends on platform (4 or 8 bytes)
        /// </summary>
#if NET10_0
        public static readonly DSharpBuildInTypeInfo IntPtr = new("System.IntPtr", sizeof(nint), DSharpTokenType.Nint, DSharpLiteralType.NInt, &ToIntPtr, new(nint.MinValue, nint.MaxValue, typeof(nint)));
#else
        public static readonly DSharpBuildInTypeInfo IntPtr = new("System.IntPtr", sizeof(nint), DSharpTokenType.Nint, DSharpLiteralType.NInt, &ToIntPtr, new(sizeof(nint) == sizeof(long) ? long.MinValue : int.MinValue, sizeof(nint) == sizeof(long) ? long.MaxValue : int.MaxValue, typeof(nint)));
#endif
        /// <summary>
        /// Unsigned native integer which size depends on platform (4 or 8 bytes)
        /// </summary>
#if NET10_0_OR_GREATER
        public static readonly DSharpBuildInTypeInfo UIntPtr = new("System.UIntPtr", sizeof(nuint), DSharpTokenType.Nuint, DSharpLiteralType.NUInt, &ToUIntPtr, new(nuint.MinValue, nuint.MaxValue, typeof(nuint)));
#else
        public static readonly DSharpBuildInTypeInfo UIntPtr = new("System.UIntPtr", sizeof(nuint), DSharpTokenType.Nuint, DSharpLiteralType.NUInt, &ToUIntPtr, new(sizeof(nuint) == sizeof(ulong) ? ulong.MinValue : uint.MinValue, sizeof(nuint) == sizeof(ulong) ? ulong.MaxValue : uint.MaxValue, typeof(nuint)));
#endif
        /// <summary>
        /// Long: -9,223,372,036,854,775,808 to 9,223,372,036,854,775,807 (8 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Int64 = new("System.Int64", sizeof(long), DSharpTokenType.Long, DSharpLiteralType.Long, &ToInt64, new(long.MinValue, long.MaxValue, typeof(long)));
        /// <summary>
        /// Unsigned long: 0 to 18,446,744,073,709,551,615 (8 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo UInt64 = new("System.UInt64", sizeof(ulong), DSharpTokenType.ULong, DSharpLiteralType.ULong, &ToUInt64, new(ulong.MinValue, ulong.MaxValue, typeof(ulong)));
        /// <summary>
        /// Short integer: -32,768 to 32,767 (2 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Int16 = new("System.Int16", sizeof(short), DSharpTokenType.Short, DSharpLiteralType.Short, &ToInt16, new(short.MinValue, short.MaxValue, typeof(short)));
        /// <summary>
        /// Unsigned short integer: 0 to 65,535 (2 bytes)
        /// </summary>
        public static readonly DSharpBuildInTypeInfo UInt16 = new("System.UInt16", sizeof(ushort), DSharpTokenType.UShort, DSharpLiteralType.UShort, &ToUInt16, new(ushort.MinValue, ushort.MaxValue, typeof(ushort)));
        /// <summary>
        /// Empty structure that represents non returning value
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Void = new("System.Void", 0, DSharpTokenType.Void, null, null);
        /// <summary>
        /// Empty structure that represents null value
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Null = new("System.Null", 0, DSharpTokenType.Null, DSharpLiteralType.Null, null);
        /// <summary>
        /// Structure that represents nullable value
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Nullable = new("System.Nullable`1");
        /// <summary>
        /// Structure that represents spans
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Span = new("System.Span`1");
        /// <summary>
        /// Object type which root of all objects
        /// </summary>
        public static readonly DSharpBuildInTypeInfo Object = new("System.Object", -1, DSharpTokenType.Object, null, null);
        /// <summary>
        /// UTF-16 string
        /// </summary>
        public static readonly DSharpBuildInTypeInfo String = new("System.String", -1, DSharpTokenType.String, DSharpLiteralType.String, null);

        /// <summary>
        /// Dictionary of all build-in value types
        /// </summary>
        public static ReadOnlyDictionary<string, DSharpBuildInTypeInfo> AllValueTypes
        {
            get
            {
                if (field == null)
                {
                    Dictionary<string, DSharpBuildInTypeInfo> values = new()
                    {
                        { Int32.FullName, Int32 },
                        { UInt32.FullName, UInt32 },
                        { Int64.FullName, Int64 },
                        { UInt64.FullName, UInt64 },
                        { Int16.FullName, Int16 },
                        { UInt16.FullName, UInt16 },
                        { IntPtr.FullName, IntPtr },
                        { UIntPtr.FullName, UIntPtr },
                        { Byte.FullName, Byte },
                        { SByte.FullName, SByte },
                        { Boolean.FullName, Boolean },
                        { Char.FullName, Char },
                        { Decimal.FullName, Decimal },
                        { Double.FullName, Double },
                        { Single.FullName, Single },
                        { Void.FullName, Void },
                    };

                    field = new(values);
                }

                return field;
            }
        }
        /// <summary>
        /// Dictionary of all build-in types
        /// </summary>
        public static ReadOnlyDictionary<string, DSharpBuildInTypeInfo> AllTypes
        {
            get
            {
                if (field == null)
                {
                    Dictionary<string, DSharpBuildInTypeInfo> values = new()
                    {
                        { Int32.FullName, Int32 },
                        { UInt32.FullName, UInt32 },
                        { Int64.FullName, Int64 },
                        { UInt64.FullName, UInt64 },
                        { Int16.FullName, Int16 },
                        { UInt16.FullName, UInt16 },
                        { IntPtr.FullName, IntPtr },
                        { UIntPtr.FullName, UIntPtr },
                        { Byte.FullName, Byte },
                        { SByte.FullName, SByte },
                        { Boolean.FullName, Boolean },
                        { Char.FullName, Char },
                        { Decimal.FullName, Decimal },
                        { Double.FullName, Double },
                        { Single.FullName, Single },
                        { Object.FullName, Object },
                        { String.FullName, String },
                        { Void.FullName, Void },
                    };

                    field = new(values);
                }

                return field;
            }
        }

        /// <summary>
        /// Literal values size. LiteralSizes[(int)DSharpLiteralType]
        /// </summary>
        internal static readonly int[] LiteralSizes =
        [
            0,
            Boolean.Size,
            Byte.Size,
            SByte.Size,
            Char.Size,
            Int16.Size,
            UInt16.Size,
            Int32.Size,
            UInt32.Size,
            Int64.Size,
            UInt64.Size,
            IntPtr.Size,
            UIntPtr.Size,
            Single.Size,
            Double.Size,
            Decimal.Size,
            String.Size,
        ];

        private static readonly Dictionary<DSharpLiteralType, DSharpBuildInTypeInfo> _literalTypesInfo = [];

        #region Controls

        /// <summary>
        /// Try get build-in type by token
        /// </summary>
        /// <param name="assembly">Assembly for searching type</param>
        /// <param name="standardTypeToken">Token that represents type</param>
        /// <param name="result">Type that found</param>
        /// <returns>Is type found</returns>
        public static bool TryGetType(IDSharpAssembly assembly, DSharpTokenType standardTypeToken, [NotNullWhen(true)] out IDSharpType? result)
        {
            result = null;

            foreach (var info in AllTypes.Values)
            {
                if (info.Token == standardTypeToken)
                {
                    result = assembly.GetType(info.FullName);
                    return true;
                }
            }

            return false;
        }
        /// <summary>
        /// Try get information about standard type by name
        /// </summary>
        /// <param name="name">Short or full name of type</param>
        /// <param name="result">Information about type</param>
        /// <returns>Is information found</returns>
        public static bool TryGetTypeInfo(string name, [NotNullWhen(true)] out DSharpBuildInTypeInfo result)
        {
            result = default;

            foreach (var info in AllTypes.Values)
            {
                if (info.ShortName == name || info.FullName == name)
                {
                    result = info;
                    return true;
                }
            }

            return false;
        }
        /// <summary>
        /// Try get information about standard type
        /// </summary>
        /// <param name="type">Standard type</param>
        /// <param name="result">Information about type</param>
        /// <returns>Is information found</returns>
        public static bool TryGetInfo(IDSharpType type, [NotNullWhen(true)] out DSharpBuildInTypeInfo result)
        {
            return TryGetTypeInfo(type.FullName, out result);
        }
        /// <summary>
        /// Try get information about standard type by literal type
        /// </summary>
        /// <param name="type">Literal type</param>
        /// <param name="result">Information about type</param>
        /// <returns>Is information found</returns>
        public static bool TryGetTypeInfo(DSharpLiteralType type, [NotNullWhen(true)] out DSharpBuildInTypeInfo result)
        {
            if (_literalTypesInfo.TryGetValue(type, out result))
            {
                return true;
            }

            var token = type.ToToken();

            foreach (var info in AllTypes.Values)
            {
                if (info.Token == token)
                {
                    result = info;
                    _literalTypesInfo.Add(type, result);
                    return true;
                }
            }

            result = default;
            return false;
        }
        /// <summary>
        /// Try get value type by it's index in <see cref="AllValueTypes"/>
        /// </summary>
        /// <param name="index">Value type index</param>
        /// <param name="result">Information about type</param>
        /// <returns>Is type information found</returns>
        public static bool TryGetValueTypeByIndex(int index, [NotNullWhen(true)] out DSharpBuildInTypeInfo result)
        {
            if (index == -1)
            {
                result = default;
                return false;
            }

            int i = 0;

            foreach (var info in AllValueTypes.Values)
            {
                if (i == index)
                {
                    result = info;
                    return true;
                }
            }

            result = default;
            return false;
        }
        /// <summary>
        /// Try get value type index from <see cref="AllValueTypes"/>
        /// </summary>
        /// <param name="type">Type to search index</param>
        /// <param name="result">Type index</param>
        /// <returns>Is index found</returns>
        public static bool TryGetValueTypeIndex(IDSharpType type, out int result)
        {
            result = 0;
            var fullName = type.FullName;

            foreach (var info in AllValueTypes.Values)
            {
                if (info.FullName == fullName)
                {
                    return true;
                }

                result++;
            }

            result = -1;
            return false;
        }

        /// <summary>
        /// Check type is point-floating
        /// </summary>
        /// <param name="type">Type to check</param>
        /// <returns>Is specified type point-floating</returns>
        public static bool IsPointFloating(this DSharpBuildInTypeInfo type)
        {
            return type == Single ||
                   type == Double ||
                   type == Decimal;
        }
        /// <summary>
        /// Check type is unsigned
        /// </summary>
        /// <param name="type">Type to check</param>
        /// <returns>Is specified type unsigned</returns>
        public static bool IsUnsigned(this DSharpBuildInTypeInfo type)
        {
            return type == Byte ||
                   type == UInt32 ||
                   type == UInt64 ||
                   type == UInt16 ||
                   type == UIntPtr;
        }
        /// <summary>
        /// Check type is number
        /// </summary>
        /// <param name="type">Type to check</param>
        /// <param name="orBoolean">Count boolean type as number</param>
        /// <returns>Is specified type number</returns>
        public static bool IsNumber(this DSharpBuildInTypeInfo type, bool orBoolean = false)
        {
            return type.Size > 0 && (orBoolean || type != Boolean);
        }
        /// <summary>
        /// Check type is number
        /// </summary>
        /// <param name="type">Type to check</param>
        /// <param name="orBoolean">Count boolean type as number</param>
        /// <returns>Is specified type number</returns>
        public static bool IsNumber(this IDSharpType type, bool orBoolean = false)
        {
            if (TryGetInfo(type, out var info))
            {
                return info.IsNumber(orBoolean);
            }

            return false;
        }
        /// <summary>
        /// Check is target build-in type can be casted to destination build-in type
        /// </summary>
        /// <param name="target">Type to casting</param>
        /// <param name="destination">Cast destination type</param>
        /// <returns>Is target type can be casted to destination type</returns>
        public static DSharpCastAvailability CanCast(this DSharpBuildInTypeInfo target, DSharpBuildInTypeInfo destination)
        {
            if (target == destination)
            {
                return DSharpCastAvailability.Implicit;
            }
            if (!IsNumber(target) || !IsNumber(destination))
            {
                return DSharpCastAvailability.No;
            }
            if (IsPointFloating(target) && !IsPointFloating(destination) ||
                target.Size > destination.Size ||
                (target.Size >= destination.Size &&
                 (IsUnsigned(target) && !IsUnsigned(destination) ||
                  !IsUnsigned(target) && IsUnsigned(destination))))
            {
                return DSharpCastAvailability.Explicit;
            }

            return DSharpCastAvailability.Implicit;
        }
        /// <summary>
        /// Get bigger type between two types. Both types should be build-in primitives
        /// </summary>
        /// <param name="current">Current type</param>
        /// <param name="other">Other type</param>
        /// <returns>Bigger type between two types</returns>
        public static IDSharpType GetBigger(this IDSharpType current, IDSharpType other)
        {
            if (current == other)
            {
                return current;
            }
            if (!TryGetInfo(current, out var currentInfo) || 0 >= currentInfo.Size ||
                !TryGetInfo(other, out var otherInfo) || 0 >= otherInfo.Size)
            {
                throw new DSharpException($"Both types should be build-in primitives, got \"{current}\" and \"{other}\"");
            }
            if (currentInfo.Size == otherInfo.Size)
            {
                return currentInfo.IsUnsigned() ? current : other;
            }

            return currentInfo.Size > otherInfo.Size ? current : other;
        }

        #endregion

        #region Converters

        private static DSharpLiteralValue ToString(DSharpObject* obj) => DSharpObjectConverter.ToString(obj);
        private static DSharpNumber ToByte(DSharpObject* obj) => *DSharpObject.GetData(obj);
        private static DSharpNumber ToSByte(DSharpObject* obj) => *(sbyte*)DSharpObject.GetData(obj);
        private static DSharpNumber ToInt16(DSharpObject* obj) => *(short*)DSharpObject.GetData(obj);
        private static DSharpNumber ToUInt16(DSharpObject* obj) => *(ushort*)DSharpObject.GetData(obj);
        private static DSharpNumber ToInt32(DSharpObject* obj) => *(int*)DSharpObject.GetData(obj);
        private static DSharpNumber ToUInt32(DSharpObject* obj) => *(uint*)DSharpObject.GetData(obj);
        private static DSharpNumber ToInt64(DSharpObject* obj) => *(long*)DSharpObject.GetData(obj);
        private static DSharpNumber ToUInt64(DSharpObject* obj) => *(ulong*)DSharpObject.GetData(obj);
        private static DSharpNumber ToSingle(DSharpObject* obj) => *(float*)DSharpObject.GetData(obj);
        private static DSharpNumber ToDouble(DSharpObject* obj) => *(double*)DSharpObject.GetData(obj);
        private static DSharpNumber ToDecimal(DSharpObject* obj) => *(decimal*)DSharpObject.GetData(obj);
        private static DSharpNumber ToIntPtr(DSharpObject* obj) => *(nint*)DSharpObject.GetData(obj);
        private static DSharpNumber ToUIntPtr(DSharpObject* obj) => *(nuint*)DSharpObject.GetData(obj);
        private static DSharpNumber ToChar(DSharpObject* obj) => *(char*)DSharpObject.GetData(obj);
        private static DSharpNumber ToBoolean(DSharpObject* obj) => *(bool*)DSharpObject.GetData(obj);

        #endregion
    }
}
