using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler
{
    public partial class DSharpScriptCompiler
    {
        private readonly HashSet<DSharpAttributeDataBuilder> _alreadyCompiledAttributes = [];

        private void CompileAttachedAttributes(AttributeAttachInfo info)
        {
            if (_alreadyCompiledAttributes.Contains(info.AttributeData))
            {
                return;
            }

            _alreadyCompiledAttributes.Add(info.AttributeData);

            try
            {
                CompileAttachedAttributes(info.AttributeData, info);
            }
            catch
            {
                _alreadyCompiledAttributes.Remove(info.AttributeData);
                throw;
            }

            info.AttributeData.CompileRequest = null;
        }
        private void CompileAttachedAttributes(DSharpAttributeDataBuilder attribute, AttributeAttachInfo info)
        {
            var node = info.Node;
            var member = info.Member;
            var type = attribute.AttributeType;

            if (type.ObjectType != DSharpObjectType.Attribute)
            {
                throw new DSharpCompilerException($"Type \"{type}\" is not attribute. All attributes should inherits from \"{Assembly.AttributeType}\"", node);
            }
            if (type is DSharpTypeBuilder attributeTypeBuilder &&
                attributeTypeBuilder.Attributes.Count > 0)
            {
                foreach (var data in attributeTypeBuilder.Attributes)
                {
                    if (data is DSharpAttributeDataBuilder dataBuilder)
                    {
                        dataBuilder.CompileRequest?.Invoke();
                    }
                }
            }
            if (node.Arguments.Count > 0)
            {
                var attributeContext = CreateContext(type);
                var constructor = attributeContext.FindConstructor(node.Arguments)
                    ?? throw new DSharpCompilerException($"Unable to find constructor with {node.Arguments.Count} parameters at \"{type}\"", node); ;

                if (constructor.Callable is not IDSharpMethodInfo methodConstructor)
                {
                    throw new DSharpCompilerException($"Constructor \"{constructor.Callable}\" is not a method", node);
                }

                var parameters = constructor.Callable.GetParameters();

                if (parameters.Length != node.Arguments.Count)
                {
                    throw new DSharpCompilerException($"Parameters not match to constructor parameters count at \"{constructor.Callable}\"", node);
                }

                List<DSharpPresetValue> arguments = [];

                for (int i = 0; i < parameters.Length; i++)
                {
                    arguments.Add(CompilePresetValue(member, node.Arguments[0], parameters[0].Type));
                }

                attribute.Constructor = methodConstructor;
                attribute.ConstructorParameters.AddRange(arguments);
            }
            if (node.MembersValue.Count > 0)
            {
                var attributeContext = CreateContext(type);

                foreach (var valueInfo in node.MembersValue)
                {
                    if (!attributeContext.TryResolveMember(valueInfo.Key, out var searchResult))
                    {
                        throw new DSharpCompilerException($"Unable to resolve member \"{valueInfo.Key.Name}\" at \"{type}\"", valueInfo.Key);
                    }

                    var returnType = searchResult.GetReturnType(Assembly);
                    var value = CompilePresetValue(searchResult.MemberInfo, valueInfo.Value, returnType);

                    try
                    {
                        attribute.AddMemberValue(searchResult.MemberInfo, value);
                    }
                    catch
                    {
                        attribute.ClearMemberValues();
                        throw;
                    }
                }
            }
            if (member is DSharpTypeBuilder typeBuilder &&
                type.FullName == DSharpBuildInTypes.Extra.AttributeUsage)
            {
                var attributeUsage = DSharpAttributeUsageType.Create(type);
                typeBuilder.AttributeUsageFlags = attributeUsage.GetFlags(attribute);
            }

            var attachTestResult = type.AttributeCanBeAttachedTo(member, true);

            if (attachTestResult == DSharpAttributeAttachAvailabilityResult.AttributeIsNotTargetsToMember)
            {
                throw new DSharpCompilerException($"Attribute \"{type}\" cannot be attached to \"{member}\" because it not targets to such members", node);
            }
            else if (attachTestResult == DSharpAttributeAttachAvailabilityResult.SuchAttributeAlreadyAttachedToMember)
            {
                throw new DSharpCompilerException($"Attribute \"{type}\" cannot be attached to \"{member}\" multiple times", node);
            }

            attribute.ValidateParameters();
        }
    }
}
