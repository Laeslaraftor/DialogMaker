using System.Runtime.InteropServices;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Metadata token of D# type
    /// </summary>
    /// <param name="index">Metadata token value</param>
    [StructLayout(LayoutKind.Explicit)]
    public readonly struct DSharpMetadataToken(DSharpMetadataTokenType type, DSharpMetadataTokenMode mode, bool isGeneric, int index, bool isExtra = false)
        : IEquatable<DSharpMetadataToken>
    {
        /// <summary>
        /// Type of referenced member
        /// </summary>
        public DSharpMetadataTokenType Type => _type;
        /// <summary>
        /// Metadata token mode
        /// </summary>
        public DSharpMetadataTokenMode Mode => _mode;
        /// <summary>
        /// Is metadata token represents generic member
        /// </summary>
        public bool IsGeneric => _isGeneric;
        /// <summary>
        /// Is metadata token represents extra member
        /// </summary>
        public bool IsExtra => _isExtra;
        /// <summary>
        /// Index of this token
        /// </summary>
        public int Index => _index;

        [FieldOffset(0)]
        private readonly DSharpMetadataTokenType _type = type;
        [FieldOffset(1)]
        private readonly DSharpMetadataTokenMode _mode = mode;
        [FieldOffset(2)]
        private readonly bool _isGeneric = isGeneric;
        [FieldOffset(3)]
        private readonly bool _isExtra = isExtra;
        [FieldOffset(4)]
        private readonly int _index = index;

        #region Controls

        /// <summary>
        /// Write metadata token to stream
        /// </summary>
        /// <param name="stream">Stream for writing current token</param>
        public void Write(Stream stream)
        {
            stream.Write(this);
        }

        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        /// <param name="other"><inheritdoc/></param>
        /// <returns><inheritdoc/></returns>
        public bool Equals(DSharpMetadataToken other)
        {
            return _index == other._index &&
                   _type == other._type &&
                   _isGeneric == other._isGeneric &&
                   _isExtra == other._isExtra &&
                   _mode == other._mode;
        }
        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        /// <returns><inheritdoc/></returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(_type, _mode, _isGeneric, _isExtra, _index);
        }
        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        /// <param name="obj"><inheritdoc/></param>
        /// <returns><inheritdoc/></returns>
        public override bool Equals(object? obj)
        {
            return obj is DSharpMetadataToken other &&
                   Equals(other);
        }
        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        /// <returns><inheritdoc/></returns>
        public override string ToString() => $"{(_isGeneric ? "G_" : string.Empty)}{Mode}[{Type}]: {_index}";

        #endregion

        #region Operators

        public static bool operator ==(DSharpMetadataToken l, DSharpMetadataToken r) => l.Equals(r);
        public static bool operator !=(DSharpMetadataToken l, DSharpMetadataToken r) => !l.Equals(r);

        #endregion

        #region Static

        /// <summary>
        /// Read metadata token from stream
        /// </summary>
        /// <param name="stream">Stream that contains metadata token</param>
        /// <returns>Metadata token from stream</returns>
        public static DSharpMetadataToken Read(Stream stream)
        {
            return stream.Read<DSharpMetadataToken>();
        }

        #endregion
    }
}
