using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class TwoMembersInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, IDSharpMemberInfo firstMember, IDSharpMemberInfo secondMember)
            : Instruction(builder, operation)
        {
            /// <summary>
            /// First argument member
            /// </summary>
            public IDSharpMemberInfo FirstMember { get; set; } = firstMember;
            /// <summary>
            /// Second argument member
            /// </summary>
            public IDSharpMemberInfo SecondMember { get; set; } = secondMember;
            public override unsafe int SizeInBytes => base.SizeInBytes + DSharpBytecodeBuilderWriteContext.TokenIndexSize * 2;

            #region Controls

            public override void Write(DSharpBytecodeBuilderWriteContext context)
            {
                base.Write(context);
                context.AddMemberReferenceAndWrite(FirstMember);
                context.AddMemberReferenceAndWrite(SecondMember);
            }

            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                return new TwoMembersInstruction(builder, Operation, FirstMember, SecondMember);
            }
            public override object[] GetArguments()
            {
                return [FirstMember, SecondMember];
            }
            public override IEnumerable<IDSharpMemberInfo> GetReferencedMembers()
            {
                yield return FirstMember;
                yield return SecondMember;
            }

            public override string ToString()
            {
                return $"{Operation} [{FirstMember}, {SecondMember}]";
            }

            #endregion
        }
    }
}
