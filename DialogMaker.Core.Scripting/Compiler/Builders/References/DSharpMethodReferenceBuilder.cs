using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpMethodReferenceBuilder(IDSharpReferencesProvider referencesProvider, IDSharpMethodInfo methodInfo)
        : DSharpParameterizedMemberReferenceBuilder<IDSharpMethodInfo>(referencesProvider, methodInfo), IDSharpMethodReference
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Method;
        public int GenericParametersCount => Member.GenericParameters.Count;

        protected override void WriteImpl(Stream stream) => DSharpReferenceFormatter.WriteMethod(ReferencesProvider.Owner, this, stream);
    }
}
