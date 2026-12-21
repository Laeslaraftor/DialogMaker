using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class OffsetCountInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, uint offset, int count)
            : Instruction(builder, operation)
        {
            public uint Offset { get; set; } = offset;
            public int Count { get; set; } = count;
            public override int SizeInBytes => base.SizeInBytes + sizeof(int) * 2;

            #region Управление

            public override void Write(DSharpBytecodeBuilderWriteContext context)
            {
                base.Write(context);

                var offsetBytes = BitConverter.GetBytes(Offset);
                var countBytes = BitConverter.GetBytes(Count);

                context.BytecodeStream.Write(offsetBytes);
                context.BytecodeStream.Write(countBytes);
            }

            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                return new OffsetCountInstruction(builder, Operation, Offset, Count);
            }
            public override object[] GetArguments()
            {
                return [Offset, Count];
            }

            public override string ToString()
            {
                return $"{Operation} {Offset} {Count}";
            }

            #endregion
        }
    }
}
