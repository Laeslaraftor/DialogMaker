using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class GetFieldAddressInstruction(DSharpBytecodeBuilder builder, IDSharpFieldInfo field)
            : GetAddressInstruction(builder, DSharpGetAddressMember.Field)
        {
            public IDSharpFieldInfo Field { get; set; } = field;
            public unsafe override int SizeInBytes => base.SizeInBytes + DSharpBytecodeBuilderWriteContext.TokenIndexSize;

            #region Controls

            public override void Write(DSharpBytecodeBuilderWriteContext context)
            {
                base.Write(context);
                context.AddMemberReferenceAndWrite(Field);
            }
            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                return new GetFieldAddressInstruction(builder, Field);
            }
            public override object[] GetArguments()
            {
                return [Member, Field];
            }
            public override IEnumerable<IDSharpMemberInfo> GetReferencedMembers()
            {
                yield return Field;
            }

            public override string ToString()
            {
                return $"{Operation} [{Member}{(Field != null ? ", " + Field.ToString() : string.Empty)}]";
            }

            #endregion
        }
    }
}
