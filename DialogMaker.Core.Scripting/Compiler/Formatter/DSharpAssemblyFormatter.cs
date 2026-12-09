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

            stream.Write(assembly.Types.Count);

            foreach (var type in assembly.Types)
            {
                DSharpTypeFormatter.Write(assembly, type, stream);
            }

            stream.Write(assembly.MemberReferences.Count);

            foreach (var reference in assembly.MemberReferences)
            {
                reference.Write(stream);
            }
        }
    }
}
