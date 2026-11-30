using DialogMaker.Core.Scripting.Compiler.Builders;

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
        }
        private void CompileAttachedAttributes(DSharpAttributeDataBuilder attribute, AttributeAttachInfo info)
        {
            

            var node = info.Node;
            var member = info.Member;
        }
    }
}
