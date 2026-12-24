using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime.Executor;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal sealed class DSharpBytecode(IDSharpMethodInfo methodInfo, byte[] bytecode) : IDSharpMethodBytecode
    {
        public IDSharpMethodInfo MethodInfo { get; } = methodInfo;
        public int Size => bytecode.Length;
        public int InstructionsCount
        {
            get
            {
                if (_instructionsCount == -1)
                {
                    Parse();
                }

                return _instructionsCount;
            }
        }
        public IReadOnlyList<IDSharpMemberInfo> ReferencedMembers
        {
            get
            {
                if (_referencedMembers == null)
                {
                    Parse();
                }

                return _referencedMembers!;
            }
        }
        public IReadOnlyList<IDSharpParameterInfo> Variables
        {
            get
            {
                _variables ??= Parse();
                return _variables;
            }
        }

        private IReadOnlyList<IDSharpMemberInfo>? _referencedMembers;
        private IReadOnlyList<IDSharpParameterInfo>? _variables;
        private int _instructionsStartIndex = -1;
        private int _instructionsCount;

        #region Controls

        public ReadOnlySpan<byte> GetBytes()
        {
            if (_instructionsStartIndex == -1)
            {
                Parse();
            }

            return new(bytecode, _instructionsStartIndex, bytecode.Length - _instructionsStartIndex);
        }

        public void CopyTo(DSharpBytecodeBuilder builder)
        {
            throw new NotImplementedException();
        }
        public unsafe void CopyTo(UnmanagedArray<byte> byteArray)
        {
            var bytesToCopy = Math.Min(byteArray.Length, bytecode.Length);

            if (0 >= bytesToCopy)
            {
                return;
            }
            fixed (byte* bytecodePointer = bytecode)
            {
                Unsafe.CopyBlockUnaligned(byteArray.GetItemReference(0), bytecodePointer, (uint)bytesToCopy);
            }
        }
        public void Write(Stream stream) => stream.Write(bytecode);

        [MethodImpl(MethodImplOptions.Synchronized)]
        private IReadOnlyList<IDSharpParameterInfo> Parse()
        {
            if (_variables != null)
            {
                return _variables;
            }

            using MemoryStream memory = new(bytecode);
            int typesCount = memory.Read<int>();
            var referencedMemberTokens = new DSharpMetadataToken[typesCount];

            for (int i = 0; i < typesCount; i++)
            {
                referencedMemberTokens[i] = DSharpMetadataToken.Read(memory);
            }

            var parameters = DSharpDataFormatter.ReadAllParameterInfo(MethodInfo.Assembly, referencedMemberTokens, memory);
            var variables = parameters.Length > 0 ? new(parameters) : _emptyParameters;
            _referencedMembers = new DSharpLazyMembersReadOnlyList<IDSharpMemberInfo>(MethodInfo.Assembly, referencedMemberTokens);
            _variables = variables;
            _instructionsCount = memory.Read<int>();
            _instructionsStartIndex = (int)memory.Position;

            return variables;
        }

        #endregion

        #region Static

        private static readonly ReadOnlyCollection<IDSharpParameterInfo> _emptyParameters = new([]);

        #endregion
    }
}
