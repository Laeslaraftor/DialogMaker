using DialogMaker.Core.Scripting;
using DialogMaker.Core.Scripting.Runtime;
using DialogMaker.Core.Scripting.Runtime.Executor;
using DialogMaker.ScriptingExample;

Console.WriteLine("Compiling assembly...");

IDSharpAssembly assembly = Projects.CompileStandardLibrary(true);

Console.WriteLine($"Assembly successfully compiled: {assembly}");
Console.WriteLine("Writing assembly to stream...");
using MemoryStream assemblyStream = new();
assembly.Save(assemblyStream);

Console.WriteLine($"Assembly size: {assemblyStream.Length} bytes, {(float)assemblyStream.Length / 1024}kb");
Console.WriteLine("Restoring assembly from stream...");
assemblyStream.Position = 0;
assembly = DSharpAssembly.FromStream(assemblyStream);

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

DSharpVm vm = new(assembly);
DSharpThread thread = vm.CreateThread();
thread.IsBackground = true;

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
