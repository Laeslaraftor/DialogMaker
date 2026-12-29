using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpMethodFormatter
    {
        public static void WriteCallable(IDSharpAssembly assembly, IDSharpCallableMember callable, Stream stream, bool writeMemberInfo = true)
        {
            if (writeMemberInfo)
            {
                DSharpMemberFormatter.Write(assembly, callable, stream);
            }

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
        public static DSharpCallableMemberFormattedInfo ReadCallable(IDSharpAssembly assembly, Stream stream, bool readMemberInfo = true)
        {
            var memberInfo = readMemberInfo ? DSharpMemberFormatter.Read(assembly, stream) : default;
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
            WriteCallable(assembly, methodInfo, stream);
            stream.Write(methodInfo.MethodType);

            DSharpVirtualMemberFlags virtualFlags = DSharpVirtualMemberFlags.None;

            if (methodInfo.IsAbstract)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Abstract;
            }
            else if (methodInfo.IsVirtual)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Virtual;
            }
            if (methodInfo.IsSealed)
            {
                virtualFlags |= DSharpVirtualMemberFlags.Sealed;
            }

            stream.Write(virtualFlags);
            stream.Write(methodInfo.IsExtern);
            DSharpMemberFormatter.WriteAllTokens(assembly, methodInfo.ImplementedMethods, stream);
            var bytecode = methodInfo.Bytecode;

            stream.Write(bytecode != null);

            if (bytecode != null)
            {
                using MemoryStream bytecodeStream = new();

                bytecode.Write(bytecodeStream);
                stream.Write((int)bytecodeStream.Length);

                bytecodeStream.Position = 0;
                bytecodeStream.CopyTo(stream);
            }
        }
        public static DSharpLazyMethodInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            var callableInfo = ReadCallable(assembly, stream);
            var methodType = stream.Read<DSharpMethodType>();
            var virtualFlags = stream.Read<DSharpVirtualMemberFlags>();
            var isExtern = stream.Read<bool>();
            var implementedMethodTokens = DSharpMemberFormatter.ReadAllTokens(stream);
            byte[]? bytecode = null;

            if (stream.Read<bool>())
            {
                int bytecodeSize = stream.Read<int>();

                if (bytecodeSize > 0)
                {
                    bytecode = new byte[bytecodeSize];
                    int bytesRead = stream.Read(bytecode, 0, bytecodeSize);

                    if (bytesRead != bytecodeSize)
                    {
                        throw new InvalidDataException($"Unable to read bytecode with size \"{bytecodeSize}\", bytes read: {bytesRead}");
                    }
                }
                else
                {
                    bytecode = [];
                }
            }

            DSharpMethodFormattedInfo info = new(callableInfo, methodType, virtualFlags, isExtern, implementedMethodTokens, bytecode);

            return new(assembly, info);
        }
    }
}
