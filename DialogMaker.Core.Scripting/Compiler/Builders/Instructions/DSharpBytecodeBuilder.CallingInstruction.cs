using DialogMaker.Core.Scripting.Runtime;
using static DialogMaker.Core.Scripting.Runtime.DSharpDelegateType;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public partial class DSharpBytecodeBuilder
    {
        public class CallingInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, DSharpMethodCallingInfo? callingInfo, IDSharpMemberInfo accessedMember)
            : Instruction(builder, operation)
        {
            public CallingInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, DSharpMethodCallingInfo callingInfo)
                : this(builder, operation, callingInfo, callingInfo.Callable)
            {
            }
            public CallingInstruction(DSharpBytecodeBuilder builder, DSharpBytecodeOperation operation, IDSharpMemberInfo accessedMember)
                : this(builder, operation, null, accessedMember)
            {
            }

            /// <summary>
            /// Information about calling generic method
            /// </summary>
            public DSharpMethodCallingInfo? CallingInfo { get; set; } = callingInfo;
            /// <summary>
            /// Member that should be accessed
            /// </summary>
            public IDSharpMemberInfo AccessedMember { get; set; } = accessedMember;
            /// <summary>
            /// Is default method calling requested
            /// </summary>
            public bool RequestDefaultCalling { get; set; }
            public unsafe override int SizeInBytes
            {
                get
                {
                    int size = base.SizeInBytes + DSharpBytecodeBuilderWriteContext.TokenIndexSize + sizeof(DSharpMethodCallingType);

                    if (CallingInfo != null)
                    {
                        size += sizeof(int) + CallingInfo.GenericParameters.Count * DSharpBytecodeBuilderWriteContext.TokenIndexSize;
                        //var replacedTypes = CallingInfo.Callable.GetReplacedTypesByGenericParameters(BytecodeBuilder.Method.Assembly, [.. CallingInfo.GenericParameters.Values]);
                        //size += sizeof(int) + replacedTypes.Count * 2 * DSharpBytecodeBuilderWriteContext.TokenIndexSize;
                    }

                    return size;
                }
            }

            #region Управление

            public override void Write(DSharpBytecodeBuilderWriteContext context)
            {
                base.Write(context);

                var callingMethod = AccessedMember;
                var callingInfo = CallingInfo;
                var callingType = AccessedMember.GetRequiredCallingType(RequestDefaultCalling);

                if (callingInfo != null && !callingInfo.Callable.CanBeCalledDirectly)
                {
                    throw new InvalidOperationException($"Direct calling is unavailable for \"{callingInfo}\"");
                }

                context.AddMemberReferenceAndWrite(callingMethod);
                context.BytecodeStream.Write(callingType);
                context.BytecodeStream.Write(callingInfo != null);

                if (callingInfo != null)
                {
                    context.BytecodeStream.Write(callingInfo.GenericParameters.Count);

                    foreach (var genericParameter in callingInfo.GenericParameters.Values)
                    {
                        context.AddMemberReferenceAndWrite(genericParameter);
                    }

                    //var replacedTypes = callingInfo.Callable.GetReplacedTypesByGenericParameters(BytecodeBuilder.Method.Assembly, [.. callingInfo.GenericParameters.Values]);

                    //context.BytecodeStream.Write(replacedTypes.Count);

                    //foreach (var info in replacedTypes)
                    //{
                    //    context.AddMemberReferenceAndWrite(info.Key);
                    //    context.AddMemberReferenceAndWrite(info.Value);
                    //}
                }
            }

            public override Instruction Copy(DSharpBytecodeBuilder builder)
            {
                return new CallingInstruction(builder, Operation, CallingInfo, AccessedMember)
                {
                    RequestDefaultCalling = RequestDefaultCalling
                };
            }
            public override object[] GetArguments()
            {
                var callingInfo = CallingInfo;

                object[] arguments = new object[(callingInfo?.GenericParameters.Count ?? 0) + 2];
                arguments[0] = AccessedMember;
                arguments[1] = AccessedMember.GetRequiredCallingType(RequestDefaultCalling);

                if (arguments.Length == 2 || callingInfo == null)
                {
                    return arguments;
                }

                int i = 2;

                foreach (var info in callingInfo.GenericParameters)
                {
                    arguments[i] = info.Value;
                    i++;
                }

                return arguments;
            }
            public override IEnumerable<IDSharpMemberInfo> GetReferencedMembers()
            {
                yield return AccessedMember;

                var callingInfo = CallingInfo;

                if (callingInfo != null)
                {
                    foreach (var genericParameter in callingInfo.GenericParameters.Values)
                    {
                        yield return genericParameter;
                    }
                    //var replacedTypes = callingInfo.Callable.GetReplacedTypesByGenericParameters(BytecodeBuilder.Method.Assembly, [.. callingInfo.GenericParameters.Values]);

                    //foreach (var info in replacedTypes)
                    //{
                    //    yield return info.Key;
                    //    yield return info.Value;
                    //}
                }
            }

            public override string ToString()
            {
                if (CallingInfo != null)
                {
                    return $"{Operation} [{(RequestDefaultCalling ? "default: " : string.Empty)}{CallingInfo.Callable.ToString(CallingInfo.GenericParameters)}]";
                }

                return $"{Operation} [{(RequestDefaultCalling ? "default: " : string.Empty)}{AccessedMember}]";
            }

            #endregion
        }
    }
}
