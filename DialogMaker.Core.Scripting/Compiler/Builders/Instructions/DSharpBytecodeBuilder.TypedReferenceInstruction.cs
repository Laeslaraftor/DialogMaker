using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class TypedReferenceInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, IDSharpType type)
            : ReferenceInstruction(builder, operation)
        {
            public IDSharpType Type { get; } = type;
            public unsafe override int SizeInBytes => base.SizeInBytes + DSharpBytecodeBuilderWriteContext.TokenIndexSize;

            #region Управление

            public override void Write(DSharpBytecodeBuilderWriteContext context)
            {
                base.Write(context);
                context.AddMemberReferenceAndWrite(Type);
            }

            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                return new TypedReferenceInstruction(builder, Operation, Type)
                {
                    ReferencedInstruction = ReferencedInstruction
                };
            }
            public override object[] GetArguments()
            {
                if (ReferencedInstruction == null)
                {
                    return [Type];
                }

                return [ReferencedInstruction, Type];
            }
            public override IEnumerable<IDSharpMemberInfo> GetReferencedMembers()
            {
                yield return Type;
            }

            public override string ToString()
            {
                if (ReferencedInstruction == null)
                {
                    return $"{Operation} [{Type}]";
                }

                return $"{Operation} [{ToStringReference(this)}, {Type}]";
            }

            #endregion
        }
    }
}
