using DialogMaker.Core.Scripting.Runtime;
using DialogMaker.Core.Scripting.Runtime.Executor;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpAssemblyFormatter
    {
        /// <summary>
        /// D# assembly magic
        /// </summary>
        public const string Magic = "dsa";


        public static void WriteHeader(IDSharpAssemblyDescription assembly, Stream stream)
        {
            stream.WriteString(assembly.Name);
            stream.Write(assembly.Version);
        }
        public static void Write(IDSharpAssembly assembly, Stream stream)
        {
            for (int i = 0; i < Magic.Length; i++)
            {
                stream.Write(Magic[i]);
            }

            WriteHeader(assembly, stream);

            stream.Write(assembly.Dependencies.Main.Count);
            
            foreach (var dependency in assembly.Dependencies.Main)
            {
                WriteHeader(dependency, stream);
            }

            stream.Write(assembly.Dependencies.Secondary.Count);

            foreach (var secondaryDependency in assembly.Dependencies.Secondary)
            {
                WriteHeader(secondaryDependency, stream);
            }

            Dictionary<DSharpMetadataTokenType, FormattedMembers> membersInfo = [];

            foreach (var info in assembly.MembersInfoProvider.Members)
            {
                MemoryStream membersStream = new();
                int i = 0;
                
                while (i < info.Value.Count)
                {
                    DSharpMemberFormatter.WriteAuto(assembly, info.Value[i], membersStream);
                    i++;
                }

                membersInfo.Add(info.Key, new(i, membersStream));
            }

            stream.Write(assembly.MemberReferences.Count);

            foreach (var reference in assembly.MemberReferences)
            {
                reference.Write(assembly, stream);
            }

            stream.Write(membersInfo.Count);

            foreach (var info in membersInfo)
            {
                var membersStream = info.Value.Stream;
                membersStream.Position = 0;

                stream.Write(info.Key);
                stream.Write(info.Value.Count);
                membersStream.CopyTo(stream);
                membersStream.Dispose();
            }

            var genericMembers = assembly.MembersInfoProvider.GenericMemberReferences;

            stream.Write(genericMembers.Count);

            foreach (var info in genericMembers)
            {
                stream.Write(info.Key);
                stream.Write(info.Value.Count);

                foreach (var reference in info.Value)
                {
                    reference.Write(assembly, stream);
                }
            }
        }

        public static DSharpAssemblyHeader ReadHeader(Stream stream, bool readMagic = false)
        {
            if (readMagic && !IsValidMagic(stream))
            {
                throw new ArgumentException("Invalid magic value", nameof(stream));
            }

            var name = stream.ReadString();
            var version = stream.Read<DSharpAssemblyVersion>();

            return new(name, version);
        }
        public static IDSharpAssembly Read(DSharpAssemblyLoadContext context, Stream stream)
        {
            if (!IsValidMagic(stream))
            {
                throw new ArgumentException("Invalid magic value", nameof(stream));
            }

            static T[] ReadArray<T>(Stream stream)
            {
                var count = stream.Read<int>();
                return count > 0 ? new T[count] : [];
            }
            static DSharpAssemblyHeader[] ReadAllDependencies(Stream stream)
            {
                var result = ReadArray<DSharpAssemblyHeader>(stream);

                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = ReadHeader(stream);
                }

                return result;
            }

            var name = stream.ReadString();
            var version = stream.Read<DSharpAssemblyVersion>();
            var dependencies = ReadAllDependencies(stream);
            var secondaryDependencies = ReadAllDependencies(stream);

            DSharpAssemblyFormattedInfo formattedInfo = new(name, version, dependencies, secondaryDependencies);
            var assembly = DSharpAssembly.Create(context, formattedInfo, out var assemblyData);
            var memberReferences = ReadArray<IDSharpMemberReference>(stream);

            for (int i = 0; i < memberReferences.Length; i++)
            {
                memberReferences[i] = DSharpReferenceFormatter.Read(assembly, stream);
            }

            assemblyData.Members = ReadMetadataDictionary(assembly, stream, static (a, s) => DSharpMemberFormatter.ReadAuto(a, s));
            assemblyData.GenericMemberReferences = ReadMetadataDictionary(assembly, stream, static (a, s) => (IDSharpMemberReference)DSharpReferenceFormatter.Read(a, s));
            assemblyData.MemberReferences = new ArrayReadOnlyList<IDSharpMemberReference>(memberReferences);

            return assembly;
        }

        private unsafe static bool IsValidMagic(Stream stream)
        {
            int byteBufferSize = Magic.Length;
            char* magicByteBuffer = stackalloc char[byteBufferSize];
            Span<byte> magicByteBufferSpan = new(magicByteBuffer, byteBufferSize * sizeof(char));

            var bytesRead = stream.Read(magicByteBufferSpan);

            if (bytesRead != magicByteBufferSpan.Length)
            {
                return false;
            }

            fixed (char* magicPointer = Magic)
            {
                return RuntimeExtensions.Equals(magicByteBuffer, magicPointer, magicByteBufferSpan.Length);
            }
        }
        private static ReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<T>> ReadMetadataDictionary<T>(IDSharpAssembly assembly, Stream stream, Func<IDSharpAssembly, Stream, T> reader)
        {
            List<T>?[] memberLists = new List<T>[DSharpMetadataTokenTypeHelper.Values.Length];
            var memberKeysCount = stream.Read<int>();

            for (int i = 0; i < memberKeysCount; i++)
            {
                var tokenType = stream.Read<DSharpMetadataTokenType>();
                var membersCount = stream.Read<int>();

                if (0 >= memberKeysCount)
                {
                    continue;
                }

                var membersList = memberLists[(int)tokenType];

                if (membersList == null)
                {
                    membersList = [with(memberKeysCount)];
                    memberLists[(int)tokenType] = membersList;
                }

                for (int m = 0; m < membersCount; m++)
                {
                    var item = reader(assembly, stream);
                    membersList.Add(item);
                }
            }

            Dictionary<DSharpMetadataTokenType, IReadOnlyList<T>> items = [];

            for (int i = 0; i < memberLists.Length; i++)
            {
                var list = memberLists[i];

                if (list != null)
                {
                    items.Add((DSharpMetadataTokenType)i, new ReadOnlyCollection<T>(list));
                }
            }

            return new(items);
        }

        #region Structs

        private record struct FormattedMembers(int Count, MemoryStream Stream);

        #endregion
    }
}
