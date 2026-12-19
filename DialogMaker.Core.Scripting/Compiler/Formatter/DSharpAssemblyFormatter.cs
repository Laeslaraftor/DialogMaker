using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpAssemblyFormatter
    {
        public static void Write(IDSharpAssembly assembly, Stream stream)
        {
            List<IDSharpAssembly> secondaryDependencies = [];

            stream.Write(assembly.Dependencies.Count);
            
            foreach (var dependency in assembly.Dependencies)
            {
                stream.WriteString(dependency.Name);
                secondaryDependencies.AddRange(dependency.GetAllDependencies());
            }

            stream.Write(secondaryDependencies.Count);

            foreach (var secondaryDependency in secondaryDependencies)
            {
                stream.WriteString(secondaryDependency.Name);
            }

            using MemoryStream membersStream = new();
            int membersCount = 0;

            foreach (var members in assembly.MembersInfoProvider.Members.Values)
            {
                membersCount += members.Count;
                int i = 0;
                
                while (i < members.Count)
                {
                    DSharpMemberFormatter.WriteAuto(assembly, members[i], membersStream);
                    i++;
                }
            }

            stream.Write(assembly.MemberReferences.Count);

            foreach (var reference in assembly.MemberReferences)
            {
                reference.Write(stream);
            }

            stream.Write(membersCount);
            membersStream.Position = 0;
            membersStream.CopyTo(stream);
        }
    }
}
