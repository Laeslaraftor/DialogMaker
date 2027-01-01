using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Runtime;
using System.Diagnostics;
using static DialogMaker.Core.Scripting.Compiler.Builders.DSharpBytecodeBuilder;

namespace DialogMaker.Core.Tests
{
    internal class ScriptBytecodeTests
    {
        [Test]
        [TestCase(ScriptCompilerTests.SimpleScript, null, "repeat")]
        [TestCase(ScriptCompilerTests.SimpleScript, null, "sum")]
        [TestCase(ScriptCompilerTests.SimpleScript, null, "getTextColor")]
        [TestCase(ScriptCompilerTests.SimpleScript, null, "getGenericValue")]
        [TestCase(ScriptCompilerTests.SimpleScript, null, "getLines")]
        [TestCase(ScriptCompilerTests.SimpleScript, null, "foreachTest")]
        [TestCase(ScriptCompilerTests.SimpleScript, "System.Threading.Thread", "Increment")]
        [TestCase(ScriptCompilerTests.SimpleScript, "System.Double", "GetSquared")]
        [TestCase(ScriptCompilerTests.SimpleScript, "System.List`1", "Add")]
        [TestCase(ScriptCompilerTests.SimpleScript, "System.List`1", "Remove")]
        [TestCase(ScriptCompilerTests.SimpleScript, "System.List`1", "Expand")]
        [TestCase(ScriptCompilerTests.TypeScript, "System.String", "GetFirstSymbol")]
        [TestCase(ScriptCompilerTests.TypeScript, "Character", "PrintName")]
        [TestCase(ScriptCompilerTests.TypeScript, "Player", "ToString")]
        [TestCase(ScriptCompilerTests.TypeScript, "Player", "SetValues")]
        [TestCase(ScriptCompilerTests.TypeScript, "Player", "GetValues")]
        [TestCase(ScriptCompilerTests.MathScript, null, "globalFunction")]
        [TestCase(ScriptCompilerTests.OperatorsScript, null, "castTypes")]
        [TestCase(ScriptCompilerTests.OperatorsScript, null, "sumTypes")]
        [TestCase(ScriptCompilerTests.OperatorsScript, null, "unaryTest")]
        [TestCase(ScriptCompilerTests.OperatorsScript, null, "customBinaryOperatorWithAssignment")]
        [TestCase(ScriptCompilerTests.GenericMethodsScript, null, "GetHudoeName")]
        [TestCase(ScriptCompilerTests.GenericMethodsScript, "MegaClass", "CreateInstance")]
        [TestCase(ScriptCompilerTests.TryCatchFinallyScript, null, "CatchException")]
        public static void PrintSimpleFunctionBytecode(string scriptName, string? typeName, string functionName)
        {
            var assembly = ScriptCompilerTests.CompileScript(scriptName);
            ReadFunctionOrMethod(assembly, typeName, functionName);
        }
        [TestCase("System.Array`1.Enumerator", "MoveNext")]
        [TestCase("System.Array`1", "<>__InitializeStatics")]
        [TestCase("System.Array<System.Exception>", "<>__InitializeStatics")]
        [TestCase("System.Array<System.String>", "init")]
        [TestCase("System.Array<System.String>.Enumerator", "init")]
        [TestCase("System.Array<System.String>", "get_Item")]
        [TestCase("System.Array<System.String>", "set_Item")]
        [TestCase("System.Array<System.String>", "GetEnumerator")]
        [TestCase("System.Span`1", "get_Length")]
        [TestCase("System.Span`1", "get_Item")]
        [TestCase("System.Span`1", "set_Item")]
        [TestCase("System.Native.Pointer<Internal.System.Runtime.RuntimeTypeInfo>", "get_Item")]
        [TestCase("System.Native.Pointer<Internal.System.Runtime.RuntimeTypeInfo>", "get_IsNull")]
        [TestCase("System.Object", "Equals")]
        [TestCase("System.Object", "ReferenceEquals")]
        [TestCase("System.Byte", "init")]
        [TestCase("System.Int64", "GetHashCode")]
        [TestCase("System.Int32", "TryParse")]
        [TestCase("System.String", "Replace")]
        [TestCase("System.String", "Equals")]
        [TestCase("System.String", "Split")]
        [TestCase("System.String", "IsNullOrEmpty")]
        [TestCase("System.String", "get_Item")]
        [TestCase("System.String", "Trim")]
        [TestCase("System.Enum", "GetValues")]
        [TestCase("System.Type", "get_Name")]
        [TestCase("System.Type", "get_FullName")]
        [TestCase("System.Type", "get_Namespace")]
        [TestCase("System.Type", "get_DeclaringType")]
        [TestCase("System.Type", "GetInterfaces")]
        [TestCase("System.Delegate", "Remove")]
        [TestCase("System.Delegate", "RemoveImpl")]
        [TestCase("System.Action", "Invoke")]
        [TestCase("System.Action`1", "Invoke")]
        [TestCase("System.Func`1", "Invoke")]
        [TestCase("System.Func`2", "Invoke")]
        [TestCase("System.TimeSpan", "get_TotalSeconds")]
        [TestCase("System.TimeSpan", "FromUnits")]
        [TestCase("System.BitConverter", "Int64BitsToDouble")]
        [TestCase("System.Collections.Generic.HashSet`1", "Add")]
        [TestCase("System.Collections.Generic.List`1", "Add")]
        [TestCase("System.Collections.Generic.List`1", "set_Count")]
        [TestCase("System.Collections.Generic.List`1", "get_Capacity")]
        [TestCase("System.Collections.Generic.List<System.Exception>", "ctor")]
        [TestCase("System.Linq.Enumerator", "Union")]
        [TestCase("System.Linq.Enumerator.<>Enumerable_Union_112_34`1", "GetEnumerator")]
        [TestCase("System.Linq.Enumerator.<>Enumerable_Union_112_34`1.<>Enumerator_Union_112_34", "MoveNext")]
        [TestCase("System.Linq.Enumerator.<>Enumerable_Union_208_34`1.<>Enumerator_Union_208_34", "MoveNext")]
        [TestCase("System.Linq.Enumerator.<>Enumerable_Union_208_34<System.String>.<>Enumerator_Union_208_34", "MoveNext")]
        [TestCase("Program", "TestPlayersArray")]
        [TestCase("Program", "TestExceptionHandling")]
        [TestCase("Program", "Main")]
        [TestCase("Program", "MainImpl")]
        [TestCase("Program.<>_Capture67_5", "LocalFunction")]
        [TestCase("Program.<>_Capture67_5", "OtherLocalFunction")]
        [TestCase("Program", "TestArray")]
        [TestCase("Program", "GetSize")]
        [TestCase("Program", "GetGenericObject")]
        [TestCase("Program", "TestOutputs")]
        [TestCase("Program", "TestRandom")]
        [TestCase("Program", "TestNullable")]
        [TestCase("Program", "TestCaptures")]
        [TestCase("Program", "TestReferenceArgs")]
        [TestCase("Program", "TestSwitchStatement")]
        [TestCase("Program", "TestSwitchExpression")]
        [TestCase("Program", "TestIterationMethod")]
        [TestCase("Program", "TestLogicalExpression")]
        [TestCase("Program", "DelegatesTest")]
        [TestCase("Program", "EventsTest")]
        [TestCase("Program", "MethodWithDefaultParametersTest")]
        [TestCase("Program.<>Enumerable_TestIterationMethod_540_37", "GetEnumerator")]
        [TestCase("Program.<>Enumerable_TestIterationMethod_636_37.<>Enumerator_TestIterationMethod_636_37", "MoveNext")]
        [TestCase("Program.<>Enumerable_TestIterationMethod_636_37.<>Enumerator_TestIterationMethod_636_37", "Reset")]
        [TestCase("Program.<>Enumerable_TestIterationMethod_636_37.<>Enumerator_TestIterationMethod_636_37.<>_Capture545_9", "GetRandomNumber")]
        [TestCase("Program.<>_Capture68_5.<>Enumerable_GetValuesWhileNotInRange_150_17.<>Enumerator_GetValuesWhileNotInRange_150_17.<>_Capture154_21", "GetRandomNumber")]
        [TestCase("Program.<>_Capture68_5.<>Enumerable_GetValuesWhileNotInRange_150_17.<>Enumerator_GetValuesWhileNotInRange_150_17", "MoveNext")]
        [TestCase("Program.<>_Capture68_5.<>Enumerable_GetValuesWhileNotInRange_150_17.<>Enumerator_GetValuesWhileNotInRange_150_17", "ctor")]
        [TestCase("Program.<>_Capture68_5.<>Enumerable_GetValuesWhileNotInRange_150_17", "GetEnumerator")]
        [TestCase("Program.<>_Capture68_5.<>Enumerable_GetValuesWhileNotInRange_150_17", "ctor")]
        [TestCase("Program.<>_Capture68_5", "GetValuesWhileNotInRange")]
        [TestCase("Program.<>_Capture337_5", "Increment")]
        [TestCase("Program", "TestPointers")]
        [TestCase("System.Random", "Next")]
        [TestCase("System.Reflection.MetadataTokenType", "ctor")]
        [TestCase("System.Reflection.MetadataTokenType", "init")]
        [TestCase("Internal.System.Runtime.RuntimeHelper", "CreateType")]
        [TestCase("Internal.System.Runtime.CompilerServices", "GetObjectTypeToken")]
        [TestCase("Player.<>_Capture384_5", "PrintName")]
        [TestCase("Player", "PrintMessage")]
        [TestCase("Enemy", "ctor")]
        [TestCase("Enemy", "PrintMessage")]
        [TestCase("Enemy", "Kill")]
        [TestCase("Enemy", "<>Killed_Remove")]
        [TestCase("Enemy", "<>Killed_Add")]
        [TestCase("Enemy.<>_Capture897_9", "PrintMessage")]
        [TestCase("Enemy.<>_Capture897_9.<>Enumerable_GetAllGlinomeses_901_9.<>Enumerator_GetAllGlinomeses_901_9", "MoveNext")]
        [TestCase("ValuePlayer", "PrintMessage")]
        [TestCase("ValuePlayer", "ctor")]
        [TestCase("TestEnumerable", "GetEnumerator")]
        public static void PrintMethodBytecode(string? typeName, string methodName)
        {
            var assembly = ScriptCompilerTests.CompileStandardLibrary();
            ReadFunctionOrMethod(assembly, typeName, methodName);
        }
        [TestCase("System.Array<System.String>", "get_Item")]
        public static void PrintTestProjectMethodBytecode(string? typeName, string methodName)
        {
            var assembly = ScriptCompilerTests.CompileTestProject();
            ReadFunctionOrMethod(assembly, typeName, methodName);
        }
        [TestCase("System.Array`1.Enumerator.MoveNext")]
        public static void TestStackValues(string methodName)
        {
            var assembly = ScriptCompilerTests.CompileStandardLibrary();
            bool isAnyMethodFound = false;

            foreach (var method in GetMethods(assembly, methodName))
            {
                isAnyMethodFound = true;
                TestStackValues(method);
            }

            if (!isAnyMethodFound)
            {
                Debug.Fail($"Invalid method name: \"{methodName}\"");
            }
        }

        #region Поиск методов и чтение кода

        private static void ReadFunctionOrMethod(DSharpAssemblyBuilder assembly, string? typeName, string methodName)
        {
            if (typeName == null)
            {
                ReadFunction(assembly, methodName);
            }
            else
            {
                var type = assembly.GetType(typeName);
                ReadMethod(type, methodName);
            }
        }
        private static void ReadFunction(DSharpAssemblyBuilder assembly, string functionName)
        {
            var function = assembly.GlobalFunctions.FirstOrDefault(f => f.Name == functionName);

            if (function == null)
            {
                Debug.Fail($"Unable to find function \"{functionName}\"");
                return;
            }

            //ReadCode(function);
        }
        private static IEnumerable<DSharpMethodBuilder> GetMethods(DSharpAssemblyBuilder assembly, string fullName)
        {
            string[] parts = fullName.Split('.');
            string methodName = string.Empty;
            DSharpTypeBuilder? typeBuilder = null;

            if (parts.Length == 1)
            {
                var function = assembly.GlobalFunctions.FirstOrDefault(f => f.Name == parts[0]);

                if (function != null)
                {
                    yield return function;
                }

                yield break;
            }
            else if (parts.Length > 1)
            {
                var typeName = fullName.Replace("." + parts[^1], string.Empty);
                var type = assembly.GetType(typeName);

                if (type is DSharpTypeBuilder builder)
                {
                    methodName = parts[^1];
                    typeBuilder = builder;
                }
                else
                {
                    Debug.Fail($"Type \"{type}\" is not builder");
                    yield break;
                }
            }
            else
            {
                Debug.Fail($"Invalid function or method name \"{fullName}\"");
                yield break;
            }

            foreach (var method in typeBuilder.Methods.Union(typeBuilder.Constructors).Where(f => f.Name == methodName))
            {
                yield return method;
            }
        }
        private static void ReadMethod(IDSharpType type, string methodName)
        {
            bool isAnyMethodFound = false;
            Dictionary<IDSharpMethodInfo, string> methodsRawCode = [];
            Dictionary<IDSharpMethodInfo, string> methodsOptimizedCode = [];
            var methods = type.Methods.Union(type.Constructors).Where(f => f.Name == methodName);

            foreach (var method in methods)
            {
                if (method.Bytecode != null)
                {
                    methodsRawCode.Add(method, method.Bytecode.ToString() ?? "Empty bytecode");
                }
            }

            if (type.Assembly is DSharpAssemblyBuilder assemblyBuilder)
            {
                try
                {
                    DSharpBytecodeOptimizer.Optimize(assemblyBuilder);

                    foreach (var method in methods)
                    {
                        if (method.Bytecode != null)
                        {
                            methodsOptimizedCode.Add(method, method.Bytecode.ToString() ?? "Empty bytecode");
                        }
                    }
                }
                catch (Exception error)
                {
                    Console.WriteLine($"Failed to optimize bytecode: {error}");
                    Console.WriteLine();
                }
            }
            else
            {
                Console.WriteLine("Assembly not optimized because it's not a builder");
            }

            foreach (var method in methods)
            {
                isAnyMethodFound = true;

                Console.WriteLine();
                Console.WriteLine($"{method} ({(DSharpMetadataToken)method.MetadataToken})");
                methodsOptimizedCode.TryGetValue(method, out var optimizedCode);

                ReadCode(method, methodsRawCode[method], optimizedCode);
            }

            if (!isAnyMethodFound)
            {
                Debug.Fail($"Unable to find method \"{methodName}\" at \"{type}\"");
            }
        }
        private static void ReadCode(IDSharpMethodInfo method, string rawCode, string? optimizedCode)
        {
            var code = method.Bytecode;

            if (code == null)
            {
                Console.WriteLine($"Bytecode not exists for \"{method}\"");
                return;
            }

            Console.WriteLine("Variables:");

            foreach (var variable in method.Parameters.Union(code.Variables))
            {
                Console.WriteLine(variable.ToString(null));
            }

            Console.WriteLine("Raw bytecode:");
            Console.WriteLine(rawCode);
            Console.WriteLine();

            Console.WriteLine("Optimized:");

            if (optimizedCode != null)
            {
                Console.WriteLine(optimizedCode);
            }
            else
            {
                Console.WriteLine("Failed to optimize bytecode");
            }
        }

        #endregion

        #region Проверка стека

        private static readonly DSharpBytecodeOperation[] _loadInstructions =
        [
            DSharpBytecodeOperation.LoadField,
            DSharpBytecodeOperation.LoadInstanceField,
            DSharpBytecodeOperation.LoadProperty,
            DSharpBytecodeOperation.LoadIndexer,
        ];
        private static readonly DSharpBytecodeOperation[] _callInstructions =
        [
            DSharpBytecodeOperation.Call
        ];
        private static readonly DSharpBytecodeOperation[] _returnInstructions =
        [
            DSharpBytecodeOperation.Add,
            DSharpBytecodeOperation.Subtract,
            DSharpBytecodeOperation.Multiply,
            DSharpBytecodeOperation.Divide,
            DSharpBytecodeOperation.Mod,
            DSharpBytecodeOperation.And,
            DSharpBytecodeOperation.Or,
            DSharpBytecodeOperation.Less,
            DSharpBytecodeOperation.LessOrEqual,
            DSharpBytecodeOperation.Greater,
            DSharpBytecodeOperation.GreaterOrEqual,
            DSharpBytecodeOperation.Equals,
            DSharpBytecodeOperation.NotEquals
        ];

        private static void TestStackValues(DSharpMethodBuilder method)
        {
            Console.WriteLine();
            Console.WriteLine($"{method}: ");

            var code = method.GetBytecodeBuilder();
            List<IDSharpType> elements = [];

            void Add(IDSharpType type)
            {
                elements.Add(type);
                Console.WriteLine($"Добавлен объект \"{type}\". Общее количество: {elements.Count}");
            }
            bool Remove(uint offset, int count)
            {
                if (offset + count > elements.Count)
                {
                    Console.WriteLine($"Невозможно удалить объекты: {count} со смещением {offset}");
                    return false;
                }

                int index = elements.Count - 1 - (int)offset;
                var element = elements[index];
                elements.RemoveAt(index);

                Console.WriteLine($"Тип \"{element}\" удалён со смещением {offset}");

                if (count > 1)
                {
                    return Remove(offset, count - 1);
                }

                return true;
            }

            foreach (var instruction in code.Instructions)
            {
                Console.WriteLine(instruction);

                if (instruction.Operation == DSharpBytecodeOperation.Push &&
                    instruction is LiteralInstruction literal)
                {
                    Add(method.Assembly.GetType(literal.Value.Type));
                }
                else if (instruction.Operation == DSharpBytecodeOperation.Pop)
                {
                    Remove(0, 1);
                }
                else if (instruction.Operation == DSharpBytecodeOperation.PopOffset &&
                         instruction is IndexInstruction popOffsetInstruction)
                {
                    Remove(popOffsetInstruction.Index, 1);
                }
                else if (instruction.Operation == DSharpBytecodeOperation.PopRepeat &&
                         instruction is IndexInstruction popRepeatInstruction)
                {
                    Remove(popRepeatInstruction.Index, 1);
                }
                else if (instruction.Operation == DSharpBytecodeOperation.PopOffsetRepeat &&
                         instruction is OffsetCountInstruction popOffsetRepeatInstruction)
                {
                    Remove(popOffsetRepeatInstruction.Offset, popOffsetRepeatInstruction.Count);
                }
                else if (instruction.Operation == DSharpBytecodeOperation.PopPreviousTwo)
                {
                    Remove(1, 2);
                }
                else if (instruction is SizeInstruction)
                {
                    Add(method.Assembly.Int32Type);
                }
                else if (instruction.Operation == DSharpBytecodeOperation.LoadLocal &&
                         instruction is ParameterInstruction loadLocalInstruction)
                {
                    Add(loadLocalInstruction.Parameter.Type);
                }
                else if (_loadInstructions.Contains(instruction.Operation) &&
                         instruction is TypeInstruction loadInstruction &&
                         loadInstruction.MemberInfo.TryGetReturnType(out var loadReturnType))
                {
                    Add(loadReturnType);
                }
                else if (_callInstructions.Contains(instruction.Operation) &&
                         instruction is TypeInstruction callInstruction &&
                         callInstruction.MemberInfo.TryGetReturnType(out var callReturnType))
                {
                    Add(callReturnType);
                }
                else if (instruction.Operation == DSharpBytecodeOperation.LoadInstance)
                {
                    Add(method.DeclaringType!);
                }
                else if (_returnInstructions.Contains(instruction.Operation))
                {
                    Add(elements[^1]);
                }
            }
        }

        #endregion
    }
}
