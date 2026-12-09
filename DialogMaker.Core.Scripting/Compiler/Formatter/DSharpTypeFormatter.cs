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
            stream.WriteNullableString(type.Namespace);

            DSharpVirtualMemberFlags virtualFlags = DSharpVirtualMemberFlags.None;

            if (type.IsAbstract)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Abstract;
            }
            if (type.IsSealed)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Sealed;
            }

            stream.Write(virtualFlags);
            stream.Write(type.GenericAttributes);
            stream.Write(type.AttributeUsageFlags);

            DSharpMemberFormatter.WriteNullableToken(assembly, type.Finalizer, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.Initializer, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.StaticInitializer, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.StaticConstructor, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, type.GenericTemplate, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.GenericTypes, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.GenericParameters, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.BaseTypes, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.ChildrenTypes, stream);

            DSharpMemberFormatter.WriteAllTokens(assembly, type.Fields, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.Constructors, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.Methods, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.Properties, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.Indexers, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.Events, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.CastOperators, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, type.Operators, stream);
        }
        public static DSharpLazyType Read(IDSharpAssembly assembly, Stream stream)
        {
            DSharpTypeFormattedInfo info = new(DSharpMemberFormatter.Read(assembly, stream),
                                               stream.Read<bool>(),
                                               stream.Read<DSharpObjectType>(),
                                               stream.ReadNullableString(),
                                               stream.Read<DSharpVirtualMemberFlags>(),
                                               stream.Read<DSharpGenericTypeAttributes>(),
                                               stream.Read<DSharpAttributeUsageFlags>(),
                                               DSharpMemberFormatter.ReadNullableToken(stream),
                                               DSharpMemberFormatter.ReadNullableToken(stream),
                                               DSharpMemberFormatter.ReadNullableToken(stream),
                                               DSharpMemberFormatter.ReadNullableToken(stream),
                                               DSharpMemberFormatter.ReadNullableToken(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream),
                                               DSharpMemberFormatter.ReadAllTokens(stream));

            return new(assembly, info);
        }
    }
}
