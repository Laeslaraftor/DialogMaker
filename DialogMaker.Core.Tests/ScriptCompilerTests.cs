using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Runtime;
using System.Diagnostics;

namespace DialogMaker.Core.Tests
{
    internal class ScriptCompilerTests
    {
        public const string SimpleScript = "SimpleScriptExample";
        public const string TypeScript = "TypeDetectionScript";
        public const string MathScript = "MathScript";
        public const string OperatorsScript = "OperatorsTest";
        public const string GenericMethodsScript = "GenericMethodsScript";
        public const string InterfacesScript = "InterfacesScript";
        public const string TryCatchFinallyScript = "TryCatchFinallyScript";
        public const string StandardLibraryFolder = @"F:\Projects\DialogMaker\DialogMaker.Core.Scripting\StandardLibrary";
        public const string TestProjectFolder = @"F:\Projects\DialogMaker\DialogMaker.ScriptingExample\DSharpCalculator";

        [Test]
        [TestCase(SimpleScript)]
        [TestCase(TypeScript)]
        [TestCase(MathScript)]
        [TestCase(OperatorsScript)]
        [TestCase(GenericMethodsScript)]
        [TestCase(InterfacesScript)]
        [TestCase(TryCatchFinallyScript)]
        public static void TestSimpleScriptCompiling(string fileName)
        {
            var assembly = CompileScript(fileName);
            PrintAssembly(assembly);
        }
        [Test]
        public static void TestCompilingStandardLibrary()
        {
            var assembly = CompileStandardLibrary();
            PrintAssembly(assembly);
        }
        [Test]
        public static void TestCompilingTestProject()
        {
            var assembly = CompileTestProject();
            PrintAssembly(assembly);
        }
        [Test]
        public static void TestSavingStandardLibrary()
        {
            var assembly = CompileStandardLibrary();
            using MemoryStream stream = new();
            assembly.Save(stream);

            Console.WriteLine($"Assembly size: {stream.Length} bytes, {(float)stream.Length / 1024}kb");
        }
        [Test]
        public static void TestSavingAndRestoringStandardLibrary()
        {
            var assembly = CompileStandardLibrary();
            using MemoryStream stream = new();
            assembly.Save(stream);

            Console.WriteLine($"Assembly size: {stream.Length} bytes, {(float)stream.Length / 1024}kb");

            stream.Position = 0;
            var newAssembly = DSharpAssembly.FromStream(stream);

            Console.WriteLine($"Assembly restored from stream: {newAssembly}");
        }

        [Test]
        public static void TestMathSimplifying()
        {
            var parsedScript = ParseScript(ScriptLexerTests.MathScriptPath, "SimpleScript");
            VariableNode? variableWithInitializer = null;

            foreach (var statement in parsedScript.Statements)
            {
                if (statement is VariableStatementNode variableStatement &&
                    variableStatement.Variable?.Initializer != null)
                {
                    variableWithInitializer = variableStatement.Variable;
                    break;
                }
            }

            if (variableWithInitializer == null)
            {
                Debug.Fail("Variable with initializer not found");
                return;
            }

            Console.WriteLine("Variable:");
            Console.WriteLine(variableWithInitializer.ToString());

            if (variableWithInitializer.Initializer!.TrySimplifyToLiteral(out var result))
            {
                Console.WriteLine($"Result: {result}");
            }
            else
            {
                Debug.Fail($"Failed to simplify expression: {variableWithInitializer.Initializer}");
            }
        }
        [Test]
        public static void TestExpressionTypeDetection()
        {
            var parsedScript = ParseScript(ScriptLexerTests.TypeDetectionScriptPath, "SimpleScript");
            DSharpAssemblyBuilder assembly = new("SimpleScript");
            DSharpCompiler compiler = new(assembly);

            compiler.CompileTrees(parsedScript);

            VariableNode? variableWithInitializer = null;

            foreach (var statement in parsedScript.Statements)
            {
                if (statement is VariableStatementNode variableStatement &&
                    variableStatement.Variable?.Initializer != null)
                {
                    variableWithInitializer = variableStatement.Variable;
                    break;
                }
            }

            if (variableWithInitializer == null)
            {
                Debug.Fail("Variable with initializer not found");
                return;
            }

            Console.WriteLine("Variable:");
            Console.WriteLine(variableWithInitializer.ToString());

            var type = variableWithInitializer.Initializer!.GetExpressionType(assembly);

            Console.WriteLine($"Result: {type}");
        }
        [TestCase("System.Exception")]
        [TestCase("System.Boolean")]
        [TestCase("System.Byte")]
        [TestCase("System.Int32")]
        [TestCase("System.String")]
        [TestCase("System.Native.Pointer<System.Char>")]
        [TestCase("System.Span<System.Char>")]
        [TestCase("System.Native.NativeArray<System.Char>")]
        [TestCase("Internal.System.Runtime.RuntimeTypeInfo")]
        [TestCase("Internal.System.Runtime.ObjectType")]
        [TestCase("Enemy")]
        [TestCase("System.Reflection.MetadataTokenType")]
        public static void TestTypeLayout(string typeName)
        {
            var assembly = CompileStandardLibrary();
            var type = assembly.GetType(typeName);

            var layout = DSharpTypeLayout.Create(type);

            Console.WriteLine($"Type: {type}");
            Console.WriteLine($"Instance size: {layout.InstanceSize}");
            Console.WriteLine($"Static size: {layout.StaticSize}");

            void PrintFields(Dictionary<IDSharpFieldInfo, int> offsets)
            {
                foreach (var info in offsets)
                {
                    Console.WriteLine($"    {info.Key}: {info.Value}");
                }
            }

            Console.WriteLine("Instance field offsets:");
            PrintFields(layout.InstanceFieldOffsets);
            Console.WriteLine("Static field offsets:");
            PrintFields(layout.StaticFieldOffsets);
        }

        public static DSharpAssemblyBuilder CompileScript(string scriptName)
        {
            var scriptPath = string.Format(ScriptLexerTests.ScriptPathTemplate, scriptName);
            var script = File.ReadAllText(scriptPath);

            var parsedScript = DSharpAstParser.ParseScript("SimpleScript", script);
            DSharpAssemblyBuilder assembly = new("SimpleScript");
            DSharpCompiler compiler = new(assembly);

            compiler.CompileTrees(parsedScript);

            return assembly;
        }
        public static DSharpAssemblyBuilder CompileStandardLibrary()
        {
            return CompileProject("StandardLibrary", StandardLibraryFolder);
        }
        public static DSharpAssemblyBuilder CompileTestProject()
        {
            var lib = CompileStandardLibrary();
            return CompileProject("TestProject", TestProjectFolder, lib);
        }

        private static DSharpScript ParseScript(string filePath, string name)
        {
            var script = File.ReadAllText(filePath);
            return DSharpAstParser.ParseScript(name, script);
        }
        private static void PrintAssembly(DSharpAssemblyBuilder assembly)
        {
            Console.WriteLine("Types:");
            int i = 0;

            while (i < assembly.Types.Count)
            {
                var type = assembly.Types[i];
                i++;

                if (type.IsGeneric)
                {
                    continue;
                }

                Console.Write(type.ObjectType.ToString().ToLower() + " ");
                Console.Write(type.FullName);

                if (type.BaseTypes.Count > 0)
                {
                    Console.Write(" : ");
                    bool isFirst = true;

                    foreach (var baseType in type.BaseTypes)
                    {
                        if (!isFirst)
                        {
                            Console.Write(", ");
                        }

                        Console.Write(baseType.FullName);
                        isFirst = false;
                    }
                }

                foreach (var genericType in type.GenericTypes)
                {
                    if (genericType.GenericAttributes == DSharpGenericTypeAttributes.None &&
                        genericType.BaseTypes.Count == 0)
                    {
                        continue;
                    }

                    Console.WriteLine();
                    Console.Write($"    where {genericType.Name} : ");
                    bool isFirstAttribute = true;

                    foreach (var value in DSharpGenericTypeAttributesHelper.Values)
                    {
                        if (genericType.GenericAttributes.HasFlag(value))
                        {
                            if (!isFirstAttribute)
                            {
                                Console.Write(", ");
                            }

                            isFirstAttribute = false;
                            Console.Write(value.ToString());
                        }
                    }
                    if (!isFirstAttribute && genericType.BaseTypes.Count > 0)
                    {
                        Console.Write(", ");
                    }

                    Console.Write(string.Join(", ", genericType.BaseTypes.Select(t => t.FullName)));
                }

                Console.WriteLine();

                if (type.Events.Count > 0)
                {
                    Console.WriteLine("    Events:");

                    foreach (var @event in type.Events)
                    {
                        PrintEvent(@event);
                    }
                }
                if (type.Properties.Count > 0)
                {
                    Console.WriteLine("    Properties:");

                    foreach (var property in type.Properties)
                    {
                        PrintProperty(property);
                    }
                }
                if (type.Indexers.Count > 0)
                {
                    Console.WriteLine("    Indexers:");

                    foreach (var indexer in type.Indexers)
                    {
                        PrintProperty(indexer, indexer.Parameters);
                    }
                }

                List<IDSharpOperatorInfo> operators = [.. type.CastOperators.Union(type.Operators)];

                if (operators.Count > 0)
                {
                    Console.WriteLine("    Operators:");

                    foreach (var @operator in operators)
                    {
                        Console.WriteLine($"        {@operator}");
                    }
                }
                if (type.Fields.Count > 0)
                {
                    Console.WriteLine("    Fields:");

                    foreach (var field in type.Fields)
                    {
                        Console.Write("        ");
                        PrintField(field);
                    }
                }
                if (type.Methods.Count > 0)
                {
                    Console.WriteLine("    Methods:");

                    foreach (var method in type.Methods)
                    {
                        Console.Write("        ");
                        PrintMethod(method);
                    }
                }
                if (type.Constructors.Count > 0)
                {
                    Console.WriteLine("    Constructors:");

                    foreach (var method in type.Constructors)
                    {
                        Console.Write("        ");
                        PrintMethod(method);
                    }
                }
            }

            void PrintType(DSharpTypeToken? token)
            {
                if (token != null)
                {
                    var type = (IDSharpType)assembly.GetType(token);
                    Console.Write($"{type} ");
                }
            }
            void PrintRawValue(DSharpFieldBuilder field)
            {
                if (field.RawValue?.LiteralValue == null)
                {
                    return;
                }

                bool isString = field.RawValue?.LiteralValue?.IsString ?? false;

                Console.Write(" = ");

                if (isString)
                {
                    Console.Write('"');
                }

                Console.Write(field.RawValue?.LiteralValue.ToString());

                if (isString)
                {
                    Console.Write('"');
                }
            }
            void PrintField(DSharpFieldBuilder field)
            {
                PrintType(field.FieldType);
                Console.Write(field.Name);
                PrintRawValue(field);
                Console.WriteLine();
            }
            void PrintEvent(DSharpEventBuilder @event)
            {
                Console.Write("        event ");
                PrintType(@event.EventType);
                Console.Write(@event.Name);

                if (@event.HandlersField != null)
                {
                    Console.Write(" { add; remove; }");
                }

                Console.WriteLine();
            }
            void PrintProperty(DSharpPropertyBuilder property, IEnumerable<DSharpMethodBuilderParameter>? parameters = null)
            {
                Console.Write("        ");
                PrintType(property.PropertyType);
                Console.Write(property.Name);

                if (parameters != null)
                {
                    Console.Write('[');
                    PrintParameters(parameters);
                    Console.Write("]");
                }

                Console.Write(" { ");

                void PrintAccess(DSharpAccessModifier access)
                {
                    if (access == DSharpAccessModifier.Public)
                    {
                        return;
                    }

                    Console.Write(access.ToString().ToLower() + " ");
                }

                if (property.CanRead)
                {
                    PrintAccess(property.GetterAccess.GetValueOrDefault());
                    Console.Write("get;");
                }
                if (property.CanWrite)
                {
                    if (property.CanRead)
                    {
                        Console.Write(" ");
                    }

                    PrintAccess(property.SetterAccess.GetValueOrDefault());
                    Console.Write("set;");
                }

                Console.WriteLine(" }");
            }
            void PrintMethod(DSharpMethodBuilder method)
            {
                Console.WriteLine(method.ToString());
            }
            void PrintParameters(IEnumerable<DSharpMethodBuilderParameter> parameters)
            {
                int parameterIndex = 0;

                foreach (var parameter in parameters)
                {
                    if (parameterIndex > 0)
                    {
                        Console.Write(", ");
                    }

                    Console.Write(parameter);
                    parameterIndex++;
                }
            }

            Console.WriteLine();
            Console.WriteLine("Global functions:");

            foreach (var function in assembly.GlobalFunctions)
            {
                PrintMethod(function);
            }

            Console.WriteLine();
            Console.WriteLine("Global variables:");

            foreach (var variable in assembly.GlobalVariables)
            {
                PrintField(variable);
            }
        }

        private static DSharpAssemblyBuilder CompileProject(string name, string folder, params IDSharpAssembly[] dependencies)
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

            return assembly;
        }
    }
}
