using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpPropertyFormatter
    {
        public static void Write(IDSharpAssembly assembly, IDSharpPropertyInfo propertyInfo, Stream stream)
        {
            DSharpMemberFormatter.Write(assembly, propertyInfo, stream);
            assembly.CreateToken(propertyInfo.PropertyType).Write(stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, propertyInfo.OverrideProperty, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, propertyInfo.Getter, stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, propertyInfo.Setter, stream);

            stream.WriteNullable(propertyInfo.GetterAccess);
            stream.WriteNullable(propertyInfo.SetterAccess);

            DSharpReadWriteFlags readWriteFlags = DSharpReadWriteFlags.None;

            if (propertyInfo.CanRead)
            {
                readWriteFlags |= DSharpReadWriteFlags.Read;
            }
            if (propertyInfo.CanWrite)
            {
                readWriteFlags |= DSharpReadWriteFlags.Write;
            }

            stream.Write(readWriteFlags);

            DSharpVirtualMemberFlags virtualFlags = DSharpVirtualMemberFlags.None;

            if (propertyInfo.IsAbstract)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Abstract;
            }
            if (propertyInfo.IsVirtual)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Virtual;
            }
            if (propertyInfo.IsSealed)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Sealed;
            }

            stream.Write(virtualFlags);
            DSharpMemberFormatter.WriteAllTokens(assembly, propertyInfo.ImplementedProperties, stream);
        }
        public static DSharpLazyPropertyInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            return new(assembly, ReadInfo(assembly, stream));
        }

        public static void WriteIndexer(IDSharpAssembly assembly, IDSharpIndexerInfo indexerInfo, Stream stream)
        {
            Write(assembly, indexerInfo, stream);
            DSharpMethodFormatter.WriteCallable(assembly, indexerInfo, stream, writeMemberInfo: false);
        }
        public static DSharpLazyIndexerInfo ReadIndexer(IDSharpAssembly assembly, Stream stream)
        {
            var propertyInfo = ReadInfo(assembly, stream);
            var callableInfo = DSharpMethodFormatter.ReadCallable(assembly, stream, readMemberInfo: false);

            return new(assembly, new(propertyInfo, callableInfo));
        }

        public static DSharpPropertyFormattedInfo ReadInfo(IDSharpAssembly assembly, Stream stream)
        {
            var memberInfo = DSharpMemberFormatter.Read(assembly, stream);
            var propertyTypeToken = DSharpMetadataToken.Read(stream);
            var overridenPropertyToken = DSharpMemberFormatter.ReadNullableToken(stream);
            var getterMethodToken = DSharpMemberFormatter.ReadNullableToken(stream);
            var setterMethodToken = DSharpMemberFormatter.ReadNullableToken(stream);
            var getterAccess = stream.ReadNullable<DSharpAccessModifier>();
            var setterAccess = stream.ReadNullable<DSharpAccessModifier>();
            var readWriteFlags = stream.Read<DSharpReadWriteFlags>();
            var virtualFlags = stream.Read<DSharpVirtualMemberFlags>();
            var implementedPropertyTokens = DSharpMemberFormatter.ReadAllTokens(stream);

            return new(memberInfo,
                       propertyTypeToken,
                       overridenPropertyToken,
                       getterMethodToken,
                       setterMethodToken,
                       getterAccess,
                       setterAccess,
                       readWriteFlags,
                       virtualFlags,
                       implementedPropertyTokens);
        }
        
    }
}
