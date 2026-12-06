using DialogMaker.Core.Scripting.Compiler.Formatter.Primitives;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpTypeFormatter
    {
        public static void Write(IDSharpAssembly assembly, IDSharpType type, Stream stream)
        {
            DSharpMemberFormatter.Write(assembly, type, stream);

            stream.Write(type.IsGeneric);
            stream.Write(type.ObjectType);
            stream.Write(type.Namespace != null);

            if (type.Namespace != null)
            {
                stream.WriteString(type.Namespace);
            }

            DSharpVirtualMemberFlags virtualFlags = DSharpVirtualMemberFlags.None;

            if (type.IsAbstract)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Virtual;
            }
            if (type.IsSealed)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Sealed;
            }

            stream.Write(virtualFlags);
            stream.Write(type.GenericAttributes);
            stream.Write(type.AttributeUsageFlags);

            DSharpMemberFormatter.WriteNullableToken(assembly, type.DeclaringType, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.Finalizer, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.Initializer, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.StaticInitializer, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.StaticConstructor, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.GenericTemplate, stream);
            DSharpMemberFormatter.WriteAll(assembly, type.GenericTypes, stream);
        }
    }
}
