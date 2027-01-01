using DialogMaker.Core.Scripting;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Runtime;
using DialogMaker.Core.Scripting.Runtime.Executor;
using DialogMaker.ScriptingExample;

Console.Write("Compiling assembly...");

var assembly = Projects.CompileTestProgramAndSave();

Console.RewriteLine($"Assembly loaded: {assembly}");
Console.WriteLine();

IDSharpType entryType;

try
{
    entryType = assembly.GetType("Program");
}
catch (Exception error)
{
    Console.WriteLine($"Unable to find entry type: {error.Message}");
    return;
}

if (entryType == null)
{
    Console.WriteLine("Entry type \"Program\" not found");
    return;
}

IDSharpMethodInfo? entryPoint = entryType.GetMethodOrDefault("Main");

if (entryPoint == null)
{
    Console.WriteLine($"Entry method \"Main\" not found at \"{entryType}\"");
    return;
}

DSharpVm vm = new(assembly)
{
    ThreadsIsBackgroundByDefault = true
};
DSharpThread thread = vm.CreateThread();

Console.WriteLine($"Starting with \"{entryPoint}\": ");
Console.WriteLine();

try
{
    unsafe
    {
        thread.Start(null, entryPoint);
    }

    while (thread.IsExecuting)
    {
        await Task.Delay(50);
    }

    thread.LastException?.Throw();
}
catch (DSharpException exception)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine(exception);
    Console.ResetColor();
}

Console.WriteLine();
Console.WriteLine();
Console.WriteLine("Execution completed...");
