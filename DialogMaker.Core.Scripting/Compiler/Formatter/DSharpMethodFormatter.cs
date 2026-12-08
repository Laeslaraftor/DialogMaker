using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpMethodFormatter
    {
        public static void WriteCallable(IDSharpAssembly assembly, IDSharpCallableMember callable, Stream stream)
        {
            DSharpMemberFormatter.Write(assembly, callable, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, callable.ReturnType, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, callable.OverridenCallable, stream);
            DSharpDataFormatter.WriteAllParameterInfo(assembly, callable.Parameters, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, callable.GenericParameters, stream);
            stream.Write(callable.CanBeCalledDirectly);

            if (!callable.CanBeCalledDirectly)
            {
                DSharpMemberFormatter.WriteAllTokens(assembly, [.. callable.GetMethods()], stream);
            }
        }
        public static DSharpCallableMemberFormattedInfo ReadCallable(IDSharpAssembly assembly, Stream stream)
        {
            var memberInfo = DSharpMemberFormatter.Read(assembly, stream);
            var returnTypeToken = DSharpMemberFormatter.ReadNullableToken(stream);
            var overridenMemberToken = DSharpMemberFormatter.ReadNullableToken(stream);
            var parameters = DSharpDataFormatter.ReadAllParameterInfo(assembly, stream);
            var genericParameters = DSharpMemberFormatter.ReadAllTokens(stream);
            DSharpMetadataToken[] methods = [];

            if (!stream.Read<bool>())
            {
                methods = DSharpMemberFormatter.ReadAllTokens(stream);
            }

            return new(memberInfo,
                       returnTypeToken,
                       overridenMemberToken,
                       parameters,
                       genericParameters,
                       methods);
        }

        public static void Write(IDSharpAssembly assembly, IDSharpMethodInfo methodInfo, Stream stream)
        {

        }
    }
}
