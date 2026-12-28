using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpAssemblyFormattedInfo(string Name, 
                                                       DSharpAssemblyVersion Version, 
                                                       DSharpDependencyAssemblyInfo[] Dependencies,
                                                       DSharpDependencyAssemblyInfo[] SecondaryDependencies);
}
