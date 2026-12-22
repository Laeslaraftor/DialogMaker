using DialogMaker.Core.Scripting.Runtime;
namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class ParameterMemberInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, IDSharpParameterInfo parameter, IDSharpMemberInfo memberInfo)
            : ParameterInstruction(builder, operation, parameter)
        {
            public IDSharpMemberInfo MemberInfo { get; set; } = memberInfo;
            public override unsafe int SizeInBytes => base.SizeInBytes + DSharpBytecodeBuilderWriteContext.TokenIndexSize;

            #region Controls

            public override void Write(DSharpBytecodeBuilderWriteContext context)
            {
                base.Write(context);
                context.AddMemberReferenceAndWrite(MemberInfo);
            }

            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                var parameter = ReplaceParameter(BytecodeBuilder, builder, Parameter);
                return new ParameterMemberInstruction(builder, Operation, parameter, MemberInfo);
            }
            public override object[] GetArguments()
            {
                return [Parameter, MemberInfo];
            }
            public override IEnumerable<IDSharpMemberInfo> GetReferencedMembers()
            {
                yield return MemberInfo;
            }

            public override string ToString()
            {
                return $"{Operation} [{Parameter?.Name}, {MemberInfo}]";
            }

            #endregion
        }
    }
}
