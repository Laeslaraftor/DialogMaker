using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpAssemblyFormattedInfo(string Name, 
                                                       DSharpAssemblyVersion Version, 
                                                       DSharpAssemblyHeader[] Dependencies,
                                                       DSharpAssemblyHeader[] SecondaryDependencies);
}
