using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.ScriptingExample
{
    public static class Projects
    {
        public const string DSharpProjectPath = @"F:\Projects\DialogMaker\DialogMaker.Core.Scripting\StandardLibrary";
        public const string DSharpTestProgramPath = @"F:\Projects\DialogMaker\DialogMaker.ScriptingExample\DSharpCalculator";

        public static IDSharpAssembly CompileStandardLibraryAndSave(bool optimize = false)
        {
            return CompileProjectAndSave("StandardLibrary", DSharpProjectPath, optimize);
        }
        public static DSharpAssemblyBuilder CompileStandardLibrary(bool optimize = false)
        {
            return CompileProject("StandardLibrary", DSharpProjectPath, optimize);
        }
        public static DSharpAssemblyBuilder CompileTestProgram(bool optimize = false)
        {
            var lib = CompileStandardLibraryAndSave(optimize);
            var project = CompileProject("TestProgram", DSharpTestProgramPath, optimize, lib);

            return project;
        }
        public static IDSharpAssembly CompileTestProgramAndSave(bool optimize = false)
        {
            var lib = CompileStandardLibraryAndSave(optimize);
            var project = CompileProjectAndSave("TestProgram", DSharpTestProgramPath, optimize, lib);

            return project;
        }

        private static IDSharpAssembly CompileProjectAndSave(string name, string folder, bool optimize, params IDSharpAssembly[] dependencies)
        {
            var project = CompileProject(name, folder, optimize, dependencies);
            using MemoryStream stream = new();
            project.Save(stream);

            stream.Position = 0;

            return DSharpAssembly.FromStream(stream);
        }
        private static DSharpAssemblyBuilder CompileProject(string name, string folder, bool optimize, params IDSharpAssembly[] dependencies)
        {
            List<DSharpScript> scripts = [];
            DSharpAssemblyBuilder assembly = new(name);
            assembly.Dependencies.Main.AddRange(dependencies);

            void ReadFiles(string folder)
            {
                foreach (var filePath in Directory.GetFiles(folder))
                {
                    if (!filePath.EndsWith(".cs"))
                    {
                        continue;
                    }

                    try
                    {
                        var parsedScript = DSharpAstParser.ParseScript(filePath);
                        parsedScript.FilePath = filePath;
                        scripts.Add(parsedScript);
                    }
                    catch (Exception error)
                    {
                        throw new InvalidOperationException($"Unable to parse \"{filePath}\"", error);
                    }
                }
                foreach (var innerFolder in Directory.GetDirectories(folder))
                {
                    ReadFiles(innerFolder);
                }
            }

            ReadFiles(folder);

            DSharpCompiler compiler = new(assembly);
            compiler.CompileTrees(scripts);

            if (optimize)
            {
                DSharpBytecodeOptimizer.Optimize(assembly);
            }

            return assembly;
        }
    }
}
