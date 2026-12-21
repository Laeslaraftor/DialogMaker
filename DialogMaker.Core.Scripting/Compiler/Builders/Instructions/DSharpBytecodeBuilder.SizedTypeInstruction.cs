using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class SizedTypeInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, IDSharpMemberInfo memberInfo, int size)
            : TypeInstruction(builder, operation, memberInfo)
        {
            public int Size { get; set; } = size;
            public override int SizeInBytes => base.SizeInBytes + sizeof(int);

            #region Controls

            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                return new SizedTypeInstruction(builder, Operation, MemberInfo, Size);
            }
            public override object[] GetArguments()
            {
                return [Size];
            }

            public override string ToString()
            {
                return $"{Operation} {Size}";
            }

            #endregion
        }
    }
}
