using DialogMaker.Core.Scripting.Compiler.Builders;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of method bytecode
    /// </summary>
    public interface IDSharpMethodBytecode
    {
        /// <summary>
        /// Size of bytecode in bytes
        /// </summary>
        public int Size { get; }
        /// <summary>
        /// Total amount of instructions
        /// </summary>
        public int InstructionsCount { get; }
        /// <summary>
        /// List of type tokens which references by some instructions and variables. 
        /// Every metadata token is unique
        /// </summary>
        public IReadOnlyList<DSharpMetadataToken> TypeTokens { get; }
        /// <summary>
        /// List of all local variables that used in current bytecode
        /// </summary>
        public IReadOnlyList<IDSharpParameterInfo> Variables { get; }

        /// <summary>
        /// Get raw bytecode
        /// </summary>
        /// <returns>Span with raw bytecode</returns>
        public ReadOnlySpan<byte> GetBytes();

        /// <summary>
        /// Copy bytecode of current method to specified bytecode builder
        /// </summary>
        /// <param name="builder">Bytecode builder for copying bytecode</param>
        public void CopyTo(DSharpBytecodeBuilder builder);
        /// <summary>
        /// Write bytecode to provided stream
        /// </summary>
        /// <param name="stream">Stream for writing bytecode to it</param>
        public void Write(Stream stream);
    }
}
