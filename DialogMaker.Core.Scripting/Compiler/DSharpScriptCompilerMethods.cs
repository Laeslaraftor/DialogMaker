using DialogMaker.Core.Scripting.Compiler.Analyzers;
using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Lexer;
using DialogMaker.Core.Scripting.Compiler.Scopes;
using DialogMaker.Core.Scripting.Runtime;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Compiler
{
    public partial class DSharpScriptCompiler
    {
        #region Methods

        private DSharpMethodCompileSettings CreateSettings()
        {
            return new()
            {
                LocalVariables = [],
                UsingVariables = [],
                AlwaysReturnMethods = [],
                BannedExpressions = [],
                LastMethodCallingInfo = []
            };
        }
        private DSharpCompilerContext CreateContext(IDSharpMemberInfo member)
        {
            DSharpCompilerContext context = new(Context)
            {
                CurrentMember = member
            };
            context.Scope = GetScope(member);

            if (member is DSharpMethodBuilder method)
            {
                var code = method.GetBytecodeBuilder();
                context.TypeResolver = code.ExpressionTypeResolver;
                context.MemberResolver = code.ExpressionMemberResolver;
            }

            return context;
        }

        private void CompileMethod(DSharpMethodBuilder method, InvokableNode invokableNode, DSharpMethodCompileSettings settings = default, DSharpCompilerContext? context = null)
        {
            if (invokableNode.Body == null)
            {
                if (method.IsExtern || method.IsAbstract || method.DeclaringType?.ObjectType == DSharpObjectType.Interface)
                {
                    return;
                }

                throw new ArgumentException($"Invokable node must contains body: {invokableNode}", nameof(invokableNode));
            }

            CompileMethod(method, invokableNode.Body, settings, context);
        }
        private void CompileMethod(DSharpMethodBuilder method, BlockStatementNode body, DSharpMethodCompileSettings settings = default, DSharpCompilerContext? context = null)
        {
            if (method.HasParams)
            {
                var lastParameter = method.Parameters[^1];

                if (lastParameter.Type == null)
                {
                    throw new DSharpCompilerException($"Parameter with \"params\" should have array or span type at \"{method}\"", _createdMethods[method]);
                }

                var parameterType = (IDSharpType)Assembly.GetType(lastParameter.Type);

                if (parameterType.GenericTemplate != Assembly.ArrayBaseType.Type &&
                    parameterType.GenericTemplate != Assembly.SpanTypeInfo.Type)
                {
                    throw new DSharpCompilerException($"Parameter with \"params\" should have array or span type at \"{method}\"", _createdMethods[method]);
                }
            }

            DSharpIterationMethodInfo? iterationMethodInfo = null;
            var originalMethod = method;

            if (body.Contains<YieldStatementNode>(skipMethodsAndDelegates: true))
            {
                DSharpCompilerMethodScope.CaptureInfo? closure;

                if (context?.Scope == null ||
                    !context.Value.Scope.TryGetClosure(out closure) ||
                    closure.Type != method.DeclaringType)
                {
                    closure = null;
                }

                iterationMethodInfo = DSharpIterationMethodInfo.Create(method, (AstNode?)_createdMethods.GetValueOrDefault(method) ?? body, closure);
                method = iterationMethodInfo.MoveNextMethod;
            }

            var code = method.GetBytecodeBuilder();
            settings.LocalVariables ??= [];
            settings.UsingVariables ??= [];
            settings.AlwaysReturnMethods ??= [];
            settings.BannedExpressions ??= [];
            settings.LastMethodCallingInfo ??= [];
            settings.IterationMethodInfo = iterationMethodInfo;
            var scope = GetScope(method);

            DSharpCompilerContext contextValue;
            bool rootContext = true;

            if (context == null)
            {
                contextValue = new(Context)
                {
                    CurrentMember = method,
                    TypeResolver = code.ExpressionTypeResolver,
                    MemberResolver = code.ExpressionMemberResolver,
                };

                if (settings.IdentifiersAsField != null)
                {
                    contextValue.MemberResolver = (context, obj) =>
                    {
                        string? name = null;

                        if (obj is string str)
                        {
                            name = str;
                        }
                        else if (obj is IdentifierExpressionNode node)
                        {
                            name = node.Name;
                        }

                        if (name == FieldKeyword)
                        {
                            if (settings.IdentifiersAsField.TryGetValue(FieldKeyword, out var field))
                            {
                                return field;
                            }
                            else if (settings.PropertyFieldProvider != null)
                            {
                                return settings.PropertyFieldProvider();
                            }
                        }

                        return code.ExpressionMemberResolver(context, obj);
                    };
                }

                contextValue.Scope = scope;
            }
            else
            {
                rootContext = false;
                contextValue = context.Value;

                if (contextValue.Scope != null)
                {
                    scope = (DSharpCompilerMethodScope)GetScope(method, contextValue.Scope);
                    contextValue.Scope = scope;
                }
            }

            scope.IterationMethodInfo = iterationMethodInfo;
            contextValue.OriginalMethod = originalMethod;

            if (DSharpCaptureInfo.TryFind(body, out var captureInfo))
            {
                contextValue.CaptureInfo = captureInfo;
            }

            if (method.MethodType == DSharpMethodType.Constructor &&
                _createdConstructors.TryGetValue(method, out var node))
            {
                CompileConstructor(method, node, code, ref settings, contextValue);
            }

            CompileStatement(method, body, 0, code, ref settings, contextValue, rootContext);

            if (iterationMethodInfo != null)
            {
                code.InstructionsAddMode = DSharpBytecodeInstructionAddMode.IndexWithCounting;
                code.InstructionsInsertIndex = 0;

                code.LoadInstance();
                code.LoadPropertyOrField(iterationMethodInfo.InstructionField);
                code.Push(-1);
                code.Equals();
                var skipReturning = code.JumpIfFalse();
                code.Push(false);
                code.Return();
                skipReturning.ReferencedInstruction = code.PopRepeat(2);
                code.Push(0);
                code.Equals();
                var skipJumpingToNextInstruction = code.JumpIfTrue();
                code.PopRepeat(2);
                code.JumpIndexed();
                skipJumpingToNextInstruction.ReferencedInstruction = code.PopRepeat(4);

                var resetCode = iterationMethodInfo.ResetMethod.GetBytecodeBuilder();

                if (iterationMethodInfo.VariableFields.Count > 0)
                {
                    code.LoadInstance();
                    code.Push(null);

                    foreach (var variableField in iterationMethodInfo.VariableFields.Values)
                    {
                        code.StorePropertyOrField(variableField);
                    }
                }

                code.InstructionsAddMode = DSharpBytecodeInstructionAddMode.End;
                code.InstructionsInsertIndex = -1;

                AddIterationBreaking(code, iterationMethodInfo);
                return;
            }

            bool alwaysReturns = settings.AlwaysReturn(method);

            if (method.ReturnType != null &&
                !alwaysReturns)
            {
                throw new ArgumentException($"Not all path returns value in \"{method}\": {body}");
            }
            if (alwaysReturns &&
                body.Token.Type == DSharpTokenType.Lambda &&
                code.Instructions.Count > 0 &&
                code.Instructions[^1].Operation != DSharpBytecodeOperation.Return)
            {
                code.Return();
            }
        }
        private DSharpPresetValue? CompileParameterDefaultValue(IDSharpMemberInfo currentMember, DSharpMethodBuilderParameter parameter)
        {
            var expression = parameter.DefaultValueExpression;

            if (expression == null)
            {
                return null;
            }
            if (parameter.Type == null)
            {
                throw new DSharpCompilerException("Parameter requires type", expression);
            }

            var parameterType = (IDSharpType)Assembly.GetType(parameter.Type);

            return CompilePresetValue(currentMember, expression, parameterType);
        }
        private DSharpPresetValue CompilePresetValue(IDSharpMemberInfo currentMember, ExpressionNode valueExpression, IDSharpType requiredType)
        {
            if (valueExpression.IsNullExpression())
            {
                return DSharpPresetValue.Create(DSharpLiteralValue.Null);
            }

            if (valueExpression.TrySimplifyToLiteral(out var literal))
            {
                if (!literal.TryCastTo(requiredType, out var castedLiteral))
                {
                    var literalType = Assembly.GetType(literal.Type);
                    throw new DSharpCompilerException($"\"{literalType}\" can not be casted to \"{requiredType}\"", valueExpression);
                }

                return DSharpPresetValue.Create(castedLiteral);
            }

            var context = CreateContext(currentMember);

            if (valueExpression is TypeOfExpressionNode typeofExpression)
            {
                if (typeofExpression.Value == null)
                {
                    throw new DSharpCompilerException("Invalid \"typeof\" expression", typeofExpression);
                }
                if (!Assembly.TypeType.IsAssignableTo(requiredType))
                {
                    throw new DSharpCompilerException($"\"{Assembly.TypeType}\" can not be assigned to \"{requiredType}\"", valueExpression);
                }

                var type = context.ResolveType(typeofExpression.Value);

                return DSharpPresetValue.Create((IDSharpType)Assembly.GetType(type));
            }
            else if (valueExpression is NameOfExpressionNode nameofExpression)
            {
                var value = nameofExpression.GetValue(currentMember, context);

                if (!Assembly.StringType.IsAssignableTo(requiredType))
                {
                    throw new DSharpCompilerException($"\"{Assembly.TypeType}\" can not be assigned to \"{requiredType}\"", valueExpression);
                }

                return DSharpPresetValue.Create(value);
            }
            if (!context.TryResolveMember(valueExpression, requiredType, out var searchResult))
            {
                throw new DSharpCompilerException("Unable to resolve member", valueExpression);
            }
            if (searchResult.ParameterInfo != null || !searchResult.MemberInfo.IsStatic)
            {
                throw new DSharpCompilerException("Default value can contains only static members or type", valueExpression);
            }
            if (!searchResult.IsMethodAsDelegate &&
                searchResult.MemberInfo is IDSharpCallableMember callableMember &&
                callableMember.Parameters.Count > 0)
            {
                throw new DSharpCompilerException("Calling available only for method without parameters", valueExpression);
            }
            if (!searchResult.MemberInfo.TryGetReturnType(out var returnType))
            {
                throw new DSharpCompilerException("Unable to get expression return type", valueExpression);
            }
            if (!returnType.IsAssignableTo(requiredType))
            {
                throw new DSharpCompilerException($"\"{Assembly.TypeType}\" can not be assigned to \"{requiredType}\"", valueExpression);
            }
            if (searchResult.MethodCallingInfo != null)
            {
                return DSharpPresetValue.Create(searchResult.MethodCallingInfo);
            }
            if (searchResult.MemberInfo is IDSharpFieldInfo fieldMember &&
                fieldMember.DeclaringType?.ObjectType == DSharpObjectType.Enum)
            {
                return DSharpPresetValue.Create(fieldMember);
            }

            return DSharpPresetValue.Create(searchResult.MemberInfo, searchResult.IsMethodAsDelegate);
        }

        private void CompileConstructor(DSharpMethodBuilder method, ConstructorNode node, DSharpBytecodeBuilder code, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default)
        {
            if (node.Type == DSharpConstructorType.Default)
            {
                return;
            }
            if (node.Type == DSharpConstructorType.BaseInvocation)
            {
                var baseType = (method.DeclaringType?.BaseTypes.FirstOrDefault(t => t.ObjectType == DSharpObjectType.Class))
                    ?? throw new InvalidOperationException($"Unable to invoke constructor in base class because current type not inherit any types: {node}");
                context = new(context, baseType);
            }

            var constructor = context.FindConstructor(node.ExtraInvokeParameters);

            if (constructor == null)
            {
                return;
            }

            code.LoadInstance();

            foreach (var parameter in node.ExtraInvokeParameters)
            {
                CompileValueExpression(method, parameter, ref settings, null, context);
            }

            DSharpMethodCallingType callingType = DSharpMethodCallingType.Virtual;

            if (node.Type == DSharpConstructorType.BaseInvocation)
            {
                callingType = DSharpMethodCallingType.Default;
            }

            code.Call(constructor, callingType);
            code.Pop();
        }

        /// <summary>
        /// Compile fields initializer. 
        /// It creates initializer method that sets values to fields with initializers.
        /// If no one field or property contains initializer it skip type
        /// </summary>
        /// <param name="type">Type to create initializer</param>
        private void CompileFieldsInitializer(DSharpTypeBuilder type)
        {
            Dictionary<DSharpMemberInfoBuilder, ExpressionNode> initializers = [];
            Dictionary<DSharpMemberInfoBuilder, ExpressionNode> staticInitializers = [];

            void AddMember(DSharpMemberInfoBuilder member, ExpressionNode initializer)
            {
                if (member.IsStatic)
                {
                    staticInitializers.Add(member, initializer);
                    return;
                }

                initializers.Add(member, initializer);
            }

            foreach (var field in type.Fields)
            {
                if (_createdFields.TryGetValue(field, out var node) &&
                    node.Initializer != null)
                {
                    AddMember(field, node.Initializer);
                }
            }
            foreach (var property in type.Properties)
            {
                if (_createdProperties.TryGetValue(property, out var node) &&
                    node.Initializer != null)
                {
                    if (property.Setter == null)
                    {
                        if (!_propertyFields.TryGetValue(property, out var valueField))
                        {
                            throw new InvalidOperationException($"Unable to initialize \"{property}\" property without setter and custom getter: {node}");
                        }

                        AddMember(valueField, node.Initializer);
                        continue;
                    }

                    AddMember(property, node.Initializer);
                }
            }

            void CreateInitializers(Dictionary<DSharpMemberInfoBuilder, ExpressionNode> initializers, bool isStatic)
            {
                DSharpMethodBuilder? initializer = (isStatic ? type.StaticInitializer : type.Initializer)
                    ?? throw new InvalidOperationException($"Unable to compile fields initializer because it not exists in \"{type}\"");
                var code = initializer.GetBytecodeBuilder();
                DSharpMethodCompileSettings settings = new()
                {
                    LocalVariables = [],
                    AlwaysReturnMethods = [],
                    BannedExpressions = []
                };
                DSharpCompilerContext context = new(Context, type)
                {
                    TypeResolver = code.ExpressionTypeResolver,
                    MemberResolver = code.ExpressionMemberResolver,
                };
                context = new(context, initializer);

                foreach (var info in initializers)
                {
                    if (!info.Key.TryGetReturnType(out var returnType))
                    {
                        throw new DSharpCompilerException($"Failed to compile initializer for \"{info.Key}\"", info.Value);
                    }
                    if (!isStatic)
                    {
                        code.LoadInstance();
                    }

                    CompileExpressionValueWithRequestedType(initializer, returnType, code, info.Value, ref settings, null, context);

                    code.StorePropertyOrField(info.Key);

                    if (isStatic)
                    {
                        code.Pop();
                    }
                    else
                    {
                        code.PopRepeat(2);
                    }
                }
            }

            if (initializers.Count != 0)
            {
                CreateInitializers(initializers, false);
            }
            if (staticInitializers.Count != 0)
            {
                CreateInitializers(staticInitializers, true);
            }
        }

        private Dictionary<DSharpMethodBuilder, BlockStatementNode>? CompileLocalFunctions(DSharpMethodBuilder method, DSharpCompilerMethodScope scope, BlockStatementNode body, DSharpMethodCompileSettings settings, DSharpCompilerContext context, out bool hasDelegates)
        {
            Dictionary<string, InvokableNode>? localFunctions = null;
            List<DelegateExpressionNode> delegates = [];

            bool ShouldSkipNode(AstNode node)
            {
                var parent = node.Parent;

                while (parent != null)
                {
                    if (parent is BlockStatementNode)
                    {
                        if (parent == body)
                        {
                            break;
                        }
                        else
                        {
                            return true;
                        }
                    }

                    parent = parent.Parent;
                }

                return false;
            }

            body.ForEachStatement<InvokableStatementNode>(invokable =>
            {
                if (ShouldSkipNode(invokable))
                {
                    return StatementsEnumerationAction.SkipCurrent;
                }
                if (invokable.Invokable == null)
                {
                    throw new DSharpCompilerException("Invokable statement should contain invokable node", invokable);
                }
                if (invokable.Invokable.Identifier == null)
                {
                    throw new DSharpCompilerException("Invokable node should contain identifier", invokable.Invokable);
                }
                if (invokable.Invokable.Body == null)
                {
                    throw new DSharpCompilerException("Invokable node should contain body", invokable.Invokable);
                }

                localFunctions ??= [];
                var functionName = invokable.Invokable.Identifier.Name;

                if (scope.TryGetLocalFunction(functionName, out _, out _) ||
                    !localFunctions.TryAdd(functionName, invokable.Invokable))
                {
                    throw new DSharpCompilerException($"Local function \"{functionName}\" with same name already exist in current context", invokable);
                }

                return StatementsEnumerationAction.SkipCurrent;
            });
            hasDelegates = body.Contains(skipMethodsAndDelegates: true, buffer: delegates);

            if (localFunctions == null && delegates.Count == 0)
            {
                return null;
            }

            Func<string, AstNode, DSharpMethodBuilder> methodFabric;
            DSharpCompilerMethodScope.CaptureInfo? captureInfo = null;

            DSharpCompilerMethodScope.CaptureInfo GetOrCreateCapture(DSharpCaptureInfo.Capture? capture = null)
            {
                if (captureInfo == null)
                {
                    capture ??= new(body);
                    captureInfo = scope.GetOrCreateCapture(capture, settings.IterationMethodInfo != null);
                }

                return captureInfo;
            }

            if (context.CaptureInfo != null &&
                context.CaptureInfo.TryFindCaptureForScope(body, out var capture))
            {
                captureInfo = GetOrCreateCapture(capture);

                methodFabric = (name, node) =>
                {
                    if (node is DelegateExpressionNode)
                    {
                        name = $"<>{name}_{node.Line}_{node.Column}";
                    }
                    else if (captureInfo.Type.Methods.Any(m => m.Name == name))
                    {
                        throw new DSharpCompilerException($"Local function \"{name}\" with same name already exists in current context", node);
                    }

                    var localFunctionAsMethod = captureInfo.Type.CreateMethod(name);
                    localFunctionAsMethod.Access = DSharpAccessModifier.Public;

                    return localFunctionAsMethod;
                };
            }
            else
            {
                methodFabric = (name, node) =>
                {
                    DSharpMethodBuilder localFunction;
                    var newName = $"<>_{method.Name}_{name}_{node.Line}_{node.Column}";

                    if (method.DeclaringType != null)
                    {
                        if (method.DeclaringType is not DSharpTypeBuilder builder)
                        {
                            throw new DSharpCompilerException($"Unable to create local function \"{name}\" in \"{method}\" because method contained not in builder", node);
                        }

                        localFunction = builder.CreateMethod(newName);
                    }
                    else
                    {
                        localFunction = Assembly.CreateGlobalFunction(newName);
                    }

                    localFunction.Access = DSharpAccessModifier.Private;
                    localFunction.IsStatic = true;

                    return localFunction;
                };
            }

            Dictionary<DSharpMethodBuilder, BlockStatementNode> methods = [];

            if (localFunctions != null)
            {
                foreach (var info in localFunctions)
                {
                    var localFunction = methodFabric(info.Key, info.Value);
                    localFunction.IsAutoGenerated = true;

                    ResolveParameters(localFunction, info.Value.Parameters, localFunction.Parameters, context);

                    if (info.Value is MethodNode methodNode &&
                        methodNode.ReturnType != null && methodNode.ReturnType.Token.Type != DSharpTokenType.Void)
                    {
                        try
                        {
                            if (context.TryResolveType(methodNode.ReturnType, out var type))
                            {
                                localFunction.ReturnType = type;
                            }
                        }
                        catch (Exception error)
                        {
                            throw new DSharpCompilerException($"Unable to resolve return type for local function \"{info.Key}\" at \"{method}\"", info.Value, error);
                        }

                        if (localFunction.ReturnType == null)
                        {
                            throw new DSharpCompilerException($"Unable to resolve return type for local function \"{info.Key}\" at \"{method}\"", info.Value);
                        }
                    }

                    scope.LocalFunctions.Add(info.Key, localFunction);

                    if (info.Value.Body == null)
                    {
                        throw new DSharpCompilerException($"Local function \"{info.Key}\" at \"{method}\" should contains body", info.Value);
                    }

                    methods.Add(localFunction, info.Value.Body);
                }
            }
            if (delegates.Count > 0)
            {
                var closure = GetOrCreateCapture();

                foreach (var delegateExpression in delegates)
                {
                    var delegateMethod = methodFabric("Anonymous", delegateExpression);
                    delegateMethod.IsAutoGenerated = true;
                    closure.Delegates.Add(delegateExpression, delegateMethod);
                }
            }

            if (captureInfo != null)
            {
                foreach (var parameter in method.Parameters)
                {
                    if (_createdParameters.TryGetValue(parameter, out var parameterNode))
                    {
                        foreach (var variable in captureInfo.Capture.Variables.Values)
                        {
                            if (variable.Declaration.Node == parameterNode)
                            {
                                if (parameter.Mode == DSharpMethodParameterMode.Ref ||
                                    parameter.Mode == DSharpMethodParameterMode.Out)
                                {
                                    throw new DSharpCompilerException($"{parameter.Mode} parameters can not be captured, pass it in parameters.", variable.References);
                                }

                                var field = captureInfo.Type.Fields.First(f => f.Name == variable.Name);
                                field.FieldType = parameter.Type;
                                captureInfo.CapturedParameters.Add(parameter, field);
                                break;
                            }
                        }
                    }
                }
            }

            return methods;
        }

        #endregion

        #region Statements

        private void CompileStatement(DSharpMethodBuilder method, BlockStatementNode blockStatement, int depth, DSharpBytecodeBuilder code, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default, bool forceSetMethodRootScope = true)
        {
            void Compile(BlockStatementNode body, DSharpCompilerMethodScope scope, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
            {
                foreach (var statement in blockStatement.Statements)
                {
                    var innerScope = CompileStatement(method, statement, blockStatement, depth, code, ref settings, context);

                    if (innerScope != null)
                    {
                        var scopedContext = context;
                        scopedContext.SelfScopedBy = innerScope;

                        CompileScope(method, innerScope, code, (body, scope, ref settings, context) =>
                        {
                            CompileStatement(method, statement, blockStatement, depth, code, ref settings, context);
                        }, ref settings, scopedContext);
                    }

                    if (settings.SetupNextContextAsInsideTryBlockWithFinally)
                    {
                        settings.SetupNextContextAsInsideTryBlockWithFinally = false;
                        context.HasFinally = true;
                    }
                }
            }

            if (context.SelfScopedBy == blockStatement)
            {
                context.SelfScopedBy = null;

                if (context.Scope is not DSharpCompilerMethodScope currentMethodScope)
                {
                    currentMethodScope = new(method, context.Scope);
                }

                Compile(blockStatement, currentMethodScope, ref settings, context);

                return;
            }

            DSharpCompilerMethodScope scope;

            if (context.Scope?.Parent == null || (depth == 0 && forceSetMethodRootScope))
            {
                scope = GetScope(method);
            }
            else
            {
                scope = new DSharpCompilerMethodScope(method, context.Scope);
            }

            CompileScope(method, blockStatement, code, scope, Compile, ref settings, context);

            if (depth != 0 || method.ReturnType == null)
            {
                return;
            }

            Dictionary<ExpressionNode, IDSharpType> returnTypes = [];
            var methodReturnType = (IDSharpType)Assembly.GetType(method.ReturnType);

            if (!blockStatement.AllPathReturns(Assembly, returnTypes, methodReturnType, context))
            {
                return;
            }

            foreach (var info in returnTypes)
            {
                if (!info.Value.IsAssignableTo(methodReturnType))
                {
                    throw new DSharpCompilerException($"Returning value must be with the same type with current method or function. Type that returns: {info.Value}, but required: {methodReturnType}.{Environment.NewLine}", info.Key);
                }
            }

            settings.AddReturnMethod(method);
        }
        private BlockStatementNode? CompileStatement(DSharpMethodBuilder method, StatementNode statement, StatementNode? parentStatement, int depth, DSharpBytecodeBuilder code, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default)
        {
            if (statement is BlockStatementNode blockStatement)
            {
                CompileStatement(method, blockStatement, depth + 1, code, ref settings, context);
            }
            else if (statement is VariableStatementNode variableStatement)
            {
                if (variableStatement.Variable == null)
                {
                    throw new ArgumentException($"Invalid statement: {variableStatement}");
                }

                CompileVariable(method, variableStatement.Variable, ref settings, context);
            }
            else if (statement is UsingVariableStatementNode usingStatement)
            {
                if (usingStatement.Variable == null)
                {
                    throw new InvalidOperationException($"Using statement should contains variable: {statement}");
                }
                if (usingStatement.Body != null && context.SelfScopedBy != usingStatement.Body)
                {
                    return usingStatement.Body;
                }

                DSharpBytecodeBuilder.ReferenceInstruction? catchReference = null;
                DSharpBytecodeBuilder.ReferenceInstruction? finallyReference = null;

                if (usingStatement.Body != null)
                {
                    code.StartTrying();
                    catchReference = code.RegisterTypedCatch(Assembly.ExceptionType);
                    finallyReference = code.RegisterFinally();
                }

                var variable = CompileVariable(method, usingStatement.Variable, ref settings, context);
                IDSharpType variableType;
                IDSharpMethodInfo disposeMethod;

                if (variable.FieldVariable != null)
                {
                    if (settings.IterationMethodInfo == null)
                    {
                        throw new DSharpCompilerException($"Using variable \"{usingStatement.Variable.Name}\" created as field, but it should be creates as local variable", usingStatement.Variable);
                    }
                    if (variable.FieldVariable.FieldType == null)
                    {
                        throw new DSharpCompilerException($"Using variable \"{usingStatement.Variable.Name}\" created as field not contains type", usingStatement.Variable);
                    }

                    variableType = (IDSharpType)Assembly.GetType(variable.FieldVariable.FieldType);
                }
                else if (variable.ParameterVariable != null)
                {
                    variableType = variable.ParameterVariable.Type;
                }
                else
                {
                    throw new DSharpCompilerException($"Using variable \"{usingStatement.Variable.Name}\" not created", usingStatement.Variable);
                }

                try
                {
                    disposeMethod = DSharpIDisposableType.GetDisposeMethod(variableType);
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException($"Unable to find dispose method at {variableType}", error);
                }

                if (usingStatement.Body == null)
                {
                    if (variable.ParameterVariable != null)
                    {
                        settings.UsingVariables?.Add(variable.ParameterVariable, disposeMethod);
                    }
                    else if (variable.FieldVariable != null && settings.IterationMethodInfo != null)
                    {
                        var disposeMethodImplementation = settings.IterationMethodInfo.MakeDisposable();
                        var disposeMethodCode = disposeMethodImplementation.GetBytecodeBuilder();
                        code.LoadInstance();
                        code.LoadPropertyOrField(variable.FieldVariable);
                        code.Call(disposeMethod);
                    }

                    return null;
                }

                context.HasFinally = true;
                CompileStatement(method, usingStatement.Body, depth + 1, code, ref settings, context);
                code.Finally();
                var skipCatchInstruction = code.Jump();
                catchReference?.ReferencedInstruction = code.Finally();
                code.Throw();

                if (variable.ParameterVariable != null)
                {
                    finallyReference?.ReferencedInstruction = code.LoadLocal(variable.ParameterVariable);
                }
                else if (variable.FieldVariable != null)
                {
                    code.LoadInstance();
                    code.LoadPropertyOrField(variable.FieldVariable);
                    code.PopOffset(1);
                }

                code.Push(null);
                code.Equals();
                var skipCallingInstruction = code.JumpIfTrue();
                code.PopRepeat(2);
                code.Call(disposeMethod);
                code.Pop();
                code.SkipNext();
                skipCallingInstruction.ReferencedInstruction = code.PopRepeat(3);
                code.Return();
                skipCatchInstruction.ReferencedInstruction = code.Empty();
            }
            else if (statement is ExpressionStatementNode expressionStatement)
            {
                var expression = expressionStatement.Expression
                    ?? throw new DSharpCompilerException("Invalid statement", statement);

                settings.LastOperationIsReturnsValue = false;
                IDSharpMemberInfo? expressionMember;

                try
                {
                    expressionMember = CompileExpression(method, expression, ref settings, null, context);
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException("Failed to compile expression statement", expression, error);
                }

                if (parentStatement?.Token.Type != DSharpTokenType.Lambda &&
                    expression is not AssignmentExpressionNode &&
                    expression is not IncrementExpressionNode &&
                    expression is not DecrementExpressionNode)
                {
                    try
                    {
                        var expressionType = expression.GetExpressionType(Assembly, context);

                        if (expressionType != null &&
                            (expressionType is IDSharpType || expressionType.TryGetReturnType(out _)))
                        {
                            code.Pop();
                        }
                    }
                    catch
                    {
                    }
                }
            }
            else if (statement is IfStatementNode ifStatement)
            {
                var boolType = Assembly.BoolType;
                DSharpBytecodeBuilder.ReferenceInstruction? jumpOperation = null;
                List<DSharpBytecodeBuilder.ReferenceInstruction> skipOperations = [];

                void Compile(ref DSharpMethodCompileSettings settings, ExpressionNode? condition, BlockStatementNode statements, bool addSkipNext)
                {
                    jumpOperation?.ReferencedInstruction = code.Empty();

                    if (condition != null)
                    {
                        CompileExpressionValueWithRequestedType(method, boolType, code, condition, ref settings, null, context);
                        var skipSkipping = code.JumpIfTrue();
                        code.Pop();
                        jumpOperation = code.Jump();
                        skipSkipping.ReferencedInstruction = code.Pop();
                    }
                    else
                    {
                        jumpOperation = null;
                    }

                    if (ifStatement.ThenBranch == null)
                    {
                        throw new ArgumentException($"If statement should contains then branch: {statement}", nameof(statement));
                    }

                    CompileStatement(method, statements, depth + 1, code, ref settings, context);

                    if (addSkipNext)
                    {
                        var skipOperation = code.Jump();
                        skipOperations.Add(skipOperation);
                    }
                    else if (condition != null)
                    {
                        jumpOperation?.ReferencedInstruction = code.Empty();
                    }
                }
                void AddSkipOperations()
                {
                    if (skipOperations.Count > 0)
                    {
                        var endOperation = code.Empty();

                        foreach (var operation in skipOperations)
                        {
                            operation.ReferencedInstruction = endOperation;
                        }
                    }
                }

                while (true)
                {
                    if (ifStatement.Condition == null)
                    {
                        throw new ArgumentException($"If statement should contains condition: {statement}", nameof(statement));
                    }
                    if (ifStatement.ThenBranch == null)
                    {
                        throw new ArgumentException($"If statement should contains then branch: {statement}", nameof(statement));
                    }

                    Compile(ref settings, ifStatement.Condition, ifStatement.ThenBranch, ifStatement.ElseBranch != null);

                    if (ifStatement.ElseBranch is IfStatementNode elseStatement)
                    {
                        ifStatement = elseStatement;
                        continue;
                    }
                    else if (ifStatement.ElseBranch is BlockStatementNode elseBlock)
                    {
                        Compile(ref settings, null, elseBlock, false);
                    }
                    else if (ifStatement.ElseBranch != null)
                    {
                        throw new InvalidOperationException($"Invalid else branch: {ifStatement.ElseBranch}");
                    }

                    break;
                }

                AddSkipOperations();
            }
            else if (statement is WhileStatementNode whileStatement)
            {
                if (whileStatement.Condition == null)
                {
                    throw new ArgumentException($"While statement should contains condition: {statement}", nameof(statement));
                }
                if (context.SelfScopedBy != whileStatement.Body &&
                    whileStatement.Body is BlockStatementNode blockBody)
                {
                    return blockBody;
                }

                DSharpBytecodeBuilder.ReferenceInstruction? skipCondition = null;

                if (whileStatement.FirstDo)
                {
                    skipCondition = code.Jump();
                }

                var expressionStartOperation = code.Empty(true);
                DSharpBytecodeBuilder.ReferenceInstruction? skipLoop;

                if (whileStatement.Condition.TrySimplifyToLiteral(out var literal) &&
                    literal.IsBool)
                {
                    if (literal.AsBool())
                    {
                        skipLoop = null;
                    }
                    else
                    {
                        // skip compiling loop that never will be executed

                        if (skipCondition != null)
                        {
                            code.Instructions.Remove(skipCondition);
                        }

                        return null;
                    }
                }
                else
                {
                    CompileExpressionValueWithRequestedType(method, Assembly.BoolType, code, whileStatement.Condition, ref settings, null, context);
                    skipLoop = code.JumpIfFalse();
                    code.Pop();
                }

                int startOperationIndex = code.Instructions.IndexOf(expressionStartOperation);

                if (startOperationIndex + 1 < code.Instructions.Count)
                {
                    code.Instructions.Remove(expressionStartOperation);
                    expressionStartOperation = code.Instructions[startOperationIndex];
                }

                context.CurrentLoopStartInstruction = expressionStartOperation;

                context.CurrentLoopEndInstruction = skipLoop != null ? code.SkipNext() : code.Empty(true);
                code.Instructions.Remove(context.CurrentLoopEndInstruction);
                skipCondition?.ReferencedInstruction = code.Empty();

                if (whileStatement.Body != null)
                {
                    CompileStatement(method, whileStatement.Body, whileStatement, depth + 1, code, ref settings, context);
                }

                code.Jump(expressionStartOperation);
                code.Instructions.Add(context.CurrentLoopEndInstruction);
                skipLoop?.ReferencedInstruction = code.Pop();
            }
            else if (statement is ForStatementNode forStatement)
            {
                if (forStatement.Condition == null)
                {
                    throw new ArgumentException($"For statement should contains condition: {statement}", nameof(statement));
                }
                if (forStatement.Body == null)
                {
                    throw new ArgumentException($"For statement should contains body: {statement}", nameof(statement));
                }
                if (context.SelfScopedBy != forStatement.Body &&
                    forStatement.Body is BlockStatementNode blockBody)
                {
                    return blockBody;
                }

                context.Scope = new DSharpCompilerMethodScope(method, context.Scope);

                if (forStatement.Initializer != null)
                {
                    CompileStatement(method, forStatement.Initializer, forStatement, depth + 1, code, ref settings, context);
                }

                var conditionType = forStatement.Condition.GetRealExpressionType(Assembly, context);

                if (!conditionType.IsAssignableTo(Assembly.BoolType))
                {
                    throw new ArgumentException($"Condition should return boolean value, but returns \"{conditionType}\": {statement}", nameof(statement));
                }

                int startExpressionIndex = code.Instructions.Count;
                CompileExpressionValueWithRequestedType(method, Assembly.BoolType, code, forStatement.Condition, ref settings, null, context);
                var skipOperation = code.JumpIfFalse();
                code.Pop();

                var startExpressionOperation = code.Instructions[startExpressionIndex];
                var startIncrementOperation = code.Empty(true);

                code.Instructions.Remove(startIncrementOperation);

                context.CurrentLoopStartInstruction = startIncrementOperation;
                context.CurrentLoopEndInstruction = code.SkipNext();
                code.Instructions.Remove(context.CurrentLoopEndInstruction);

                CompileStatement(method, forStatement.Body, forStatement, depth + 1, code, ref settings, context);

                code.Instructions.Add(startIncrementOperation);

                if (forStatement.Increment != null)
                {
                    CompileExpression(method, forStatement.Increment, ref settings, null, context);
                }

                code.Jump(startExpressionOperation);
                code.Instructions.Add(context.CurrentLoopEndInstruction);
                skipOperation.ReferencedInstruction = code.Pop();
            }
            else if (statement is ForeachStatementNode foreachStatement)
            {
                if (foreachStatement.Variable == null ||
                    foreachStatement.EnumeratorExpression == null ||
                    foreachStatement.Body == null)
                {
                    throw new DSharpCompilerException($"Incomplete foreach statement", statement);
                }
                if (context.SelfScopedBy != foreachStatement.Body)
                {
                    return foreachStatement.Body;
                }

                DSharpCompilerMethodScope scope = new(method, context.Scope);
                context.Scope = scope;
                var expressionReturnType = foreachStatement.EnumeratorExpression.GetRealExpressionType(Assembly, context);
                DSharpIEnumeratorType enumerator;

                if (expressionReturnType.IsAssignableTo(Assembly.IEnumeratorTypeInfo.Type))
                {
                    CompileExpressionValueWithRequestedType(method, Assembly.IEnumeratorTypeInfo.Type, code, foreachStatement.EnumeratorExpression, ref settings, null, context);
                    enumerator = DSharpIEnumeratorType.Create(expressionReturnType);
                }
                else
                {
                    CompileValueExpression(method, foreachStatement.EnumeratorExpression, ref settings, null, context);

                    var returnTypeMethods = expressionReturnType.GetAllMembers(m => m is IDSharpMethodInfo &&
                                                                                    m.Access == DSharpAccessModifier.Public)
                                                                .Cast<IDSharpMethodInfo>();
                    var getEnumeratorMethod = returnTypeMethods.FirstOrDefault(m => m.Name == "GetEnumerator" &&
                                                                                    m.ReturnType != null &&
                                                                                    m.ReturnType.IsAssignableTo(Assembly.IEnumeratorTypeInfo.Type))
                        ?? throw new DSharpCompilerException($"Unable to find public GetEnumerator method with \"{Assembly.IEnumeratorTypeInfo}\" as return value in expression of foreach statement", statement); ;

                    enumerator = DSharpIEnumeratorType.Create(getEnumeratorMethod.ReturnType!);

                    code.Call(getEnumeratorMethod);
                    code.PopOffset(1);
                }

                var variableNode = foreachStatement.Variable;
                Action storeToVariable;
                var variable = CompileVariable(method, foreachStatement.Variable, enumerator.CurrentProperty.PropertyType, ref settings, context);

                if (!enumerator.CurrentProperty.PropertyType.IsAssignableTo(variable.Type))
                {
                    throw new DSharpCompilerException($"Can not assign enumeration value to variable in foreach statement", ((AstNode?)variableNode.Type) ?? variableNode);
                }
                if (variable.ParameterVariable != null)
                {
                    storeToVariable = () => code.StoreLocal(variable.ParameterVariable);
                }
                else if (variable.FieldVariable != null)
                {
                    storeToVariable = () =>
                    {
                        if (variable.CaptureInfo != null)
                        {
                            CaptureAction(method, code, variable.CaptureInfo.Scope, variableNode, () =>
                            {
                                code.StackMove(0, 1);
                                code.StorePropertyOrField(variable.FieldVariable);
                            });
                        }
                        else
                        {
                            code.LoadInstance();
                            code.StackMove(0, 1);
                            code.StorePropertyOrField(variable.FieldVariable);
                        }
                    };
                }
                else
                {
                    throw new DSharpCompilerException("Invalid variable was created", variableNode);
                }

                var enumeratorVariable = CompileVariable(method, enumerator.Type, $"<>enumerator_{statement.Line}_{statement.Column}", statement, null, ref settings, context);
                IDSharpMethodInfo disposeMethod = Assembly.IDisposableTypeInfo.DisposeMethod;

                CompileStore(code, enumeratorVariable, foreachStatement, context);

                CompileTryFinally(method, code, (code, ref settings, context) =>
                {
                    code.Call(enumerator.ResetMethod);
                    var skipLoad = code.Jump();
                    var moveNextOperation = code.Empty();
                    CompileLoad(code, enumeratorVariable, foreachStatement, context);
                    skipLoad.ReferencedInstruction = code.Empty();
                    code.Call(enumerator.MoveNextMethod);
                    var skipIteration = code.JumpIfFalse();
                    code.Pop();
                    code.LoadPropertyOrField(enumerator.CurrentProperty);
                    storeToVariable();
                    code.PopRepeat(2);

                    context.CurrentLoopStartInstruction = moveNextOperation;
                    context.CurrentLoopEndInstruction = code.Empty(true);

                    code.Instructions.Remove(context.CurrentLoopEndInstruction);
                    CompileStatement(method, foreachStatement.Body, depth + 1, code, ref settings, context);

                    code.Jump(moveNextOperation);

                    skipIteration.ReferencedInstruction = code.PopRepeat(2);
                    code.Instructions.Add(context.CurrentLoopEndInstruction);
                },
                (code, ref settings, context) =>
                {
                    CompileLoad(code, enumeratorVariable, foreachStatement, context);
                    code.As(Assembly.IDisposableType);
                    code.Push(null);
                    code.Equals();
                    var skipDisposing = code.JumpIfTrue();
                    code.PopRepeat(2);
                    code.CallAuto(disposeMethod);
                    code.PopRepeat(2);
                    code.SkipNext();
                    skipDisposing.ReferencedInstruction = code.PopRepeat(4);
                    code.Push(null);
                    CompileStore(code, enumeratorVariable, foreachStatement, context);
                    code.Pop();
                }, foreachStatement, ref settings, context);
            }
            else if (statement is ContinueStatementNode continueStatement)
            {
                if (context.CurrentLoopStartInstruction == null)
                {
                    throw new ArgumentException($"Continue statement is unavailable in current context: {statement}", nameof(statement));
                }

                code.Jump(context.CurrentLoopStartInstruction);
            }
            else if (statement is BreakStatementNode breakStatement)
            {
                if (context.CurrentLoopEndInstruction == null)
                {
                    throw new ArgumentException($"Break statement is unavailable in current context: {statement}", nameof(statement));
                }

                code.Jump(context.CurrentLoopEndInstruction);
            }
            else if (statement is ReturnStatementNode returnStatement)
            {
                if (settings.IterationMethodInfo != null)
                {
                    throw new DSharpCompilerException("Values should return through yield in iteration methods", statement);
                }
                if (context.NowInFinallyBlock)
                {
                    throw new DSharpCompilerException("Returning is unavailable in finally block", statement);
                }
                if (context.HasFinally)
                {
                    code.Finally();
                }

                IDSharpType? methodReturnType = null;

                if (method.ReturnType != null)
                {
                    methodReturnType = Assembly.GetType(method.ReturnType) as IDSharpType;
                }
                if (returnStatement.Value != null)
                {
                    if (methodReturnType == null)
                    {
                        throw new DSharpCompilerException("Can not return value because method is not returning values", statement);
                    }

                    IDSharpType? expressionType = null;
                    bool isNullValue = false;

                    if (returnStatement.Value.IsNullExpression())
                    {
                        isNullValue = true;
                    }
                    else
                    {
                        var originalTypeResolver = context.TypeResolver;
                        context.TypeResolver = obj =>
                        {
                            if (obj == returnStatement.Value &&
                                obj is NewExpressionNode newExpression &&
                                newExpression.Type == null)
                            {
                                return Assembly.GetTypeOrDefault(method.ReturnType) as IDSharpType;
                            }

                            return originalTypeResolver?.Invoke(obj);
                        };

                        try
                        {
                            expressionType = returnStatement.Value.GetRealExpressionType(Assembly, context, methodReturnType);
                        }
                        catch (Exception exception)
                        {
                            throw new DSharpCompilerException("Unable to get return statement type", statement, exception);
                        }

                        context.TypeResolver = originalTypeResolver;
                    }

                    if (!isNullValue && expressionType?.IsAssignableTo(methodReturnType) != true)
                    {
                        throw new DSharpCompilerException($"Returning value must be with the same type with current method or function \"{method}\". Type that returns \"{expressionType}\", but required \"{methodReturnType}\".{Environment.NewLine}Expression", statement);
                    }

                    var originalResolver = context.TypeResolver;

                    context.TypeResolver = obj =>
                    {
                        if (obj == null && method.ReturnType != null)
                        {
                            return Assembly.GetType(method.ReturnType) as IDSharpType;
                        }

                        return originalResolver?.Invoke(obj!);
                    };

                    CompileValueExpression(method, returnStatement.Value, ref settings, null, context);
                }
                else if (method.ReturnType != null)
                {
                    throw new DSharpCompilerException("Return statement should returns some value in method that returning value", statement);
                }
                if (depth == 0)
                {
                    settings.AddReturnMethod(method);
                }

                code.Return();
            }
            else if (statement is TryStatementNode tryStatement)
            {
                if (tryStatement.TryBlock == null)
                {
                    throw new DSharpCompilerException("Try block should contains body", statement);
                }
                if (tryStatement.CatchBlocks.Count == 0 && tryStatement.FinallyBlock == null)
                {
                    throw new DSharpCompilerException("Try block should have at least 1 catch or finally block", statement);
                }
                if (tryStatement.TryBlock.Statements.Count == 0)
                {
                    return null;
                }

                Dictionary<IDSharpType, CatchBlockInfo>? typedCatchBlocks = null;
                TryStatementNode.CatchBlock? catchBlock = null;
                var savedContext = context;
                BytecodeBuilderHandler? finallyHandler = null;
                List<IDSharpType?>? catchTypes = null;

                foreach (var block in tryStatement.CatchBlocks)
                {
                    catchTypes ??= [];

                    if (block.ExceptionVariable == null)
                    {
                        if (catchBlock != null)
                        {
                            throw new DSharpCompilerException("Try-catch-finally statement can contains only one catch block without exception filtering", block);
                        }

                        catchTypes.Add(null);
                        catchBlock = block;
                        continue;
                    }
                    if (block.ExceptionVariable.Type == null)
                    {
                        throw new DSharpCompilerException("Required exception type for filtering", block.ExceptionVariable);
                    }

                    typedCatchBlocks ??= [];
                    DSharpCompilerMethodScope scope = new(method, context.Scope);
                    var catchContext = context;
                    catchContext.Scope = scope;
                    context = catchContext;
                    var variableType = block.ExceptionVariable.Type.Resolve(Assembly, context);

                    if (typedCatchBlocks.ContainsKey(variableType))
                    {
                        throw new DSharpCompilerException($"Exception with same type \"{variableType}\" already catching", block.ExceptionVariable);
                    }
                    if (!variableType.IsAssignableTo(Assembly.ExceptionType))
                    {
                        throw new DSharpCompilerException($"Handling type should be inherited from \"{Assembly.ExceptionType}\"", block.ExceptionVariable);
                    }

                    typedCatchBlocks.Add(variableType, new(block, variableType, scope));
                    catchTypes.Add(variableType);
                    context = savedContext;
                }

                if (tryStatement.FinallyBlock != null)
                {
                    finallyHandler = (code, ref settings, context) =>
                    {
                        context.Scope = new DSharpCompilerMethodScope(code.Method, context.Scope);
                        CompileStatement(code.Method, tryStatement.FinallyBlock, depth + 1, code, ref settings, context);
                    };
                }

                CompileTryCatchFinally(method, code, (code, ref settings, context) =>
                {
                    context.Scope = new DSharpCompilerMethodScope(code.Method, context.Scope);
                    CompileStatement(code.Method, tryStatement.TryBlock, depth + 1, code, ref settings, context);
                }, (type, code, ref settings, context) =>
                {
                    if (type == null)
                    {
                        if (catchBlock?.Statements == null)
                        {
                            throw new DSharpCompilerException("Catch block body not found", statement);
                        }

                        context.Scope = new DSharpCompilerMethodScope(code.Method, context.Scope);
                        CompileStatement(code.Method, catchBlock.Statements, depth + 1, code, ref settings, context);
                        return;
                    }
                    if (typedCatchBlocks == null ||
                        !typedCatchBlocks.TryGetValue(type, out var blockInfo))
                    {
                        throw new DSharpCompilerException($"Catch block for type \"{type}\" information not found", statement);
                    }
                    if (blockInfo.Block.Statements == null)
                    {
                        return;
                    }

                    CompileScope(method, blockInfo.Block.Statements, code, blockInfo.Scope, (body, scope, ref settings, context) =>
                    {
                        var variable = CompileVariable(method, blockInfo.Block.ExceptionVariable!, ref settings, context);

                        if (variable.FieldVariable != null)
                        {
                            CaptureAction(method, code, blockInfo.Scope, statement, () =>
                            {
                                code.StorePropertyOrField(variable.FieldVariable);
                            });
                        }
                        else if (variable.ParameterVariable != null)
                        {
                            code.StoreLocal(variable.ParameterVariable);
                        }
                        else
                        {
                            throw new DSharpCompilerException($"Variable for storing exception instance \"{type}\" not found", blockInfo.Block);
                        }

                        context.SelfScopedBy = body;
                        CompileStatement(code.Method, body, depth + 1, code, ref settings, context);
                    }, ref settings, context);

                }, finallyHandler, statement, ref settings, savedContext, catchTypes);
            }
            else if (statement is LockStatementNode lockStatement)
            {
                if (lockStatement.ValueExpression == null)
                {
                    throw new DSharpCompilerException("Lock statement should contains locking value expression", statement);
                }
                if (lockStatement.Body == null)
                {
                    throw new DSharpCompilerException("Lock statement should contains body", statement);
                }

                var valueExpression = lockStatement.ValueExpression;
                IDSharpType valueType = valueExpression.GetRealExpressionType(Assembly, context);

                if (valueType.IsValueType())
                {
                    throw new DSharpCompilerException("Only reference types can be locked", valueExpression);
                }

                CompileValueExpression(method, valueExpression, ref settings, null, context);

                var valueVariable = CompileVariable(method, valueType, $"<>_lockValue_{valueExpression.Line}_{valueExpression.Column}", valueExpression, null, ref settings, context);

                CompileTryFinally(method, code, (code, ref settings, context) =>
                {
                    CompileStore(code, valueVariable, valueExpression, context);
                    code.Lock();
                    code.Pop();
                    CompileStatement(method, lockStatement.Body, depth + 1, code, ref settings, context);
                }, (code, ref settings, context) =>
                {
                    CompileLoad(code, valueVariable, valueExpression, context);
                    code.Unlock();
                    code.Pop();
                }, statement, ref settings, context);
            }
            else if (statement is UnsafeStatementNode unsafeStatement)
            {
                if (unsafeStatement.Body == null)
                {
                    throw new DSharpCompilerException("Unsafe statement should contains body", statement);
                }

                context.IsUnsafe = true;

                CompileStatement(method, unsafeStatement.Body, depth + 1, code, ref settings, context);
            }
            else if (statement is SwitchStatementNode switchStatement)
            {
                if (switchStatement.ValueExpression == null)
                {
                    throw new DSharpCompilerException("Switch should contains value expression", statement);
                }

                CompileSwitch(method, code, switchStatement.ValueExpression, switchStatement.Cases, statement, ref settings, context);
            }
            else if (statement is YieldStatementNode yieldStatement)
            {
                if (settings.IterationMethodInfo == null)
                {
                    throw new DSharpCompilerException("Yield available only in iteration methods", statement);
                }
                if (context.NowInFinallyBlock)
                {
                    throw new DSharpCompilerException("Yield not available in finally blocks", statement);
                }

                var iterationInfo = settings.IterationMethodInfo;

                if (yieldStatement.Statement is ReturnStatementNode yieldReturnStatement)
                {
                    if (yieldReturnStatement.Value == null)
                    {
                        throw new DSharpCompilerException("Return value was required", yieldReturnStatement);
                    }

                    var expressionType = yieldReturnStatement.Value.GetRealExpressionType(Assembly, context, iterationInfo.EnumeratingType);
                    code.LoadInstance();
                    CompileExpressionValueWithRequestedType(method, iterationInfo.EnumeratingType, code, yieldReturnStatement.Value, ref settings, null, context);
                    code.StorePropertyOrField(iterationInfo.ValueField);
                    code.Pop();
                    code.LoadCurrentInstructionIndex();
                    code.Push(7); // 1
                    code.Add(); // 2
                    code.PopPreviousTwo(); // 3
                    code.StorePropertyOrField(iterationInfo.InstructionField); // 4
                    code.Push(true); // 5
                    code.Return(); // 6
                    // 7 - next instruction
                    context.TryCatchFinallyRegistrationGenerator?.Invoke(context);
                }
                else if (yieldStatement.Statement is BreakStatementNode)
                {
                    AddIterationBreaking(code, iterationInfo);
                }
                else
                {
                    throw new DSharpCompilerException("Yield statement should be returning or breaking", statement);
                }
            }
            else if (statement is not InvokableStatementNode)
            {
                throw new DSharpCompilerException($"Invalid statement in current context ({statement.GetType().Name})", statement);
            }

            return null;
        }

        #endregion

        #region Delegates

        private delegate T? AssignSettingRefHandler<T>(ref DSharpMethodCompileSettings settings);
        private delegate void BytecodeBuilderHandler(DSharpBytecodeBuilder code, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context);
        private delegate void TypedBytecodeBuilderHandler(IDSharpType? type, DSharpBytecodeBuilder code, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context);
        private delegate void InstructionHandler<T>(T instruction)
            where T : DSharpBytecodeBuilder.Instruction;
        private delegate void EndPointSkipInstructionHandler<T>(T instruction, bool instanceLoaded)
            where T : DSharpBytecodeBuilder.Instruction;
        private delegate void ScopeHandler(BlockStatementNode body, DSharpCompilerMethodScope scope, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context);

        #endregion

        #region Expressions

        private IDSharpMemberInfo? CompileExpression(DSharpMethodBuilder method, ExpressionNode expression, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            var code = method.GetBytecodeBuilder();

            if (expression is AssignmentExpressionNode assignExpression)
            {
                if (assignExpression.Left == null || assignExpression.Right == null)
                {
                    throw new ArgumentException($"Incomplete expression: {expression}", nameof(expression));
                }

                bool forcePointerWriting = false;
                ExpressionNode? currentLeftExpression = assignExpression.Left;
                bool forceCompileLeftExpression = false;

                void CompileRight(IDSharpType type, ref DSharpMethodCompileSettings settings)
                {
                    if (forcePointerWriting)
                    {
                        type = type.GenericParameters[0];
                    }

                    CompileExpressionValueWithRequestedType(method, type, code, assignExpression.Right!, ref settings, null, context);
                }
                DSharpBinaryOperator GetBinaryOperator()
                {
                    return assignExpression.Operator switch
                    {
                        DSharpAssignmentOperator.PlusAssign => DSharpBinaryOperator.Plus,
                        DSharpAssignmentOperator.MinusAssign => DSharpBinaryOperator.Minus,
                        DSharpAssignmentOperator.MultiplyAssign => DSharpBinaryOperator.Multiply,
                        DSharpAssignmentOperator.DivideAssign => DSharpBinaryOperator.Divide,
                        DSharpAssignmentOperator.ModAssign => DSharpBinaryOperator.Mod,
                        DSharpAssignmentOperator.AndAssign => DSharpBinaryOperator.And,
                        DSharpAssignmentOperator.OrAssign => DSharpBinaryOperator.Or,
                        DSharpAssignmentOperator.XorAssign => DSharpBinaryOperator.LogicalXor,
                        _ => throw new InvalidOperationException()
                    };
                }
                T? CompileExpression<T>(IDSharpType type, AssignSettingRefHandler<T> compileAssign, ref DSharpMethodCompileSettings settings)
                {
                    if (assignExpression.Operator == DSharpAssignmentOperator.AssignIfNull)
                    {
                        var member = CompileValueExpression(method, assignExpression.Left!, ref settings, null, context);

                        code.Push(null);
                        code.Equals();
                        var skipInstruction = code.JumpIfFalse();
                        code.PopRepeat(3);

                        CompileRight(type, ref settings);
                        var result = compileAssign(ref settings);

                        code.SkipNext();
                        skipInstruction.ReferencedInstruction = code.PopRepeat(3);

                        return result;
                    }
                    if (assignExpression.Operator == DSharpAssignmentOperator.Assign)
                    {
                        CompileRight(type, ref settings);

                        return compileAssign(ref settings);
                    }

                    var binaryOperator = GetBinaryOperator();
                    var resultType = CompileBinaryExpression(method, code, binaryOperator, assignExpression.Left!, assignExpression.Right!, ref settings, null, context);

                    CastTypes(method, resultType, type, code, null, context);
                    return compileAssign(ref settings);
                }
                bool CompileIdentifier(IdentifierExpressionNode identifier, ref DSharpMethodCompileSettings settings)
                {
                    var localName = identifier.GetName(false);

                    if (context.Scope != null &&
                        context.Scope.TryGetCapturedVariable(identifier, out var variableScope, out var variableField))
                    {
                        if (variableField.FieldType == null)
                        {
                            throw new DSharpCompilerException($"Unable to assign value to field without type", identifier);
                        }

                        var fieldType = (IDSharpType)Assembly.GetType(variableField.FieldType);

                        CompileExpression<object>(fieldType, (ref s) =>
                        {
                            if (variableScope.Closure!.OriginalType == method.DeclaringType)
                            {
                                variableScope.Closure.LoadClosureContainer(code);
                            }
                            else
                            {
                                code.LoadInstance();
                            }
                            if (forcePointerWriting)
                            {
                                if (variableField.FieldType == null)
                                {
                                    throw new DSharpCompilerException("Unable to write value to pointer: field for captured value has not type", expression);
                                }

                                var fieldType = (IDSharpType)Assembly.GetType(variableField.FieldType);

                                if (fieldType.GenericTemplate != Assembly.TypedPointerType)
                                {
                                    throw new DSharpCompilerException("Pointer assignment unavailable for pointers without type", expression);
                                }

                                var pointerInfo = DSharpPointerType.Create(fieldType);

                                code.LoadPropertyOrField(variableField);
                                code.PopPreviousTwo();

                                var startDisableAccessCheck = code.DisableAccessCheck;
                                code.DisableAccessCheck = true;
                                code.LoadPropertyOrField(pointerInfo.AddressField);
                                code.DisableAccessCheck = startDisableAccessCheck;
                                code.PopOffset(1);
                                code.StoreOnAddress(pointerInfo.ValueType!);
                                code.PopRepeat(2);
                            }
                            else
                            {
                                code.StackMove(0, 1);
                                code.StorePropertyOrField(variableField);
                                code.PopRepeat(2);
                            }

                            return null;
                        }, ref settings);

                        return true;
                    }
                    else if (context.TryResolveVariable(localName, out var variable))
                    {
                        CompileExpression<object>(variable.Type, (ref s) =>
                        {
                            if (forcePointerWriting)
                            {
                                if (variable.Type.GenericTemplate != Assembly.TypedPointerType)
                                {
                                    throw new DSharpCompilerException("Pointer assignment unavailable for pointers without type", expression);
                                }

                                var pointerInfo = DSharpPointerType.Create(variable.Type);

                                code.LoadLocal(variable);
                                var startDisableAccessCheck = code.DisableAccessCheck;
                                code.DisableAccessCheck = true;
                                code.LoadPropertyOrField(pointerInfo.AddressField);
                                code.DisableAccessCheck = startDisableAccessCheck;
                                code.PopOffset(1);
                                code.StoreOnAddress(pointerInfo.ValueType!);
                                code.PopRepeat(2);
                            }
                            else
                            {
                                if (variable.Mode == DSharpMethodParameterMode.Ref)
                                {
                                    code.LoadLocal(variable);
                                    code.StoreOnAddress(variable.Type);
                                    code.PopRepeat(2);
                                }
                                else
                                {
                                    code.StoreLocal(variable);
                                    code.Pop();
                                }
                            }

                            return null;
                        }, ref settings);

                        return true;
                    }

                    return false;
                }
                void SetSkipInstruction(DSharpBytecodeBuilder.Instruction instruction)
                {
                    code.Instructions.Remove(instruction);

                    var skip = code.Jump();
                    code.Instructions.Add(instruction);
                    code.Pop();
                    skip.ReferencedInstruction = code.Empty();
                }

                if ((assignExpression.Operator == DSharpAssignmentOperator.PlusAssign ||
                    assignExpression.Operator == DSharpAssignmentOperator.MinusAssign) &&
                    context.TryResolveMember(assignExpression.Left, out var leftMember) &&
                    leftMember.MemberInfo is IDSharpEventInfo eventLeftMember)
                {
                    DSharpBytecodeBuilder.Instruction? skipInstruction = null;

                    if (!eventLeftMember.IsStatic)
                    {
                        CompileEndPointMember(method, code, assignExpression.Left, null, (i, _) => skipInstruction = i, ref settings, context);
                    }

                    CompileRight(eventLeftMember.EventType, ref settings);

                    if (assignExpression.Operator == DSharpAssignmentOperator.PlusAssign)
                    {
                        code.Call(eventLeftMember.AddMethod);
                    }
                    else
                    {
                        code.Call(eventLeftMember.RemoveMethod);
                    }
                    if (eventLeftMember.IsStatic)
                    {
                        code.Pop();
                    }
                    else
                    {
                        code.PopRepeat(2);
                    }

                    if (skipInstruction != null)
                    {
                        SetSkipInstruction(skipInstruction);
                    }

                    return null;
                }

                if (assignExpression.Left is MemberAccessExpressionNode leftMemberAccess &&
                    leftMemberAccess.TryGetFinalMember(out var leftFinalMember) &&
                    leftFinalMember is ArrayAccessExpressionNode)
                {
                    currentLeftExpression = leftFinalMember;
                    forceCompileLeftExpression = true;
                }

                if (currentLeftExpression is IdentifierExpressionNode identifier)
                {
                    if (CompileIdentifier(identifier, ref settings))
                    {
                        return null;
                    }
                }
                if (currentLeftExpression is ArrayAccessExpressionNode arrayAccess)
                {
                    if (arrayAccess.Array == null ||
                        arrayAccess.Arguments == null)
                    {
                        throw new ArgumentException($"Incomplete expression: {arrayAccess}");
                    }

                    DSharpMethodCallingInfo indexerCallingInfo;

                    if (forceCompileLeftExpression)
                    {
                        indexerCallingInfo = GetArrayIndexer(method, assignExpression.Left, context);
                    }
                    else
                    {
                        indexerCallingInfo = GetArrayIndexer(method, arrayAccess, context);
                    }
                    if (indexerCallingInfo.Callable is not IDSharpIndexerInfo indexer)
                    {
                        throw context.UnexpectedCallable("indexer", indexerCallingInfo, arrayAccess);
                    }
                    if (indexer.Setter == null)
                    {
                        throw new InvalidOperationException($"Unable to assign value without setter: {expression}");
                    }

                    var indexerSetterParameters = indexer.Setter.Parameters;
                    var valueType = indexerSetterParameters[0].Type;
                    DSharpPointerType? pointerTypeInfo = null;
                    DSharpBytecodeBuilder.Instruction? skipInstruction = null;
                    var indexerContext = context;

                    if (indexer.DeclaringType?.GenericTemplate == Assembly.TypedPointerType)
                    {
                        context.CheckUnsafe(arrayAccess);
                        pointerTypeInfo = DSharpPointerType.Create(indexer.DeclaringType);

                        if (arrayAccess.Arguments.Count != 1)
                        {
                            throw new DSharpCompilerException("Pointer indexer requires index", arrayAccess);
                        }
                    }
                    else
                    {
                        if (forceCompileLeftExpression)
                        {
                            CompileEndPointMember(method, code, assignExpression.Left, null, (i, _) => skipInstruction = i, ref settings, context, out indexerContext);
                        }

                        CompileValueExpression(method, arrayAccess.Array, ref settings, parentExpression, indexerContext);
                    }

                    CompileExpression<object>(indexer.PropertyType, (ref settings) =>
                    {
                        if (pointerTypeInfo != null)
                        {
                            if (forceCompileLeftExpression)
                            {
                                CompileEndPointMember(method, code, assignExpression.Left, null, (i, _) => skipInstruction = i, ref settings, context, out indexerContext);
                            }

                            CompileValueExpression(method, arrayAccess.Array, ref settings, parentExpression, indexerContext);
                            var stackValues = CompilePointerIndexer(method, code, arrayAccess.Arguments[0], pointerTypeInfo, ref settings, context);
                            code.PopOffsetRepeat(1, stackValues - 1);
                            code.StoreOnAddress(pointerTypeInfo.ValueType!);
                            code.PopRepeat(2);

                            return null;
                        }

                        for (int i = 0; i < arrayAccess.Arguments.Count; i++)
                        {
                            var requestedType = indexerSetterParameters[i + 1].Type;
                            var arg = arrayAccess.Arguments[i];
                            CompileExpressionValueWithRequestedType(method, requestedType, code, arg, ref settings, null, context);
                        }

                        code.StorePropertyOrField(indexer, settings.NextNonVirtualizedAccess);
                        code.PopRepeat(arrayAccess.Arguments.Count + 2);
                        return null;
                    }, ref settings);

                    if (skipInstruction != null)
                    {
                        SetSkipInstruction(skipInstruction);
                    }
                }
                else if (currentLeftExpression is UnaryExpressionNode unaryPointer &&
                         unaryPointer.Operator == DSharpUnaryOperator.Dereference)
                {
                    if (unaryPointer.Operand == null)
                    {
                        throw new DSharpCompilerException("Incomplete unary expression", unaryPointer);
                    }

                    context.CheckUnsafe(unaryPointer);

                    int dereferenceCount = 1;
                    ExpressionNode operand = unaryPointer.Operand;

                    while (operand is UnaryExpressionNode innerUnary)
                    {
                        if (innerUnary.Operator != DSharpUnaryOperator.Dereference)
                        {
                            throw new DSharpCompilerException($"Invalid operator \"{innerUnary.Operator}\", available only dereference", innerUnary);
                        }

                        dereferenceCount++;
                        operand = innerUnary.Operand
                            ?? throw new DSharpCompilerException("Incomplete expression: required operand for unary expression", innerUnary);
                    }
                    if (!context.TryResolveMember(operand, out var operandMember))
                    {
                        throw new DSharpCompilerException("Unable to resolve member for assignment", operand);
                    }
                    if (!operandMember.MemberInfo.TryGetTypeOrReturnType(out var memberReturnType))
                    {
                        throw new DSharpCompilerException($"Unable to get type of member \"{(operandMember.ParameterInfo?.ToString() ?? operandMember.MemberInfo.ToString())}\"", operand);
                    }

                    int nestedPointerCount = DSharpPointerType.CountNesting(Assembly.TypedPointerType, memberReturnType);

                    if (nestedPointerCount != dereferenceCount)
                    {
                        throw new DSharpCompilerException($"Member type pointer nesting not match to assignment pointer depth. Assignment depth: {dereferenceCount}, pointer nesting: {nestedPointerCount}.", assignExpression);
                    }

                    DSharpPointerType pointerTypeInfo = DSharpPointerType.Create(memberReturnType);
                    IDSharpType rootValueType = DSharpPointerType.GetRootValueType(Assembly.TypedPointerType, memberReturnType);

                    if (assignExpression.Operator == DSharpAssignmentOperator.Assign)
                    {
                        CompileExpressionValueWithRequestedType(method, rootValueType, code, assignExpression.Right!, ref settings, null, context);
                    }

                    var result = CompileValueExpression(method, operand, ref settings, null, context);

                    code.LoadPropertyOrField(pointerTypeInfo.AddressField);

                    for (int i = 0; i < nestedPointerCount - 1; i++)
                    {
                        code.ReadOnAddress(Assembly.NIntType);
                    }

                    code.PopOffsetRepeat(1, nestedPointerCount);
                    DSharpBytecodeBuilder.ReferenceInstruction? skipInstruction = null;

                    if (assignExpression.Operator == DSharpAssignmentOperator.AssignIfNull)
                    {
                        code.ReadOnAddress(rootValueType);
                        code.Push(null);
                        code.Equals();
                        var jumpToAssignment = code.JumpIfTrue();
                        code.PopRepeat(4); // equals + push + read + address
                        skipInstruction = code.Jump();
                        jumpToAssignment.ReferencedInstruction = code.PopRepeat(3);

                        CompileExpressionValueWithRequestedType(method, rootValueType, code, assignExpression.Right!, ref settings, null, context);

                        code.StackMove(0, 1);
                    }
                    else if (assignExpression.Operator != DSharpAssignmentOperator.Assign)
                    {
                        var binaryOperator = GetBinaryOperator();
                        code.ReadOnAddress(rootValueType);
                        CompileExpressionValueWithRequestedType(method, rootValueType, code, assignExpression.Right!, ref settings, null, context);
                        var operatorType = CompileBinaryExpression(method, code, binaryOperator, rootValueType, rootValueType, ref settings, null, context);

                        CastTypes(method, operatorType, rootValueType, code, assignExpression, context);

                        code.StackMove(0, 1);
                    }

                    code.StoreOnAddress(rootValueType);
                    code.PopRepeat(2);
                    skipInstruction?.ReferencedInstruction = code.Empty();

                    return result;
                }
                else
                {
                    var leftExpression = currentLeftExpression;
                    bool leftIsPointerAssignment = false;

                    if (leftExpression is UnaryExpressionNode leftUnaryExpression &&
                        leftUnaryExpression.Operator == DSharpUnaryOperator.AddressOf)
                    {
                        context.CheckUnsafe(leftUnaryExpression);
                        leftIsPointerAssignment = true;
                        leftExpression = leftUnaryExpression.Operand
                            ?? throw new DSharpCompilerException("Incomplete unary expression", leftUnaryExpression);
                    }

                    var expressionType = leftExpression.GetExpressionType(Assembly, context);

                    if (expressionType is not IDSharpType leftSideType)
                    {
                        throw new InvalidOperationException($"Unable to get value type of left expression: {expression}");
                    }

                    DSharpBytecodeBuilder.Instruction? skipInstruction = null;
                    bool instanceLoaded = false;

                    IDSharpMemberInfo? member = CompileEndPointMember(method, code, leftExpression, assignExpression, (instruction, instance) =>
                    {
                        if (leftIsPointerAssignment)
                        {
                            throw new DSharpCompilerException("Not null assignment not available for pointers", currentLeftExpression);
                        }

                        skipInstruction = instruction;
                        instanceLoaded = instance;
                    }, ref settings, context)
                        ?? throw new ArgumentException($"Unable to find member: {leftExpression}", nameof(expression));

                    if (member is IDSharpEventInfo eventMember)
                    {
                        member = eventMember.GetHandlersField(assignExpression, context);
                    }

                    DSharpPointerType? pointerInfo = null;

                    if (!member.TryGetReturnType(out var returnType))
                    {
                        throw new InvalidOperationException($"Unable to get value type of \"{member}\": {expression}");
                    }
                    if (leftIsPointerAssignment)
                    {
                        if (returnType.GenericTemplate != Assembly.TypedPointerType)
                        {
                            throw new DSharpCompilerException("Pointer assignment unavailable for pointers without type", expression);
                        }

                        pointerInfo = DSharpPointerType.Create(returnType);
                    }
                    if (method.MethodType == DSharpMethodType.Constructor &&
                        member is IDSharpPropertyInfo property && !property.CanWrite)
                    {
                        if (property.DeclaringType == null)
                        {
                            throw new InvalidOperationException($"Property must contains declaring type {property}: {expression}");
                        }

                        var propertyField = property.DeclaringType.GetFieldOrDefault(DSharpFieldBuilder.GetNameForProperty(property))
                            ?? throw new ArgumentException($"Unable to write value to property \"{property}\" because it have not setter: {expression}", nameof(expression));
                        member = propertyField;
                    }

                    var resultMember = CompileExpression(leftSideType, (ref settings) =>
                    {
                        if (pointerInfo != null)
                        {
                            if (member.IsStatic)
                            {
                                code.LoadPropertyOrField(member);
                            }
                            else
                            {
                                code.StackMove(0, 1);
                                code.LoadPropertyOrField(member);
                                code.PopOffset(1);
                            }

                            var startDisableAccessCheck = code.DisableAccessCheck;
                            code.DisableAccessCheck = true;
                            code.LoadPropertyOrField(pointerInfo.AddressField);
                            code.DisableAccessCheck = startDisableAccessCheck;
                            code.PopOffset(1);
                        }
                        else
                        {
                            code.StorePropertyOrField(member, settings.NextNonVirtualizedAccess);
                        }

                        settings.NextNonVirtualizedAccess = false;

                        if (!member.IsStatic)
                        {
                            code.PopRepeat(2);
                        }
                        else
                        {
                            code.Pop();
                        }

                        return member;
                    }, ref settings);

                    if (skipInstruction != null)
                    {
                        SetSkipInstruction(skipInstruction);
                    }

                    return resultMember;
                }
            }
            else if (expression is IncrementExpressionNode incrementExpression)
            {
                if (incrementExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                }

                return CompileUnaryAssignmentExpressionOperation(method, code, incrementExpression.Expression, DSharpUnaryOperator.Increment, ref settings, context);
            }
            else if (expression is DecrementExpressionNode decrementExpression)
            {
                if (decrementExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                }

                return CompileUnaryAssignmentExpressionOperation(method, code, decrementExpression.Expression, DSharpUnaryOperator.Decrement, ref settings, context);
            }
            else if (expression is CallExpressionNode ||
                     expression is AwaitExpressionNode ||
                     expression is MemberAccessExpressionNode ||
                     expression is BinaryExpressionNode ||
                     expression is UnaryExpressionNode ||
                     expression is LiteralExpressionNode ||
                     expression is IdentifierExpressionNode ||
                     expression is ArrayAccessExpressionNode ||
                     expression is ThrowExpressionNode ||
                     expression is NameOfExpressionNode ||
                     expression is TypeOfExpressionNode ||
                     expression is SizeOfExpressionNode ||
                     expression is NewExpressionNode ||
                     expression is ArrayExpressionNode ||
                     expression is ParenContainedExpressionNode ||
                     expression is ThisExpressionNode ||
                     expression is ConditionalExpressionNode ||
                     expression is CastExpressionNode ||
                     expression is AsExpressionNode ||
                     expression is DelegateExpressionNode ||
                     expression is IsExpressionNode ||
                     expression is SwitchExpressionNode)
            {
                IDSharpType? requiredType = null;

                if (method.ReturnType != null &&
                    expression.Parent?.Parent is BlockStatementNode body &&
                    body.Token.Type == DSharpTokenType.Lambda)
                {
                    requiredType = (IDSharpType)Assembly.GetType(method.ReturnType);
                }

                return CompileValueExpression(method, expression, requiredType, ref settings, parentExpression, context);
            }
            else
            {
                throw new DSharpCompilerException("Invalid expression for current context", expression);
            }

            return null;
        }

        /// <summary>
        /// Compiles expression node that contains some expression that returns value or not (only when called method that returns nothing).
        /// Compiled code contains store expression value at bottom of stack and removes all temporally created values
        /// </summary>
        /// <param name="method">Method or function that contains expression</param>
        /// <param name="expression">Expression to compile</param>
        /// <param name="settings">Settings of compiling</param>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        private IDSharpMemberInfo? CompileValueExpression(DSharpMethodBuilder method, ExpressionNode expression, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            return CompileValueExpression(method, expression, null, ref settings, parentExpression, context);
        }
        private IDSharpMemberInfo? CompileValueExpression(DSharpMethodBuilder method, ExpressionNode expression, IDSharpType? requiredType, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            var code = method.GetBytecodeBuilder();

            if (expression is IdentifierExpressionNode identifierExpression)
            {
                if (context.Scope != null &&
                    context.Scope.TryGetCapturedVariable(identifierExpression, out var scope, out var field))
                {
                    if (scope.Closure!.Type == method.DeclaringType)
                    {
                        code.LoadInstance();
                    }
                    else
                    {
                        scope.Closure.LoadClosureContainer(code);
                    }
                    if (!settings.DoNotCompileEndPointMember)
                    {
                        code.LoadPropertyOrField(field);
                        code.PopOffset(1);
                        settings.LastOperationIsReturnsValue = true;
                    }

                    return field;
                }
                else if (settings.IterationMethodInfo != null &&
                         settings.IterationMethodInfo.Enumerator == method.DeclaringType &&
                         settings.IterationMethodInfo.TryGetVariableByReferenceNode(expression, out var variableField))
                {
                    code.LoadInstance();

                    if (!settings.DoNotCompileEndPointMember)
                    {
                        code.LoadPropertyOrField(variableField);
                        code.PopOffset(1);
                        settings.LastOperationIsReturnsValue = true;
                    }

                    return variableField;
                }
                else if (settings.IterationMethodInfo == null &&
                         context.TryResolveVariable(identifierExpression.Name, out var variable))
                {
                    if (!settings.DoNotCompileEndPointMember)
                    {
                        code.LoadLocal(variable);
                        settings.LastOperationIsReturnsValue = true;
                    }

                    return null;
                }

                IDSharpMemberInfo member;
                DSharpMemberSearchResult? delegateMemberSearchResult = null;

                if (settings.IterationMethodInfo != null && parentExpression == null)
                {
                    context.CurrentMember = method.DeclaringType;
                }

                try
                {
                    member = context.FindAnyAvailableMember(identifierExpression);
                }
                catch (Exception error)
                {
                    if (requiredType != null && requiredType.ObjectType == DSharpObjectType.Delegate &&
                        context.TryResolveMember(expression, requiredType, out var memberSearchResult) &&
                        memberSearchResult.IsMethodAsDelegate && memberSearchResult.MemberInfo is IDSharpMethodInfo methodAsDelegate)
                    {
                        member = memberSearchResult.MemberInfo;
                        delegateMemberSearchResult = memberSearchResult;
                    }
                    else
                    {
                        throw new DSharpCompilerException("Unable to find any available member", expression, error);
                    }
                }

                if (member is IDSharpEventInfo eventMember)
                {
                    member = eventMember.GetHandlersField(expression, context, !settings.DoNotCompileEndPointMember);
                }

                bool isDelegateWasReturned = false;

                if (member is IDSharpFieldInfo || member is IDSharpPropertyInfo ||
                    member is IDSharpMethodInfo)
                {
                    bool instanceLoaded = false;

                    if (!member.IsStatic)
                    {
                        if (TryCompileAccessToCapturedInstanceMember(code, member, ref settings, context))
                        {
                            instanceLoaded = true;
                        }
                        else if (context.Scope != null && context.Scope.TryGetLocalFunction(identifierExpression.Name, out var localFunctionScope, out var localFunctionMethod) &&
                                 localFunctionMethod == member && localFunctionScope?.Closure != null)
                        {
                            localFunctionScope.Closure.LoadClosureContainer(code);
                            instanceLoaded = true;
                        }
                        else if (parentExpression is not MemberAccessExpressionNode &&
                                 parentExpression is not IdentifierExpressionNode &&
                                 parentExpression is not ArrayAccessExpressionNode &&
                                 parentExpression is not TypeOfExpressionNode &&
                                 parentExpression is not ParenContainedExpressionNode &&
                                 parentExpression is not SizeOfExpressionNode &&
                                 parentExpression is not NameOfExpressionNode &&
                                 parentExpression is not CallExpressionNode ||
                                 code.Instructions.Count == 0 &&
                                 (parentExpression == null ||
                                 parentExpression != null &&
                                 context.TryResolveMember(parentExpression, out var memberResult) &&
                                 memberResult.MemberInfo is not IDSharpType))
                        {
                            code.LoadInstance();
                            instanceLoaded = true;
                        }
                    }

                    if (!settings.DoNotCompileEndPointMember)
                    {
                        if (member is IDSharpMethodInfo methodAsDelegate)
                        {
                            if (requiredType != null && requiredType != Assembly.DelegateType)
                            {
                                if (!methodAsDelegate.SameSignatureToDelegate(requiredType, false))
                                {
                                    throw new DSharpCompilerException($"Unable to convert method \"{methodAsDelegate}\" to delegate \"{requiredType}\"", expression);
                                }
                            }
                            else
                            {
                                requiredType = methodAsDelegate.GetDelegateType(Assembly);
                            }

                            var delegateInfo = DSharpDelegateType.Create(requiredType);

                            if (delegateInfo.InstanceConstructor == null)
                            {
                                throw new DSharpCompilerException($"Delegate \"{requiredType}\" does not contains constructor for instance method", expression);
                            }
                            if (delegateInfo.StaticConstructor == null)
                            {
                                throw new DSharpCompilerException($"Delegate \"{requiredType}\" does not contains constructor for static method", expression);
                            }

                            code.LoadMethodInformation(methodAsDelegate);

                            if (member.IsStatic)
                            {
                                code.New(delegateInfo.StaticConstructor);
                            }
                            else
                            {
                                code.New(delegateInfo.InstanceConstructor);
                            }

                            if (!instanceLoaded)
                            {
                                code.PopOffset(1);
                            }

                            isDelegateWasReturned = true;
                        }
                        else
                        {
                            code.LoadPropertyOrField(member, settings.NextNonVirtualizedAccess);
                        }

                        settings.NextNonVirtualizedAccess = false;
                        settings.LastOperationIsReturnsValue = true;

                        if (instanceLoaded)
                        {
                            if (isDelegateWasReturned)
                            {
                                code.PopPreviousTwo();
                            }
                            else
                            {
                                code.PopOffset(1);
                            }
                        }
                    }
                }
                if (isDelegateWasReturned)
                {
                    return null;
                }

                return member;
            }
            else if (expression is MemberAccessExpressionNode memberAccessExpression)
            {
                return CompileMemberAccessExpression(method, memberAccessExpression, (p, e, ref s, c) =>
                {
                    c.ParentExpression = p;
                    var result = CompileValueExpression(method, e, requiredType, ref s, p, c);

                    if (result != null && result is not IDSharpType && !result.IsStatic &&
                        p is not BaseExpressionNode &&
                        p is not ThisExpressionNode && result.TryGetReturnType(out _))
                    {
                        code.PopOffset(1);
                    }

                    return result;
                }, ref settings, context);
            }
            else if (expression is CallExpressionNode callExpression)
            {
                if (callExpression.Callee == null)
                {
                    throw new ArgumentException($"Unable to call method without identifier: {callExpression}", nameof(expression));
                }

                try
                {
                    if (CompileDirectDelegateCalling(method, code, callExpression, ref settings, context, out var invokeMethod))
                    {
                        return invokeMethod;
                    }
                }
                catch
                {
                }

                var startCurrentMember = context.CurrentMember;
                DSharpMethodCallingInfo calledMethodInfo;

                PrecompileParameters(method, callExpression.Arguments, ref settings, context);

                try
                {
                    calledMethodInfo = context.FindMethod(callExpression, method);
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException($"Unable to resolve method", callExpression.Callee, error);
                }

                if (calledMethodInfo.Callable is not IDSharpMethodInfo calledMethod)
                {
                    throw new DSharpCompilerException($"Unexpected callable member was resolved instead of method: \"{calledMethodInfo.Callable}\"", callExpression.Callee);
                }

                context.CurrentMember = method;
                bool removeInstance = false;

                if (!calledMethod.IsStatic)
                {
                    if ((parentExpression == null ||
                         parentExpression is ThisExpressionNode ||
                         parentExpression is BaseExpressionNode) &&
                        context.Scope != null &&
                        context.Scope.TryGetClosure(out var closure))
                    {
                        bool loadCapturedInstance = false;

                        if (closure.OriginalType != null &&
                            (closure.OriginalType.ContainsMethodOrOverride(calledMethod, false, out var originalMethod) ||
                             calledMethod.Name == DSharpObjectTypeInfo.EqualsMethodName ||
                             calledMethod.Name == DSharpObjectTypeInfo.ToStringMethodName ||
                             calledMethod.Name == DSharpObjectTypeInfo.GetHashCodeMethodName ||
                             calledMethod.Name == DSharpObjectTypeInfo.GetTypeMethodName) &&
                            calledMethod != originalMethod)
                        {
                            loadCapturedInstance = true;

                            if (originalMethod != null)
                            {
                                calledMethod = originalMethod;
                                calledMethodInfo = DSharpMethodCallingInfo.Create(originalMethod, calledMethodInfo);
                            }
                        }
                        if (closure.Type == method.DeclaringType)
                        {
                            code.LoadInstance();

                            if (loadCapturedInstance)
                            {
                                var instanceField = closure.GetOrCreateInstanceField();
                                code.LoadPropertyOrField(instanceField);
                                code.PopOffset(1);
                            }

                            removeInstance = true;
                        }
                        else if (closure.Type.Methods.Contains(calledMethod))
                        {
                            closure.LoadClosureContainer(code);
                            removeInstance = true;
                        }
                    }
                    if (!removeInstance)
                    {
                        if (TryCompileAccessToCapturedInstanceMember(code, calledMethod, ref settings, context))
                        {
                            removeInstance = true;
                        }
                        else if (parentExpression == null ||
                                 parentExpression is ThisExpressionNode ||
                                 parentExpression is BaseExpressionNode)
                        {
                            code.LoadInstance();
                            removeInstance = true;
                        }
                    }
                }

                Dictionary<int, DSharpMemberSearchResult>? outputParameters = CompileParameterExpressions(method, calledMethodInfo, callExpression, callExpression.Arguments, ref settings, context);
                context.CurrentMember = startCurrentMember;

                void CallAuto(IDSharpMethodInfo method, ref DSharpMethodCompileSettings settings)
                {
                    bool awaitMethod = false;

                    if (settings.Await(method))
                    {
                        awaitMethod = true;
                        settings.CallingsToAwait?.Remove(method);
                    }

                    code.CallAuto(calledMethodInfo, awaitMethod, ref settings);
                    settings.NextNonVirtualizedAccess = false;

                    if (method.ReturnType != null)
                    {
                        settings.LastOperationIsReturnsValue = true;
                    }
                }

                bool parentCallingWasReturning = false;

                if (parentExpression is CallExpressionNode &&
                    settings.LastMethodCallingInfo != null &&
                    settings.LastMethodCallingInfo.TryGetValue(parentExpression, out var parentCalling))
                {
                    parentCallingWasReturning = parentCalling.Callable.ReturnType != null;
                }

                if (!parentCallingWasReturning && !calledMethod.IsStatic && method.IsStatic &&
                     parentExpression is not IdentifierExpressionNode &&
                     parentExpression is not MemberAccessExpressionNode &&
                     parentExpression is not ArrayAccessExpressionNode &&
                     parentExpression is not ParenContainedExpressionNode &&
                     parentExpression is not LiteralExpressionNode &&
                     context.Scope?.IsCapturedMethod(calledMethod) != true)
                {
                    throw new DSharpCompilerException($"Unable to call instance method \"{calledMethod}\" from static method \"{method}\"", expression);
                }

                CallAuto(calledMethod, ref settings);
                CompileRemoveParametersAfterCalling(method, code, calledMethodInfo, outputParameters, expression, removeInstance, ref settings, context);

                settings.LastMethodCallingInfo?.TryAdd(expression, calledMethodInfo);

                return calledMethod;
            }
            else if (expression is ArrayAccessExpressionNode arrayExpression)
            {
                if (arrayExpression.Array == null)
                {
                    throw new ArgumentException($"Array identifier can not be empty: {arrayExpression}", nameof(expression));
                }
                if (arrayExpression.Arguments == null)
                {
                    throw new ArgumentException($"Array index must be specified: {arrayExpression}", nameof(expression));
                }

                IDSharpMemberInfo? array = CompileValueExpression(method, arrayExpression.Array, ref settings, parentExpression, context);

                if (array?.IsStatic == false &&
                    arrayExpression.Array is not ThisExpressionNode &&
                    arrayExpression.Array is not BaseExpressionNode &&
                    code.Instructions.Count > 0 &&
                    code.Instructions[^1].Operation != DSharpBytecodeOperation.PopOffset)
                {
                    code.PopOffset(1);
                }

                IDSharpType resultType;
                DSharpPointerType? pointerTypeInfo = null;
                DSharpMethodCallingInfo indexerCallingInfo;

                PrecompileParameters(method, arrayExpression.Arguments, ref settings, context);

                try
                {
                    indexerCallingInfo = GetArrayIndexer(method, arrayExpression, context);
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException($"Unable to find indexer", arrayExpression, error);
                }

                if (indexerCallingInfo.Callable is not IDSharpIndexerInfo indexer)
                {
                    throw context.UnexpectedCallable("indexer", indexerCallingInfo, arrayExpression);
                }
                if (indexer.DeclaringType?.GenericTemplate == Assembly.TypedPointerType)
                {
                    pointerTypeInfo = DSharpPointerType.Create(indexer.DeclaringType);
                }
                if (pointerTypeInfo == null)
                {
                    var outputParameters = CompileParameterExpressions(method, indexerCallingInfo, arrayExpression, arrayExpression.Arguments, ref settings, context);

                    if (!indexer.CanRead)
                    {
                        throw new InvalidOperationException($"Unable to get value from \"{indexer}\" because it have not getter");
                    }

                    code.LoadPropertyOrField(indexer, settings.NextNonVirtualizedAccess);
                    CompileRemoveParametersAfterCalling(method, code, indexerCallingInfo, outputParameters, expression, true, ref settings, context);
                    resultType = indexer.PropertyType;
                }
                else
                {
                    context.CheckUnsafe(arrayExpression);

                    if (pointerTypeInfo.ValueType == null)
                    {
                        throw new DSharpCompilerException($"Unexpected pointer type was got \"{pointerTypeInfo.Type}\"", arrayExpression.Array);
                    }
                    if (arrayExpression.Arguments.Count != 1)
                    {
                        throw new DSharpCompilerException("Pointer indexer requires element index as single parameter", arrayExpression);
                    }

                    var arg = arrayExpression.Arguments[0];
                    var argsContext = GetContext(context, method);
                    argsContext.ParentExpression = expression;

                    CompilePointerIndexer(method, code, arg, pointerTypeInfo, ref settings, argsContext);

                    code.ReadOnAddress(pointerTypeInfo.ValueType);
                    code.PopOffsetRepeat(1, 4);

                    resultType = pointerTypeInfo.ValueType;
                }

                settings.LastOperationIsReturnsValue = true;

                return resultType;
            }
            else if (expression.TrySimplifyToLiteral(out var literal))
            {
                code.Push(literal);
                settings.LastOperationIsReturnsValue = true;
                return Assembly.GetType(literal.Type);
            }
            else if (expression is UnaryExpressionNode unaryExpression)
            {
                if (unaryExpression.Operand == null)
                {
                    throw new ArgumentException($"Incomplete expression: {unaryExpression}", nameof(expression));
                }

                return CompileUnaryExpression(method, code, unaryExpression.Operator, unaryExpression.Operand, ref settings, unaryExpression, context);
            }
            else if (expression is BinaryExpressionNode binaryExpression)
            {
                return CompileBinaryExpression(method, code, binaryExpression, ref settings, parentExpression, context);
            }
            else if (expression is NewInstanceExpressionNode newExpression)
            {
                TypeInfoNode? typeInfo = newExpression.Type;
                IDSharpType type;

                if (typeInfo == null)
                {
                    if (requiredType != null)
                    {
                        type = requiredType;
                    }
                    else
                    {
                        type = context.TypeResolver?.Invoke(null!) ??
                            throw new DSharpCompilerException("Explicit type should be provided for creating new instance", expression);
                    }
                }
                else
                {
                    var typeToken = ResolveType(method, typeInfo);
                    type = (IDSharpType)Assembly.GetType(typeToken);
                }
                if (type.ObjectType == DSharpObjectType.Interface)
                {
                    throw new DSharpCompilerException($"Can not create new instance of interface \"{type}\"", expression);
                }
                if (type.IsAbstract)
                {
                    throw new DSharpCompilerException($"Can not create new instance of abstract object \"{type}\"", expression);
                }
                if (type.IsStatic)
                {
                    throw new DSharpCompilerException($"Can not create new instance of static object \"{type}\"", expression);
                }
                if (type.IsGeneric && !type.GenericAttributes.HasFlag(DSharpGenericTypeAttributes.EmptyConstructor))
                {
                    throw new DSharpCompilerException($"Can not create new instance of generic type \"{type}\" without constructor", expression);
                }

                DSharpMethodCallingInfo? constructorCallingInfo = null;

                if (newExpression.Parameters.Count == 0)
                {
                    var constructors = type.Constructors;

                    if (constructors.Count > 0)
                    {
                        var noParametersConstructor = constructors.FirstOrDefault(c => c.Parameters.Count == 0)
                            ?? throw new DSharpCompilerException($"Can not create new instance of object \"{type}\" because it not contains constructor with no parameters", expression);

                        if (!context.CanAccessTo(noParametersConstructor))
                        {
                            throw new DSharpCompilerException($"Cannot access to constructor \"{noParametersConstructor}\" in current context", expression);
                        }

                        constructorCallingInfo = DSharpMethodCallingInfo.Create(Assembly, noParametersConstructor, [], null);
                    }
                }
                else
                {
                    DSharpCompilerContext typeContext = new(context, type);

                    try
                    {
                        constructorCallingInfo = typeContext.FindConstructor(newExpression.Parameters);
                    }
                    catch (Exception error)
                    {
                        throw new DSharpCompilerException($"Unable to find constructor at \"{type}\"", expression, error);
                    }

                    if (constructorCallingInfo == null)
                    {
                        throw new DSharpCompilerException($"Unable to find constructor with parameters {newExpression.Parameters.Count}", expression);
                    }

                    var constructor = constructorCallingInfo.Callable;
                    var redirectAttribute = constructor.GetAllAttributes()
                                                       .FirstOrDefault(t => t.AttributeType == Assembly.ConstructorAsMethodAttributeType);

                    if (redirectAttribute != null)
                    {
                        string? methodName = null;

                        if (redirectAttribute.ConstructorParameters.Count == 1)
                        {
                            var value = redirectAttribute.ConstructorParameters[0];

                            if (!value.IsNull && value.LiteralValue != null &&
                                value.LiteralValue.Value.IsString)
                            {
                                methodName = value.LiteralValue.Value.AsString();
                            }
                        }
                        if (methodName == null)
                        {
                            throw new DSharpCompilerException("Redirect method name not specified", expression);
                        }

                        var constructorParameters = constructor.Parameters;
                        var redirectMethod = type.GetAllMembers(false, m => m.DeclaringType?.ObjectType != DSharpObjectType.Interface &&
                                                                       m is IDSharpMethodInfo &&
                                                                       m.Name == methodName)
                                                 .Cast<IDSharpMethodInfo>()
                                                 .FirstOrDefault(m => m.Parameters.SequenceEqual(constructorParameters, IDSharpParameterInfo.Comparer.Instance))
                            ?? throw new DSharpCompilerException($"Unable to find method \"{methodName}\" with same parameters to \"{constructor}\" for redirecting to it", expression); ;

                        if (redirectMethod.ReturnType?.IsAssignableTo(type) != true)
                        {
                            throw new DSharpCompilerException($"Method \"{redirectMethod}\" was used instead of constructor \"{constructor}\" should return constructing type", expression);
                        }
                        if (!redirectMethod.IsStatic)
                        {
                            throw new DSharpCompilerException($"Method \"{redirectMethod}\" was used instead of constructor \"{constructor}\" should be static", expression);
                        }
                        if (redirectMethod.GenericParameters.Count > 0)
                        {
                            throw new DSharpCompilerException($"Method \"{redirectMethod}\" was used instead of constructor \"{constructor}\" cannot have generic parameters", expression);
                        }

                        constructorCallingInfo = DSharpMethodCallingInfo.Create(redirectMethod, constructorCallingInfo);
                    }
                }

                PrecompileParameters(method, newExpression.Parameters, ref settings, context);

                if (constructorCallingInfo != null)
                {
                    if (constructorCallingInfo.Callable is not IDSharpMethodInfo methodConstructor)
                    {
                        throw new DSharpCompilerException($"Callable that was found as constructor is not a method \"{constructorCallingInfo.Callable}\"", expression);
                    }

                    var outputParameters = CompileParameterExpressions(method, constructorCallingInfo, newExpression, newExpression.Parameters, ref settings, context);

                    if (methodConstructor.MethodType == DSharpMethodType.Constructor)
                    {
                        code.New(methodConstructor);
                    }
                    else
                    {
                        var startDisableCheckAccess = code.DisableAccessCheck;
                        code.DisableAccessCheck = true;
                        code.Call(constructorCallingInfo);
                        code.DisableAccessCheck = startDisableCheckAccess;
                    }

                    CompileRemoveParametersAfterCalling(method, code, constructorCallingInfo, outputParameters, expression, false, ref settings, context);
                }
                else
                {
                    code.New(type);
                }

                foreach (var initializer in newExpression.PropertiesInitializer)
                {
                    if (initializer.Operator != DSharpAssignmentOperator.Assign)
                    {
                        throw new DSharpCompilerException($"Member initializer must be assignment, got: {initializer.Operator}", initializer);
                    }
                    if (initializer.Left is not IdentifierExpressionNode identifier)
                    {
                        throw new DSharpCompilerException("Invalid member identifier", initializer.Left ?? initializer);
                    }
                    if (initializer.Right == null)
                    {
                        throw new DSharpCompilerException("Initializer should contain value", initializer);
                    }

                    var name = identifier.GetName(false);
                    IDSharpMemberInfo? member = type.GetPropertyOrDefault(name);
                    member ??= type.GetFieldOrDefault(name);

                    if (member == null)
                    {
                        throw new DSharpCompilerException($"Unknown member \"{name}\" at \"{type}\"", initializer);
                    }

                    CompileValueExpression(method, initializer.Right, ref settings, initializer, context);

                    code.StorePropertyOrField(member);
                    code.Pop();
                }

                settings.LastOperationIsReturnsValue = true;

                return type;
            }
            else if (expression is NewArrayExpressionNode newArrayExpression)
            {
                if (newArrayExpression.Type == null)
                {
                    throw new ArgumentException($"Array type not specified: {expression}", nameof(expression));
                }
                if (!context.TryResolveType(newArrayExpression.Type, out var typeToken))
                {
                    throw new ArgumentException($"Unable to resolve array type: {expression}", nameof(expression));
                }
                if (newArrayExpression.SizeExpressions.Count == 0 && newArrayExpression.ItemsExpressions.Count == 0)
                {
                    throw new ArgumentException($"Array size or items not specified: {expression}", nameof(expression));
                }
                if (newArrayExpression.SizeExpressions.Count > 0 && newArrayExpression.ItemsExpressions.Count > 0)
                {
                    throw new ArgumentException($"Array items preset unavailable when size specified: {expression}", nameof(expression));
                }

                var type = (IDSharpType)Assembly.GetType(typeToken);
                var sizeExpression = newArrayExpression.SizeExpressions.FirstOrDefault();

                type = CompileArrayCreation(method, code, type, newArrayExpression.IsStackAlloc,
                                                                newArrayExpression.ItemsExpressions,
                                                                newArrayExpression,
                                                                ref settings, context, sizeExpression);

                settings.LastOperationIsReturnsValue = true;

                return type;
            }
            else if (expression is AwaitExpressionNode awaitExpression)
            {
                if (awaitExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {awaitExpression}", nameof(expression));
                }
                if (!context.TryResolveMember(awaitExpression, out var awaitMember))
                {
                    throw new InvalidOperationException($"Unable to resolve member for awaiting: {awaitExpression}");
                }
                if (awaitMember.MemberInfo is not IDSharpMethodInfo methodToAwait)
                {
                    throw new ArgumentException($"await appliable only for methods and functions", nameof(expression));
                }

                settings.CallingsToAwait ??= [];
                settings.CallingsToAwait.Add(methodToAwait);

                return CompileValueExpression(method, awaitExpression.Expression, ref settings, expression, context);
            }
            else if (expression is LiteralExpressionNode literalExpression)
            {
                code.Push(literalExpression.Value);
                return null;
            }
            else if (expression is ThisExpressionNode thisExpression)
            {
                if (method.IsStatic)
                {
                    throw new InvalidOperationException($"Unable to load current instance inside static member: {expression}");
                }
                if (method.DeclaringType == null)
                {
                    throw new InvalidOperationException($"Unable to load current instance inside global function");
                }
                if (context.Scope != null &&
                    context.Scope.TryGetCapturedInstance(out var scope, out var field) &&
                    scope.Closure?.OriginalType != method.DeclaringType)
                {
                    if (!settings.DoNotCompileEndPointMember)
                    {
                        code.LoadInstance();
                        code.LoadPropertyOrField(field);
                        code.PopOffset(1);
                        settings.LastOperationIsReturnsValue = true;
                    }

                    return scope.Closure?.OriginalType;
                }
                if (parentExpression is not MemberAccessExpressionNode)
                {
                    code.LoadInstance();
                    settings.LastOperationIsReturnsValue = true;
                }

                return method.DeclaringType;
            }
            else if (expression is BaseExpressionNode baseExpression)
            {
                if (parentExpression is not MemberAccessExpressionNode parentMemberAccess ||
                    parentMemberAccess.Target != null &&
                    parentMemberAccess.Target is not BaseExpressionNode)
                {
                    throw new InvalidOperationException($"\"base\" is unavailable in current context: {expression}");
                }
                if (method.IsStatic)
                {
                    throw new InvalidOperationException($"Unable to load current instance inside static member: {expression}");
                }
                if (method.DeclaringType == null)
                {
                    throw new InvalidOperationException($"Unable to load current instance inside global function");
                }
                if (context.CurrentMember == Assembly.ObjectType ||
                    context.CurrentMember?.DeclaringType == Assembly.ObjectType)
                {
                    throw new InvalidOperationException($"Unable to access to base type of \"{Assembly.ObjectType}\"");
                }
                if (expression.GetExpressionType(Assembly, context) is not IDSharpType type)
                {
                    throw new ArgumentException($"Unable to get expression type: {expression}", nameof(expression));
                }

                settings.NextNonVirtualizedAccess = true;

                return type;
            }
            else if (expression is IncrementExpressionNode incrementExpression)
            {
                if (incrementExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                }

                bool popLast = parentExpression == null;

                return CompileUnaryAssignmentExpressionOperation(method, code, incrementExpression.Expression, DSharpUnaryOperator.Increment, ref settings, context, popLast);
            }
            else if (expression is DecrementExpressionNode decrementExpression)
            {
                if (decrementExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                }

                bool popLast = parentExpression == null;

                return CompileUnaryAssignmentExpressionOperation(method, code, decrementExpression.Expression, DSharpUnaryOperator.Decrement, ref settings, context, popLast);
            }
            else if (expression is AssignmentExpressionNode assignmentExpression)
            {
                CompileExpression(method, assignmentExpression, ref settings, parentExpression, context);
                return null;
            }
            else if (expression is ThrowExpressionNode throwExpression)
            {
                var throwValue = throwExpression.ValueExpression;
                DSharpCompilerContext throwContext = context;

                if (context.HasFinally)
                {
                    code.Finally();
                }

                if (throwValue != null)
                {
                    if (!throwValue.IsNullExpression())
                    {
                        var originalResolver = context.TypeResolver;

                        IDSharpType? TypeResolver(object? expression)
                        {
                            if (expression == null ||
                                (expression is NewExpressionNode newExpression &&
                                newExpression.Type == null &&
                                Equals(expression, throwValue)))
                            {
                                return Assembly.ExceptionType;
                            }

                            return originalResolver?.Invoke(expression!);
                        }

                        throwContext = new(context)
                        {
                            TypeResolver = TypeResolver
                        };

                        if (throwValue.GetExpressionType(Assembly, throwContext) is not IDSharpType valueType)
                        {
                            throw new InvalidOperationException($"Unable to get type of throwing value: {throwValue}");
                        }
                        if (!valueType.IsAssignableTo(Assembly.ExceptionType))
                        {
                            throw new InvalidOperationException($"Throwing value should be \"{Assembly.ExceptionType}\" or inherit it, but got \"{valueType}\": {throwValue}");
                        }
                    }

                    CompileValueExpression(method, throwValue, ref settings, throwExpression, throwContext);
                }
                else if (!context.NowInCatchBlock)
                {
                    throw new InvalidOperationException($"Operator \"throw\" without parameters in unavailable outside of catch block");
                }

                code.Throw();
                settings.LastOperationIsReturnsValue = true;

                return null;
            }
            else if (expression is CastExpressionNode castExpression)
            {
                if (castExpression.Type == null || castExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                }

                var typeToken = context.ResolveType(castExpression.Type);
                var type = (IDSharpType)Assembly.GetType(typeToken);

                return CompileExpressionValueWithRequestedType(method, type, code, castExpression.Expression, ref settings, castExpression, context);
            }
            else if (expression is NameOfExpressionNode nameofExpression)
            {
                var value = nameofExpression.GetValue(method, context);
                code.Push(value);

                return Assembly.StringType;
            }
            else if (expression is TypeOfExpressionNode typeOfExpression)
            {
                if (typeOfExpression.Value == null)
                {
                    throw new InvalidOperationException($"Unable to compile typeof expression because type not specified: {expression}");
                }
                IDSharpType type;

                try
                {
                    var typeToken = context.ResolveType(typeOfExpression.Value);
                    type = (IDSharpType)Assembly.GetType(typeToken);
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException($"Unable to compile typeof expression: {expression}", error);
                }

                CompileTypeInfoCreating(code, type);

                return Assembly.TypeType;
            }
            else if (expression is SizeOfExpressionNode sizeOfExpression)
            {
                if (sizeOfExpression.Value == null)
                {
                    throw new InvalidOperationException($"Unable to compile sizeof expression because type not specified: {expression}");
                }

                IDSharpType type;

                try
                {
                    var typeToken = context.ResolveType(sizeOfExpression.Value);
                    type = (IDSharpType)Assembly.GetType(typeToken);
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException($"Unable to compile sizeof expression: {expression}", error);
                }

                if (type.IsGeneric || type.GetSize(true, true) == -1)
                {
                    code.LoadTypeSize(type);
                }
                else
                {
                    code.PushSize(type);
                }

                return Assembly.Int32Type;
            }
            else if (expression is ParenContainedExpressionNode parenContainedExpression)
            {
                if (parenContainedExpression.Expression == null)
                {
                    throw new ArgumentException($"Incomplete expression: {expression}", nameof(expression));
                }

                return CompileValueExpression(method, parenContainedExpression.Expression, requiredType, ref settings, null, context);
            }
            else if (expression is ConditionalExpressionNode conditionalExpression)
            {
                if (conditionalExpression.Condition == null)
                {
                    throw new ArgumentException($"Conditional expression should contains condition: {expression}", nameof(expression));
                }
                if (conditionalExpression.TrueExpression == null)
                {
                    throw new ArgumentException($"Conditional expression should contains true expression: {expression}", nameof(expression));
                }
                if (conditionalExpression.FalseExpression == null)
                {
                    throw new ArgumentException($"Conditional expression should contains false expression: {expression}", nameof(expression));
                }

                IDSharpType? conditionType;

                try
                {
                    var member = conditionalExpression.Condition.GetExpressionType(Assembly, context);

                    if (member is IDSharpType typeMember)
                    {
                        conditionType = typeMember;
                    }
                    else if (member != null)
                    {
                        member.TryGetReturnType(out conditionType);
                    }
                    else
                    {
                        conditionType = null;
                    }
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException($"Unable to get condition type: {conditionalExpression.Condition}", error);
                }

                if (conditionType == null ||
                    !conditionType.IsAssignableTo(Assembly.BoolType))
                {
                    throw new InvalidOperationException($"Condition should returns boolean value, got \"{conditionType}\": {conditionalExpression.Condition}");
                }

                void CompileExpression(ExpressionNode expression, ref DSharpMethodCompileSettings settings)
                {
                    if (requiredType != null)
                    {
                        CompileExpressionValueWithRequestedType(method, requiredType, code, expression, ref settings, conditionalExpression, context);
                    }
                    else
                    {
                        CompileValueExpression(method, expression, ref settings, conditionalExpression, context);
                    }
                }

                CompileValueExpression(method, conditionalExpression.Condition, ref settings, conditionalExpression, context);
                var jumpToFalse = code.JumpIfFalse();
                code.Pop();
                CompileExpression(conditionalExpression.TrueExpression, ref settings);
                var skipFalse = code.Jump();
                jumpToFalse.ReferencedInstruction = code.Pop();
                CompileExpression(conditionalExpression.FalseExpression, ref settings);
                skipFalse.ReferencedInstruction = code.Empty();

                return null;
            }
            else if (expression is AsExpressionNode asExpression)
            {
                if (asExpression.ConvertType == null || asExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {expression}", nameof(expression));
                }

                var typeToken = context.ResolveType(asExpression.ConvertType);
                var type = (IDSharpType)Assembly.GetType(typeToken);

                var expressionMember = asExpression.Expression.GetExpressionType(Assembly, context);

                if (expressionMember == null || !expressionMember.TryGetTypeOrReturnType(out var expressionType))
                {
                    throw new InvalidOperationException($"Unable to get expression type: {asExpression.Expression}");
                }

                var expressionValue = CompileValueExpression(method, asExpression.Expression, ref settings, asExpression, context);

                if (type == expressionType)
                {
                    return expressionValue;
                }

                DSharpBytecodeBuilder.ReferenceInstruction? skipIfNullOperation = null;

                if (!type.IsValueType())
                {
                    code.Push(null);
                    code.Equals();
                    skipIfNullOperation = code.JumpIfTrue();
                    code.PopRepeat(2);
                }

                code.As(type);

                if (skipIfNullOperation != null)
                {
                    code.SkipNext();
                    skipIfNullOperation.ReferencedInstruction = code.PopRepeat(2);
                }

                return expressionValue;
            }
            else if (expression is IsLiteralValueExpressionNode isLiteralExpression)
            {
                if (isLiteralExpression.CheckExpression == null)
                {
                    throw new DSharpCompilerException("Check expression can not be null", expression);
                }
                if (isLiteralExpression.LiteralExpression == null)
                {
                    throw new DSharpCompilerException("Literal expression can not be null", expression);
                }

                bool isNegative = isLiteralExpression.IsNegative;
                var literalValue = isLiteralExpression.LiteralExpression.Value;

                void Compare()
                {
                    if (isNegative)
                    {
                        code.NotEquals();
                        return;
                    }

                    code.Equals();
                }

                var expressionMember = isLiteralExpression.CheckExpression.GetExpressionType(Assembly, context);
                var literalType = Assembly.GetType(literalValue.Type);

                if (expressionMember == null || !expressionMember.TryGetTypeOrReturnType(out var expressionType))
                {
                    throw new DSharpCompilerException("Unable to find expression type", isLiteralExpression.CheckExpression);
                }

                if (literalValue.Type == DSharpLiteralType.Null && expressionType.IsValueType())
                {
                    AddWarning($"This comparison always return \"{!isNegative}\". Do not compare value types with \"null\"", expression);
                    code.Push(!isNegative);
                    return null;
                }

                CompileValueExpression(method, isLiteralExpression.CheckExpression, ref settings, expression, context);

                if (literalValue.Type == DSharpLiteralType.Null)
                {
                    code.Push(null);
                }
                else
                {
                    if (!expressionType.IsAssignableTo(literalType))
                    {
                        code.As(literalType);
                    }

                    code.Push(literalValue);
                }

                Compare();
                code.PopPreviousTwo();
                return null;
            }
            else if (expression is IsTypeExpressionNode isTypeExpressionNode)
            {
                if (isTypeExpressionNode.CheckExpression == null)
                {
                    throw new DSharpCompilerException("Check expression can not be null", expression);
                }
                if (isTypeExpressionNode.DestinationType == null &&
                    isTypeExpressionNode.DestinationIdentifier == null &&
                    isTypeExpressionNode.DestinationObjectValues == null)
                {
                    throw new DSharpCompilerException("Empty comparison. At least type should be specified", expression);
                }

                bool isNegative = isTypeExpressionNode.IsNegative;
                var expressionMember = isTypeExpressionNode.CheckExpression.GetExpressionType(Assembly, context);

                if (expressionMember == null || !expressionMember.TryGetTypeOrReturnType(out var expressionType))
                {
                    throw new DSharpCompilerException("Unable to find expression type", isTypeExpressionNode.CheckExpression);
                }

                CompileValueExpression(method, isTypeExpressionNode.CheckExpression, ref settings, expression, context);

                var expressionTypeIsValue = expressionType.IsValueType();
                IDSharpType? destinationType = null;

                if (isTypeExpressionNode.DestinationType != null)
                {
                    var variableIdentifier = isTypeExpressionNode.DestinationIdentifier;
                    CreatedVariableInfo? variable = null;
                    DSharpTypeToken typeToken;

                    try
                    {
                        typeToken = context.ResolveType(isTypeExpressionNode.DestinationType);
                    }
                    catch (Exception error)
                    {
                        throw new DSharpCompilerException("Unable to resolve type", isTypeExpressionNode.DestinationType, error);
                    }

                    destinationType = (IDSharpType)Assembly.GetType(typeToken);

                    if (variableIdentifier != null)
                    {
                        if (context.Scope != null &&
                            context.Scope.TryGetCapturedVariable(variableIdentifier, out var variableScope, out var variableField))
                        {
                            variable = new(((IDSharpFieldInfo)variableField).FieldType, null, variableScope.Closure, variableField);
                        }
                        else
                        {
                            try
                            {
                                variable = CreateVariable(method, variableIdentifier.Name, destinationType, isTypeExpressionNode, null, ref settings, context);
                            }
                            catch (Exception error)
                            {
                                throw new DSharpCompilerException($"Unable to create variable \"{variableIdentifier.Name}\" in current scope", variableIdentifier, error);
                            }
                        }
                    }

                    if (destinationType == expressionType)
                    {
                        AddWarning($"This expression always return \"{!isNegative}\"", expression);
                        code.Push(!isNegative);
                    }
                    else
                    {
                        code.As(destinationType);
                        code.Push(null);

                        if (isNegative)
                        {
                            code.Equals();
                        }
                        else
                        {
                            code.NotEquals();
                        }

                        var skipInstruction = code.JumpIfFalse();
                        code.PopRepeat(2);

                        if (variable != null)
                        {
                            if (variable.Value.ParameterVariable != null)
                            {
                                code.StoreLocal(variable.Value.ParameterVariable);
                            }
                            else if (variable.Value.FieldVariable != null &&
                                     variable.Value.CaptureInfo != null)
                            {
                                if (variable.Value.CaptureInfo.OriginalType == method.DeclaringType)
                                {
                                    variable.Value.CaptureInfo.LoadClosureContainer(code);
                                }
                                else
                                {
                                    code.LoadInstance();
                                }

                                code.StackMove(0, 1);
                                code.LoadPropertyOrField(variable.Value.FieldVariable);
                                code.PopOffset(1);
                            }
                        }

                        if (isTypeExpressionNode.DestinationObjectValues == null)
                        {
                            code.Pop();
                            code.Push(true);

                            var skipEndInstructions = code.Jump();

                            skipInstruction.ReferencedInstruction = code.PopRepeat(3);
                            code.Push(false);

                            skipEndInstructions.ReferencedInstruction = code.Empty();
                        }
                        else
                        {
                            code.SkipNext();
                            skipInstruction.ReferencedInstruction = code.PopRepeat(2);
                        }

                    }
                }
                else if (isTypeExpressionNode.DestinationIdentifier != null)
                {
                    throw new DSharpCompilerException("Output identifier requires output type before it", isTypeExpressionNode.DestinationIdentifier);
                }
                if (isTypeExpressionNode.DestinationObjectValues != null)
                {
                    var valueType = destinationType ?? expressionType;
                    DSharpCompilerContext valueContext = new(Context, valueType);
                    List<DSharpBytecodeBuilder.ReferenceInstruction> skipInstructions = [];

                    foreach (var info in isTypeExpressionNode.DestinationObjectValues.Values)
                    {
                        if (!valueContext.TryResolveMember(info.Key, out var memberInfo))
                        {
                            throw new DSharpCompilerException($"Unable to resolve member \"{info.Key.Name}\"", info.Key);
                        }
                        if (memberInfo.MemberInfo is not IDSharpPropertyInfo &&
                            memberInfo.MemberInfo is not IDSharpFieldInfo)
                        {
                            throw new DSharpCompilerException($"Invalid member \"{info.Key.Name}\". Only fields and properties allowed", info.Key);
                        }

                        code.LoadPropertyOrField(memberInfo.MemberInfo);

                        CompileValueExpression(method, info.Value, ref settings, expression, context);
                        code.Call(Assembly.ObjectTypeInfo.EqualsMethod);
                        skipInstructions.Add(code.JumpIfFalse());
                        code.PopRepeat(3);
                    }

                    code.Pop();
                    code.Push(!isNegative);

                    if (skipInstructions.Count > 0)
                    {
                        var skipEndingInstruction = code.Jump();
                        var endInstruction = code.PopRepeat(4);

                        foreach (var instruction in skipInstructions)
                        {
                            instruction.ReferencedInstruction = endInstruction;
                        }

                        code.Push(isNegative);
                        skipEndingInstruction.ReferencedInstruction = code.Empty();
                    }
                }

                return null;
            }
            else if (expression is SelectNotNullExpressionNode selectNotNullExpressionNode)
            {
                if (selectNotNullExpressionNode.Left == null)
                {
                    throw new DSharpCompilerException("Left expression can not be null", expression);
                }
                if (selectNotNullExpressionNode.Right == null)
                {
                    throw new DSharpCompilerException("Right expression can not be null", expression);
                }

                var leftExpression = selectNotNullExpressionNode.Left;
                var leftExpressionType = leftExpression.GetRealExpressionType(Assembly, context, requiredType);

                if (requiredType != null)
                {
                    CompileExpressionValueWithRequestedType(method, requiredType, code, leftExpression, ref settings, expression, context);
                }
                else
                {
                    CompileValueExpression(method, leftExpression, ref settings, expression, context);
                }

                int popAmount = 2;
                bool firstIsNullable = false;

                if (leftExpressionType.GenericTemplate == Assembly.NullableType)
                {
                    firstIsNullable = true;
                    var nullableInfo = DSharpNullableType.Create(leftExpressionType);
                    leftExpressionType = nullableInfo.MemberType;
                    code.LoadPropertyOrField(nullableInfo.HasValueProperty);
                }
                else
                {
                    code.Push(null);
                    code.NotEquals();
                    popAmount = 3;
                }

                var skipInstruction = code.JumpIfTrue();
                code.PopRepeat(popAmount);

                CompileExpressionValueWithRequestedType(method, leftExpressionType, code, selectNotNullExpressionNode.Right, ref settings, expression, context);

                code.SkipNext();
                skipInstruction.ReferencedInstruction = firstIsNullable ? code.Pop() : code.PopRepeat(2);

                return null;
            }
            else if (expression is RefExpressionNode refExpressionNode)
            {
                if (refExpressionNode.ReferencedExpression == null)
                {
                    throw new DSharpCompilerException("Incomplete ref expression", expression);
                }
                if (context.ParentExpression is not CallExpressionNode &&
                    context.ParentExpression is not ArrayAccessExpressionNode)
                {
                    throw new DSharpCompilerException("Ref expression is unavailable in current context", expression);
                }
                if (!context.TryResolveMember(refExpressionNode.ReferencedExpression, out var memberSearchResult))
                {
                    throw new DSharpCompilerException("Unable to resolve member for creating reference", refExpressionNode.ReferencedExpression);
                }
                if (memberSearchResult.ParameterInfo != null)
                {
                    code.GetAddress(memberSearchResult.ParameterInfo);
                    return memberSearchResult.ParameterInfo.Type;
                }
                if (memberSearchResult.MemberInfo is not IDSharpFieldInfo fieldMember)
                {
                    throw new DSharpCompilerException("Reference can be created only for variables and fields", refExpressionNode.ReferencedExpression);
                }
                if (fieldMember.IsStatic)
                {
                    code.GetAddress(fieldMember);
                }
                else
                {
                    var member = CompileEndPointMember(method, code, refExpressionNode.ReferencedExpression, null, (_, _) =>
                    {
                        throw new DSharpCompilerException("Not null access not allowed in current context", refExpressionNode.ReferencedExpression);
                    }, ref settings, context);

                    if (member is not IDSharpFieldInfo field)
                    {
                        throw new DSharpCompilerException($"Unexpected member \"{member}\" returned, field was expected", refExpressionNode.ReferencedExpression);
                    }

                    code.GetAddress(field);
                    code.PopOffset(1);
                }

                return fieldMember;
            }
            else if (expression is SwitchExpressionNode switchExpression)
            {
                if (switchExpression.ValueExpression == null)
                {
                    throw new DSharpCompilerException("Switch should contains value expression", expression);
                }

                CompileSwitch(method, code, switchExpression.ValueExpression, switchExpression.Cases, expression, ref settings, context);
                return null;
            }
            else if (expression is DelegateExpressionNode delegateExpression)
            {
                var delegateInfo = CompileDelegate(delegateExpression, ref settings, context, out var closure, out var delegateMethod);

                if (delegateInfo.InstanceConstructor == null)
                {
                    throw new DSharpCompilerException($"Delegate \"{delegateInfo.Type}\" not contains instance constructor", expression);
                }

                closure.LoadClosureContainer(code);
                code.LoadMethodInformation(delegateMethod);
                code.New(delegateInfo.InstanceConstructor);
                code.PopPreviousTwo();

                return null;
            }

            throw new DSharpCompilerException("Unable to compile expression", expression);
        }
        private DSharpMethodCallingInfo GetArrayIndexer(DSharpMethodBuilder method, ExpressionNode memberAccess, DSharpCompilerContext context)
        {
            if (context.TryResolveMember(memberAccess, out var result) &&
                result.MethodCallingInfo != null)
            {
                return result.MethodCallingInfo;
            }

            throw new DSharpCompilerException("Unable to resolve indexer", memberAccess);
        }
        private DSharpMethodCallingInfo GetArrayIndexer(DSharpMethodBuilder method, ArrayAccessExpressionNode arrayExpression, DSharpCompilerContext context)
        {
            if (arrayExpression.Array == null)
            {
                throw new ArgumentException($"Invalid expression: {arrayExpression}");
            }

            IDSharpMemberInfo? arrayType = arrayExpression.Array.GetExpressionType(Assembly, context);

            if (arrayType != null && arrayType.TryGetReturnType(out var memberType))
            {
                arrayType = memberType;
            }
            else if (arrayType is not IDSharpType)
            {
                throw new DSharpCompilerException($"Unable to get type of array expression", arrayExpression);
            }

            return context.FindIndexer(arrayExpression, method);
        }
        private IDSharpType CompileUnaryExpression(DSharpMethodBuilder method, DSharpBytecodeBuilder code, DSharpUnaryOperator unaryOperator, ExpressionNode expression, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            if (expression.GetExpressionType(Assembly, context) is not IDSharpType expressionType)
            {
                throw new InvalidOperationException($"Unable to compile binary operation. Unable to get type of left expression: {expression}");
            }

            bool compileExpression = true;

            if (!expressionType.CanPerformUnaryOperation(unaryOperator, out var @operator, out var outputType))
            {
                bool throwException = true;

                if (!expressionType.IsNumber() && unaryOperator == DSharpUnaryOperator.Not)
                {
                    var boolType = Assembly.BoolType;

                    try
                    {
                        CompileExpressionValueWithRequestedType(method, boolType, code, expression, ref settings, parentExpression, context);
                        throwException = false;
                        compileExpression = false;
                    }
                    catch
                    {
                    }
                }

                if (throwException)
                {
                    throw new InvalidOperationException($"Unable to perform {unaryOperator} operation with \"{expressionType}\": {expression}");
                }
            }

            if (unaryOperator == DSharpUnaryOperator.AddressOf)
            {
                context.CheckUnsafe(expression);

                var pointerType = Assembly.CreatePointer(expressionType);
                var pointerInfo = DSharpPointerType.Create(pointerType);

                DSharpMemberSearchResult memberSearchResult;

                try
                {
                    if (!context.TryResolveMember(expression, out memberSearchResult))
                    {
                        throw new DSharpCompilerException($"Unable to find member for getting it address", expression);
                    }
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException($"Unable to find member for getting it address", expression, error);
                }

                bool removeInstance = false;

                if (memberSearchResult.ParameterInfo != null)
                {
                    code.GetAddress(memberSearchResult.ParameterInfo);
                }
                else if (memberSearchResult.MemberInfo is IDSharpIndexerInfo pointerIndexer)
                {
                    var valueMember = CompileValueExpression(method, expression, ref settings, null, context);

                    if (pointerIndexer.PropertyType != valueMember)
                    {
                        throw new DSharpCompilerException($"Type that returned by pointer indexer \"{valueMember}\" not match to \"{pointerIndexer.PropertyType}\"", expression);
                    }
                    if (code.Instructions.Count > 2 &&
                            code.Instructions[^1] is DSharpBytecodeBuilder.OffsetCountInstruction popOffsetRepeatInstruction &&
                            code.Instructions[^2] is DSharpBytecodeBuilder.TypeInstruction readOnAddressInstruction &&
                            popOffsetRepeatInstruction.Operation == DSharpBytecodeOperation.PopOffsetRepeat &&
                            readOnAddressInstruction.Operation == DSharpBytecodeOperation.ReadOnAddress &&
                            popOffsetRepeatInstruction.Count == 4 && popOffsetRepeatInstruction.Offset == 1 &&
                            readOnAddressInstruction.MemberInfo == pointerInfo.ValueType)
                    {
                        code.Instructions.RemoveAt(code.Instructions.Count - 2);
                        var startAddMode = code.InstructionsAddMode;
                        var startInsertIndex = code.InstructionsInsertIndex;

                        code.InstructionsAddMode = DSharpBytecodeInstructionAddMode.Index;
                        code.InstructionsInsertIndex = code.Instructions.Count - 1;

                        code.New(pointerInfo.Constructor);

                        code.InstructionsAddMode = startAddMode;
                        code.InstructionsInsertIndex = startInsertIndex;

                        return pointerType;
                    }
                    else
                    {
                        throw new DSharpCompilerException($"Unable to compile getting address from pointer indexer", expression);
                    }
                }
                else
                {
                    var endPointMember = CompileEndPointMember(method, code, expression, null, (_, _) =>
                    {
                        throw new DSharpCompilerException($"Not null access in unavailable in current context", expression);
                    }, ref settings, context);

                    if (endPointMember is not IDSharpFieldInfo fieldToGettingAddress)
                    {
                        throw new DSharpCompilerException($"Getting address available only for variables, fields and pointer indexer, got \"{endPointMember}\"", expression);
                    }

                    removeInstance = !fieldToGettingAddress.IsStatic;
                    code.GetAddress(fieldToGettingAddress);
                }

                code.New(pointerInfo.Constructor);

                if (removeInstance)
                {
                    code.PopPreviousTwo();
                }
                else
                {
                    code.PopOffset(1);
                }


                return pointerType;
            }
            if (compileExpression)
            {
                CompileValueExpression(method, expression, ref settings, parentExpression, context);
            }
            if (unaryOperator == DSharpUnaryOperator.Dereference)
            {
                context.CheckUnsafe(expression);

                if (expressionType.GenericTemplate != Assembly.TypedPointerType)
                {
                    throw new DSharpCompilerException($"Dereference can be applied only for typed pointers, but type is \"{expressionType}\"", expression);
                }

                var pointerInfo = DSharpPointerType.Create(expressionType);
                bool startDisableAccessCheckValue = code.DisableAccessCheck;

                code.DisableAccessCheck = true;
                code.LoadPropertyOrField(pointerInfo.AddressField);
                code.DisableAccessCheck = startDisableAccessCheckValue;

                code.ReadOnAddress(pointerInfo.ValueType!);
                code.PopPreviousTwo();

                return pointerInfo.ValueType!;
            }
            if (@operator == null)
            {
                code.UnaryOperation(unaryOperator);
                return expressionType;
            }
            else
            {
                code.CallAuto(@operator.Method);
                code.PopOffset(1);
                return @operator.ReturnType;
            }
        }
        /// <summary>
        /// Compile binary expression. Firstly compiles left expression, then right expression turn.
        /// After all adds binary operator - standard or custom.
        /// This method automatically check expressions return type for logical operators.
        /// If operator was logical OR (||) or logical AND (&&) it skips right expression.
        /// Logical OR skip right expression if left value is <c>True</c>,
        /// logical AND skip right expression if left value is <c>False</c>
        /// </summary>
        /// <param name="method">Method that contains expressions</param>
        /// <param name="code">Bytecode builder for writing code</param>
        /// <param name="binaryExpression">Binary expression not compile</param>
        /// <param name="settings">Method compiling settings</param>
        /// <param name="parentExpression">Parent expression of specified binary expression</param>
        /// <param name="context">Compiling context</param>
        /// <returns>Type that returns by binary expression</returns>
        /// <exception cref="InvalidOperationException">Unable to compile binary operation. Unable to get type of left expression</exception>
        /// <exception cref="InvalidOperationException">Unable to compile binary operation. Unable to get type of right expression</exception>
        /// <exception cref="InvalidOperationException">Unable to perform operation</exception>
        private IDSharpType CompileBinaryExpression(DSharpMethodBuilder method, DSharpBytecodeBuilder code, BinaryExpressionNode binaryExpression, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            if (binaryExpression.Left == null)
            {
                throw new DSharpCompilerException($"Binary expression should contains left expression", binaryExpression);
            }
            if (binaryExpression.Right == null)
            {
                throw new DSharpCompilerException($"Binary expression should contains right expression", binaryExpression);
            }

            DSharpBytecodeBuilder.ReferenceInstruction? skipInstruction = null;
            IDSharpType leftExpressionType;
            IDSharpType rightExpressionType;

            if (binaryExpression.Operator == DSharpBinaryOperator.LogicalAnd ||
                binaryExpression.Operator == DSharpBinaryOperator.LogicalOr)
            {
                leftExpressionType = Assembly.BoolType;
                rightExpressionType = Assembly.BoolType;

                CompileExpressionValueWithRequestedType(method, Assembly.BoolType, code, binaryExpression.Left, ref settings, null, context);

                if (binaryExpression.Operator == DSharpBinaryOperator.LogicalAnd)
                {
                    skipInstruction = code.JumpIfFalse();
                }
                else
                {
                    skipInstruction = code.JumpIfTrue();
                }

                CompileExpressionValueWithRequestedType(method, Assembly.BoolType, code, binaryExpression.Right, ref settings, null, context);
            }
            else
            {
                return CompileBinaryExpression(method, code, binaryExpression.Operator, binaryExpression.Left, binaryExpression.Right, ref settings, null, context);
            }

            skipInstruction?.ReferencedInstruction = code.Empty();

            return leftExpressionType.GetNearestCommonType(rightExpressionType);

            List<IDSharpType> compiledExpressionTypes = [];
            Dictionary<ExpressionNode, DSharpBytecodeBuilder.ReferenceInstruction>? jumpInstructions = null;
            Dictionary<ExpressionNode, IDSharpType>? leftTypes = [];

            void AddSkipInstruction(ExpressionNode expression, DSharpBytecodeBuilder.ReferenceInstruction instruction)
            {
                jumpInstructions ??= [];
                jumpInstructions.Add(expression, instruction);
            }
            IDSharpType CompileExpressionWithOperator(ExpressionNode expression, DSharpBinaryOperator @operator, ref DSharpMethodCompileSettings settings)
            {
                if (IsLogicalMath(@operator))
                {
                    CompileExpressionValueWithRequestedType(method, Assembly.BoolType, code, expression, ref settings, null, context);
                    return Assembly.BoolType;
                }

                var valueMember = expression.GetExpressionType(Assembly, context);

                if (valueMember == null || !valueMember.TryGetTypeOrReturnType(out var valueType))
                {
                    throw new InvalidOperationException($"Unable to get type of side expression: {expression}");
                }

                CompileValueExpression(method, expression, ref settings, null, context);

                return valueType;
            }
            bool IsLogicalMath(DSharpBinaryOperator @operator)
            {
                return @operator == DSharpBinaryOperator.LogicalAnd ||
                       @operator == DSharpBinaryOperator.LogicalOr;
            }

            foreach (var pair in DSharpBinaryExpressionCompiler.Compile(binaryExpression))
            {
                if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.Default)
                {
                    if (pair.Left == null || pair.Right == null)
                    {
                        throw new InvalidOperationException($"Incomplete binary expression pair: left or right side of expression not provided: {binaryExpression}");
                    }

                    var startSkipInstruction = settings.SkipInstruction;
                    settings.SkipInstruction = null;
                    var valueType = CompileBinaryExpression(method, code, pair.Operator, pair.Left, pair.Right, ref settings, null, context);

                    if (settings.SkipInstruction != null)
                    {
                        AddSkipInstruction(pair.Left, settings.SkipInstruction);
                    }

                    settings.SkipInstruction = startSkipInstruction;
                    compiledExpressionTypes.Add(valueType);
                }
                else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.CompileLeftBeforeRight)
                {
                    if (pair.Left == null)
                    {
                        throw new InvalidOperationException($"Invalid pair: {pair.Type} requires provided left side of binary expression, but it was not provided: {binaryExpression}");
                    }

                    leftTypes ??= [];
                    var valueType = CompileExpressionWithOperator(pair.Left, pair.Operator, ref settings);

                    if (pair.Operator == DSharpBinaryOperator.LogicalAnd)
                    {
                        AddSkipInstruction(pair.Left, code.JumpIfFalse());
                    }
                    else if (pair.Operator == DSharpBinaryOperator.LogicalOr)
                    {
                        AddSkipInstruction(pair.Left, code.JumpIfTrue());
                    }

                    leftTypes.Add(pair.Left, valueType);
                    compiledExpressionTypes.Add(valueType);
                }
                else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.CompileLeftAfterRight)
                {
                    if (pair.Left == null)
                    {
                        throw new InvalidOperationException($"Invalid pair: {pair.Type} requires provided left side of binary expression, but it was not provided: {binaryExpression}");
                    }
                    if (leftTypes == null || !leftTypes.TryGetValue(pair.Left, out var valueType))
                    {
                        throw new InvalidOperationException($"Unable to get type of left side expression: {pair.Left}");
                    }

                    valueType = CompileBinaryExpression(method, code, pair.Operator, valueType, compiledExpressionTypes[^1], ref settings, null, context);

                    if (jumpInstructions != null && jumpInstructions.TryGetValue(pair.Left, out var jumpInstruction))
                    {
                        jumpInstruction.ReferencedInstruction = code.Empty();
                    }

                    compiledExpressionTypes.Add(valueType);
                }
                else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.PreviousAsLeft)
                {
                    if (pair.Right == null)
                    {
                        throw new InvalidOperationException($"Invalid pair: {pair.Type} requires provided right side of binary expression, but it was not provided: {binaryExpression}");
                    }

                    var leftType = compiledExpressionTypes[^1];
                    DSharpBytecodeBuilder.ReferenceInstruction? jumpInstruction = null;

                    if (IsLogicalMath(pair.Operator))
                    {
                        CastTypes(method, leftType, Assembly.BoolType, code, null, context);
                    }
                    if (pair.Operator == DSharpBinaryOperator.LogicalAnd)
                    {
                        jumpInstruction = code.JumpIfFalse();
                    }
                    else if (pair.Operator == DSharpBinaryOperator.LogicalOr)
                    {
                        jumpInstruction = code.JumpIfTrue();
                    }

                    var valueType = CompileExpressionWithOperator(pair.Right, pair.Operator, ref settings);

                    compiledExpressionTypes.Add(valueType);

                    valueType = CompileBinaryExpression(method, code, pair.Operator, leftType, valueType, ref settings, null, context);
                    jumpInstruction?.ReferencedInstruction = code.Empty();

                    compiledExpressionTypes.Add(valueType);
                }
                else if (pair.Type == DSharpBinaryExpressionCompiler.BinaryPairCompileType.WithPrevious)
                {
                    if (compiledExpressionTypes.Count < 2)
                    {
                        throw new InvalidOperationException($"Unable to compile \"{pair.Operator}\" binary operator with previous values because previous values count less then 2: {binaryExpression}");
                    }

                    var valueType = CompileBinaryExpression(method, code, pair.Operator, compiledExpressionTypes[^2], compiledExpressionTypes[^1], ref settings);
                    compiledExpressionTypes.Add(valueType);
                }
            }

            if (compiledExpressionTypes.Count == 0)
            {
                throw new InvalidOperationException($"Binary expression was not return any values: {binaryExpression}");
            }
            if (jumpInstructions != null && jumpInstructions.Count > 0)
            {
                var ending = code.Empty();

                foreach (var jump in jumpInstructions.Values)
                {
                    jump.ReferencedInstruction = ending;
                }
            }

            return compiledExpressionTypes[^1];
        }
        /// <summary>
        /// Compile binary expression. Firstly compiles left expression, then right expression turn.
        /// After all adds binary operator - standard or custom.
        /// This method automatically check expressions return type for logical operators.
        /// If operator was logical OR (||) or logical AND (&&) it skips right expression.
        /// Logical OR skip right expression if left value is <c>True</c>,
        /// logical AND skip right expression if left value is <c>False</c>
        /// </summary>
        /// <param name="method">Method that contains expressions</param>
        /// <param name="code">Bytecode builder for writing code</param>
        /// <param name="binaryOperator">Binary operator for compiling</param>
        /// <param name="left">Left expression of operation</param>
        /// <param name="right">Right expression of operation</param>
        /// <param name="settings">Method compiling settings</param>
        /// <param name="parentExpression">Parent expression of specified binary expression</param>
        /// <param name="context">Compiling context</param>
        /// <returns>Type that returns by binary expression</returns>
        /// <exception cref="InvalidOperationException">Unable to compile binary operation. Unable to get type of left expression</exception>
        /// <exception cref="InvalidOperationException">Unable to compile binary operation. Unable to get type of right expression</exception>
        /// <exception cref="InvalidOperationException">Unable to perform operation</exception>
        private IDSharpType CompileBinaryExpression(DSharpMethodBuilder method, DSharpBytecodeBuilder code, DSharpBinaryOperator binaryOperator, ExpressionNode left, ExpressionNode right, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            if (left.GetExpressionType(Assembly, context) is not IDSharpType leftType)
            {
                throw new InvalidOperationException($"Unable to compile binary operation. Unable to get type of left expression: {left}");
            }
            if (right.GetExpressionType(Assembly, context) is not IDSharpType rightType)
            {
                throw new InvalidOperationException($"Unable to compile binary operation. Unable to get type of right expression: {right}");
            }

            DSharpMemberSearchResult? leftMemberResult = null;
            DSharpMemberSearchResult? rightMemberResult = null;

            try
            {
                if (context.TryResolveMember(left, out var leftResolvedMember))
                {
                    leftMemberResult = leftResolvedMember;
                }
                if (context.TryResolveMember(right, out var rightResolvedMember))
                {
                    rightMemberResult = rightResolvedMember;
                }
            }
            catch
            {
            }

            if (leftMemberResult != null && rightMemberResult != null &&
                (leftMemberResult.Value.ParameterInfo != null && rightMemberResult.Value.ParameterInfo != null ||
                 leftMemberResult.Value.ParameterInfo != null && rightMemberResult.Value.MemberInfo is IDSharpFieldInfo ||
                 leftMemberResult.Value.MemberInfo is IDSharpFieldInfo && rightMemberResult.Value.ParameterInfo != null ||
                 leftMemberResult.Value.MemberInfo is IDSharpFieldInfo && rightMemberResult.Value.MemberInfo is IDSharpFieldInfo))
            {
                var leftMember = leftMemberResult.Value;
                var rightMember = rightMemberResult.Value;
                var leftReturnType = leftMember.GetReturnType(Assembly);
                var rightReturnType = rightMember.GetReturnType(Assembly);

                if (leftReturnType.IsNumber(true) && rightReturnType.IsNumber(true))
                {
                    bool isCompiled = false;

                    if (leftMember.ParameterInfo != null &&
                        rightMember.ParameterInfo != null)
                    {
                        code.BinaryOperation(binaryOperator, leftMember.ParameterInfo, rightMember.ParameterInfo);
                        isCompiled = true;
                    }
                    else if (leftMember.MemberInfo is IDSharpFieldInfo leftField &&
                             rightMember.MemberInfo is IDSharpFieldInfo rightField)
                    {
                        isCompiled = true;
                        int popInstanceCount = 0;

                        if (!leftField.IsStatic)
                        {
                            var leftEndMember = CompileEndPointMember(method, code, left, null, ref settings, context);

                            if (leftEndMember is not IDSharpFieldInfo field)
                            {
                                throw new DSharpCompilerException($"Left operand expression return unexpected member \"{leftEndMember}\" when field was expected", left);
                            }

                            leftField = field;
                            popInstanceCount++;
                        }
                        if (!rightField.IsStatic)
                        {
                            var rightEndMember = CompileEndPointMember(method, code, right, null, ref settings, context);

                            if (rightEndMember is not IDSharpFieldInfo field)
                            {
                                throw new DSharpCompilerException($"Right operand expression return unexpected member \"{rightEndMember}\" when field was expected", right);
                            }

                            rightField = field;
                            popInstanceCount++;
                        }

                        code.BinaryOperation(binaryOperator, leftField, rightField);

                        if (popInstanceCount > 0)
                        {
                            code.PopOffsetRepeat(1, popInstanceCount);
                        }
                    }
                    else if (leftMember.ParameterInfo != null &&
                             rightMember.MemberInfo is IDSharpFieldInfo rightSideField)
                    {
                        isCompiled = true;
                        bool removeInstance = false;

                        if (!rightSideField.IsStatic)
                        {
                            var rightEndMember = CompileEndPointMember(method, code, right, null, ref settings, context);

                            if (rightEndMember is not IDSharpFieldInfo field)
                            {
                                throw new DSharpCompilerException($"Right operand expression return unexpected member \"{rightEndMember}\" when field was expected", right);
                            }

                            rightSideField = field;
                            removeInstance = true;
                        }

                        code.BinaryOperation(binaryOperator, leftMember.ParameterInfo, rightSideField);

                        if (removeInstance)
                        {
                            code.PopOffset(1);
                        }
                    }
                    else if (leftMember.MemberInfo is IDSharpFieldInfo leftSideField &&
                             rightMember.ParameterInfo != null)
                    {
                        isCompiled = true;
                        bool removeInstance = false;

                        if (!leftSideField.IsStatic)
                        {
                            var leftEndMember = CompileEndPointMember(method, code, left, null, ref settings, context);

                            if (leftEndMember is not IDSharpFieldInfo field)
                            {
                                throw new DSharpCompilerException($"Left operand expression return unexpected member \"{leftEndMember}\" when field was expected", left);
                            }

                            leftSideField = field;
                            removeInstance = true;
                        }

                        code.BinaryOperation(binaryOperator, leftSideField, rightMember.ParameterInfo);

                        if (removeInstance)
                        {
                            code.PopOffset(1);
                        }
                    }

                    if (isCompiled)
                    {
                        if (binaryOperator.IsLogical())
                        {
                            return Assembly.BoolType;
                        }

                        return leftReturnType.GetBigger(rightReturnType);
                    }
                }
            }

            IDSharpType? requestedType = null;

            if (binaryOperator == DSharpBinaryOperator.LogicalAnd ||
                binaryOperator == DSharpBinaryOperator.LogicalOr)
            {
                requestedType = Assembly.BoolType;
            }

            void CompileExpression(ExpressionNode expression, ref DSharpMethodCompileSettings settings)
            {
                if (requestedType != null)
                {
                    CompileExpressionValueWithRequestedType(method, requestedType, code, expression, ref settings, parentExpression, context);
                }
                else
                {
                    CompileValueExpression(method, expression, ref settings, parentExpression, context);
                }
            }

            DSharpBytecodeBuilder.ReferenceInstruction? skipInstruction = null;

            CompileExpression(left, ref settings);

            if (binaryOperator == DSharpBinaryOperator.LogicalAnd)
            {
                skipInstruction = code.JumpIfFalse();
            }
            else if (binaryOperator == DSharpBinaryOperator.LogicalOr)
            {
                skipInstruction = code.JumpIfTrue();
            }

            CompileExpression(right, ref settings);

            IDSharpType resultType;

            try
            {
                resultType = CompileBinaryExpression(method, code, binaryOperator, leftType, rightType, ref settings, parentExpression, context);
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Unable to compile {(DSharpTokenType)binaryOperator} binary operation. Left: {left}. Right: {right}", error);
            }

            skipInstruction?.ReferencedInstruction = code.Empty();

            return resultType;
        }
        private IDSharpType CompileBinaryExpression(DSharpMethodBuilder method, DSharpBytecodeBuilder code, DSharpBinaryOperator binaryOperator, IDSharpType leftType, IDSharpType rightType, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            if (!leftType.CanPerformBinaryOperation(rightType, binaryOperator, out var @operator))
            {
                throw new InvalidOperationException($"Unable to perform {binaryOperator} operation with \"{leftType}\" and \"{rightType}\"");
            }

            IDSharpType GetResultType(IDSharpType operatorOutputType)
            {
                if (binaryOperator.IsLogical() &&
                    operatorOutputType != Assembly.BoolType)
                {
                    CastTypes(method, operatorOutputType, Assembly.BoolType, code, parentExpression, context);
                    return Assembly.BoolType;
                }

                return operatorOutputType;
            }

            if (@operator == null)
            {
                if (!leftType.IsValueType() &&
                    !rightType.IsValueType() &&
                    (binaryOperator == DSharpBinaryOperator.LogicalEquals ||
                    binaryOperator == DSharpBinaryOperator.LogicalNotEquals))
                {
                    code.Call(Assembly.ObjectTypeInfo.EqualsMethod);

                    if (binaryOperator == DSharpBinaryOperator.LogicalNotEquals)
                    {
                        code.Not();
                    }
                }
                else
                {
                    code.BinaryOperation(binaryOperator);
                }

                code.PopPreviousTwo();

                if (binaryOperator.IsLogical())
                {
                    return Assembly.BoolType;
                }

                return leftType;
            }
            else
            {
                code.CallAuto(@operator.Method);
                code.PopPreviousTwo();
            }

            return GetResultType(@operator.ReturnType);
        }
        private IDSharpMemberInfo? CompileExpressionValueWithRequestedType(DSharpMethodBuilder method, IDSharpType requestedType, DSharpBytecodeBuilder code, ExpressionNode expression, ref DSharpMethodCompileSettings settings, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            var originalTypeResolver = context.TypeResolver;
            context.TypeResolver = obj =>
            {
                if (obj == null || obj == expression &&
                    obj is not BinaryExpressionNode)
                {
                    return requestedType;
                }

                return originalTypeResolver?.Invoke(obj);
            };

            var expressionType = expression.GetRealExpressionType(Assembly, context, requestedType);
            IDSharpMemberInfo? result = null;

            if (requestedType.IsNumber() &&
                expression.TrySimplifyToLiteral(out var literalExpression) &&
                literalExpression.TryCastTo(requestedType, out var castedValue))
            {
                code.Push(castedValue);
                return null;
            }
            else
            {
                result = CompileValueExpression(method, expression, requestedType, ref settings, parentExpression, context);
            }

            try
            {
                CastTypes(method, expressionType, requestedType, code, parentExpression, context);
            }
            catch (Exception error)
            {
                throw new DSharpCompilerException($"Unable to cast \"{expressionType}\" to \"{requestedType}\"", expression, error);
            }

            return result;
        }
        private DSharpCastAvailability CastTypes(DSharpMethodBuilder method, IDSharpType targetType, IDSharpType requestedType, DSharpBytecodeBuilder code, ExpressionNode? parentExpression = null, DSharpCompilerContext context = default)
        {
            if (requestedType == targetType)
            {
                return DSharpCastAvailability.No;
            }

            var castAvailability = targetType.CanCastTo(requestedType, out var @operator);

            if (castAvailability == DSharpCastAvailability.Explicit && parentExpression is not CastExpressionNode)
            {
                throw new DSharpCompilerException($"An explicit cast is required. Current value type is \"{targetType}\", but requires \"{requestedType}\"", parentExpression);
            }
            if (castAvailability == DSharpCastAvailability.No)
            {
                throw new DSharpCompilerException($"Unable to cast \"{targetType}\" to \"{requestedType}\"", parentExpression);
            }
            if (requestedType == Assembly.PointerType ||
                requestedType.GenericTemplate == Assembly.TypedPointerType)
            {
                context.CheckUnsafe(parentExpression);
            }
            if (targetType.GenericTemplate == Assembly.TypedPointerType &&
                requestedType.GenericTemplate == Assembly.TypedPointerType)
            {
                var targetPointer = DSharpPointerType.Create(targetType);
                var destinationPointer = DSharpPointerType.Create(requestedType);
                var startDisableAccessCheck = code.DisableAccessCheck;
                code.DisableAccessCheck = true;
                code.LoadPropertyOrField(targetPointer.AddressField);
                code.DisableAccessCheck = startDisableAccessCheck;
                code.New(destinationPointer.Constructor);
                code.PopPreviousTwo();

                return DSharpCastAvailability.Explicit;
            }
            if (@operator == null)
            {
                if (castAvailability == DSharpCastAvailability.Implicit)
                {
                    if (targetType.IsValueType() && !requestedType.IsValueType())
                    {
                        code.Box();
                    }
                    if (!(DSharpBuildInTypes.TryGetInfo(targetType, out var targetTypeInfo) &&
                        targetTypeInfo.IsNumber() &&
                        DSharpBuildInTypes.TryGetInfo(requestedType, out var requestedTypeInfo) &&
                        requestedTypeInfo.IsNumber() &&
                        targetTypeInfo.IsPointFloating() != requestedTypeInfo.IsPointFloating()))
                    {
                        return DSharpCastAvailability.Implicit;
                    }
                }

                code.Cast(requestedType);
            }
            else
            {
                code.CallAuto(@operator.Method);
                code.PopOffset(1);
            }

            return DSharpCastAvailability.Explicit;
        }

        #endregion

        #region Compiling

        private bool CompileDirectDelegateCalling(DSharpMethodBuilder method, DSharpBytecodeBuilder code, CallExpressionNode expression, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context, [NotNullWhen(true)] out IDSharpMethodInfo? invokeMethod)
        {
            invokeMethod = null;

            if (expression.Callee == null)
            {
                return false;
            }

            var callExpressionType = expression.Callee.GetRealExpressionType(Assembly, context);

            if (callExpressionType.ObjectType != DSharpObjectType.Delegate)
            {
                return false;
            }

            var delegateInfo = DSharpCustomDelegateType.Create(callExpressionType);
            var callingInfo = context.CreateCallingInfo(delegateInfo.InvokeMethod, expression.Arguments, out _);

            if (callingInfo == null)
            {
                return false;
            }

            CompileValueExpression(method, expression.Callee, ref settings, null, context);
            var outputParameters = CompileParameterExpressions(method, callingInfo, expression, expression.Arguments, ref settings, context);

            code.Call(delegateInfo.InvokeMethod);

            CompileRemoveParametersAfterCalling(method, code, callingInfo, outputParameters, expression, true, ref settings, context);

            invokeMethod = delegateInfo.InvokeMethod;

            return true;
        }
        private DSharpCustomDelegateType CompileDelegate(DelegateExpressionNode delegateExpression, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context, out DSharpCompilerMethodScope.CaptureInfo closure, out DSharpMethodBuilder delegateMethod)
        {
            if (delegateExpression.Body == null)
            {
                throw new DSharpCompilerException("Delegate should contains body", delegateExpression);
            }
            if (context.Scope == null ||
                !context.Scope.TryGetDelegate(delegateExpression, out var closureScope, out delegateMethod!))
            {
                throw new DSharpCompilerException("Unable to find method for delegate", delegateExpression);
            }
            if (closureScope.Closure == null)
            {
                throw new DSharpCompilerException("Delegate requires closure, but it not created", delegateExpression);
            }

            closure = closureScope.Closure;

            if (closure.CompiledDelegatesInfo.TryGetValue(delegateExpression, out var compiledDelegateInfo))
            {
                closure = compiledDelegateInfo.Closure;
                delegateMethod = compiledDelegateInfo.DelegateMethod;

                return compiledDelegateInfo.DelegateInfo;
            }

            var requestedType = context.TypeResolver?.Invoke(delegateExpression);
            var delegateType = delegateExpression.GetRealExpressionType(Assembly, context);

            if (delegateType.ObjectType != DSharpObjectType.Delegate)
            {
                throw new DSharpCompilerException($"Invalid type was detected for delegate expression: \"{delegateType}\"", delegateExpression);
            }

            DSharpCompilerContext localFunctionContext = new(context, delegateMethod);

            if (localFunctionContext.Scope is DSharpCompilerMethodScope localFunctionScope)
            {
                localFunctionScope.Clear(false);
                localFunctionScope.IsRoot = true;
            }

            var delegateInfo = DSharpCustomDelegateType.Create(delegateType);
            var invokeMethod = delegateInfo.InvokeMethod;
            var invokeParameters = invokeMethod.Parameters;
            delegateMethod.ReturnType = invokeMethod.ReturnType != null ? Assembly.GetTypeToken(invokeMethod.ReturnType) : null;

            for (int i = 0; i < invokeParameters.Count; i++)
            {
                var invokeParameter = invokeParameters[i];
                DSharpMethodBuilderParameter parameter;

                if (i < delegateMethod.Parameters.Count)
                {
                    parameter = delegateMethod.Parameters[i];
                }
                else
                {
                    parameter = new(Assembly);
                    delegateMethod.Parameters.Add(parameter);
                }

                parameter.Name = delegateExpression.Parameters[i].Name;
                parameter.Mode = invokeParameter.Mode;
                parameter.Type = Assembly.GetTypeToken(invokeParameter.Type);
            }

            CompileMethod(delegateMethod, delegateExpression.Body, settings, localFunctionContext);
            closure.CompiledDelegatesInfo.Add(delegateExpression, new(delegateExpression, closureScope.Closure, delegateInfo, delegateMethod));

            return delegateInfo;
        }
        private void CompileTypeInfoCreating(DSharpBytecodeBuilder code, IDSharpType type)
        {
            code.LoadTypeInformation(type);
            code.Call(Assembly.RuntimeHelperType.CreateTypeMethod);
            code.PopOffset(1);
        }

        private IDSharpMemberInfo? CompileMemberAccessExpression(DSharpMethodBuilder method, MemberAccessExpressionNode memberAccessExpression, MemberAccessExpressionEndPointHandler endPointHandler, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default)
        {
            return CompileMemberAccessExpression(method, memberAccessExpression, endPointHandler, null, ref settings, context);
        }
        private IDSharpMemberInfo? CompileMemberAccessExpression(DSharpMethodBuilder method, MemberAccessExpressionNode memberAccessExpression, MemberAccessExpressionEndPointHandler endPointHandler, InstructionHandler<DSharpBytecodeBuilder.Instruction>? skipHandler, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default)
        {
            var startDoNotCompileEndPointMemberValue = settings.DoNotCompileEndPointMember;
            settings.DoNotCompileEndPointMember = false;

            var currentMemberAccess = memberAccessExpression;
            var code = method.GetBytecodeBuilder();
            ExpressionNode? previousTarget = null;
            IDSharpMemberInfo? currentMember = context.CurrentMember;
            bool previousIsThis = false;
            bool canUseThis = true;
            bool canUseBase = true;
            bool lastAccessedAsLocalMember = false;
            bool currentMemberExtractedFromNullable = false;
            List<DSharpBytecodeBuilder.ReferenceInstruction> skipInstructions = [];

            void CheckPointerAccessAvailability(MemberAccessExpressionNode node, bool canAccess, string message = "current expression")
            {
                bool isPointer = node.AccessMode == DSharpMemberAccessMode.Pointer;

                if ((isPointer ||
                    node.AccessMode == DSharpMemberAccessMode.NotNullReference) &&
                    !canAccess)
                {
                    throw new DSharpCompilerException($"Access through {(isPointer ? "pointer" : "not null validation")} is not available for {message}", node);
                }
            }
            void CheckAccess(DSharpMemberAccessMode mode, IDSharpMemberInfo? member = null)
            {
                var currentMember = member ?? context.CurrentMember;

                if (currentMember == null ||
                    previousTarget == null ||
                    !currentMember.TryGetTypeOrReturnType(out var memberType))
                {
                    return;
                }
                if (memberType.GenericTemplate == Assembly.TypedPointerType)
                {
                    if (mode != DSharpMemberAccessMode.Pointer)
                    {
                        throw new DSharpCompilerException($"Can not to access through pointer as reference", previousTarget);
                    }

                    return;
                }
            }
            IDSharpType CompileAccessThroughPointer(IDSharpMemberInfo? member = null)
            {
                var currentMember = member ?? context.CurrentMember;

                if (currentMember == null ||
                    !currentMember.TryGetTypeOrReturnType(out var memberType))
                {
                    throw new DSharpCompilerException("Unable to get member type", currentMemberAccess);
                }
                if (memberType.GenericTemplate != Assembly.TypedPointerType)
                {
                    throw new DSharpCompilerException("Access through pointer can be applied only for typed pointers", currentMemberAccess);
                }

                var pointerInfo = DSharpPointerType.Create(memberType);

                code.LoadPropertyOrField(pointerInfo.AddressField);
                code.MakeObject(pointerInfo.ValueType!);
                code.PopPreviousTwo();

                if (member == null)
                {
                    context = new(context, pointerInfo.ValueType!);
                }

                return pointerInfo.ValueType!;
            }

            while (true)
            {
                IDSharpMemberInfo currentType;
                bool currentIsBase = false;
                bool currentIsThis = false;
                bool accessedAsLocalMember = false;
                currentMemberExtractedFromNullable = false;

                IDSharpMemberInfo CompileNotNull(IDSharpMemberInfo member, ref bool extractedType)
                {
                    if (member.TryGetTypeOrReturnType(out var memberReturnType))
                    {
                        if (!memberReturnType.IsValueType())
                        {
                            code.Push(null);
                            code.Equals();
                            var skip = code.JumpIfFalse();
                            code.PopRepeat(previousTarget != null ? 4 : 3); // equals + push(null) + value +- previousValue
                            code.Push(null);
                            var skipToEnd = code.Jump();
                            skipInstructions.Add(skipToEnd);
                            skip.ReferencedInstruction = code.PopRepeat(2);
                        }
                        else if (memberReturnType.GenericTemplate == Assembly.NullableType)
                        {
                            var nullableInfo = DSharpNullableType.Create(memberReturnType);
                            code.LoadPropertyOrField(nullableInfo.HasValueProperty);
                            var skip = code.JumpIfTrue();
                            code.PopRepeat(previousTarget != null ? 3 : 2);
                            code.Push(null);
                            var skipToEnd = code.Jump();
                            skipInstructions.Add(skipToEnd);
                            skip.ReferencedInstruction = code.Pop();
                            code.LoadPropertyOrField(nullableInfo.ValueProperty);
                            code.PopOffset(1);

                            extractedType = true;

                            return nullableInfo.MemberType;
                        }
                        else
                        {
                            CheckPointerAccessAvailability(currentMemberAccess, false);
                        }

                    }

                    return member;
                }

                if (currentMember is IDSharpType previousType)
                {
                    CheckPointerAccessAvailability(currentMemberAccess, !previousType.IsStatic, $"accessing to member of static type \"{previousType}\"");
                }
                if (currentMemberAccess.Target is ThisExpressionNode thisExpression)
                {
                    var declaringType = method.DeclaringType;

                    if (context.Scope != null &&
                        context.Scope.TryGetClosure(out var closure) &&
                        closure.OriginalType != null)
                    {
                        declaringType = closure.OriginalType;
                    }
                    if (declaringType == null)
                    {
                        throw new DSharpCompilerException($"Unable to use \"this\" in method that do not have declaring type", thisExpression);
                    }
                    if (!canUseThis)
                    {
                        context.ThrowThisIsUnavailable(thisExpression);
                    }

                    CheckPointerAccessAvailability(currentMemberAccess, false);
                    currentType = declaringType;
                    currentMember = declaringType;
                    previousIsThis = true;
                    currentIsThis = true;
                }
                else if (currentMemberAccess.Target is BaseExpressionNode baseExpression)
                {
                    var declaringType = context.CurrentMember;

                    if (context.Scope != null &&
                        context.Scope.TryGetClosure(out var closure) &&
                        closure.OriginalType != null)
                    {
                        declaringType = closure.OriginalType;
                    }
                    if (declaringType == null || !canUseBase)
                    {
                        context.ThrowBaseIsUnavailable(baseExpression);
                    }
                    if (!declaringType.TryGetBase(out var baseType))
                    {
                        context.ThrowBaseIsUnavailable(baseExpression);
                    }

                    CheckPointerAccessAvailability(currentMemberAccess, false);
                    currentIsBase = true;
                    currentType = baseType ?? method.Assembly.ObjectType;
                    currentMember = currentType;
                    settings.NextNonVirtualizedAccess = true;
                }
                else if (!previousIsThis && !settings.NextNonVirtualizedAccess &&
                         currentMemberAccess.Target is IdentifierExpressionNode identifier &&
                         identifier.TryGetLocalMember(context, out var localMember))
                {
                    currentType = localMember.Type;
                    lastAccessedAsLocalMember = true;
                    accessedAsLocalMember = true;

                    code.LoadLocal(localMember);

                    if (currentMemberAccess.AccessMode == DSharpMemberAccessMode.NotNullReference)
                    {
                        currentType = CompileNotNull(localMember.Type, ref currentMemberExtractedFromNullable);
                    }

                    CheckAccess(currentMemberAccess.AccessMode, currentType);

                    if (currentMemberAccess.Member is MemberAccessExpressionNode &&
                        currentMemberAccess.AccessMode == DSharpMemberAccessMode.Pointer)
                    {
                        currentType = CompileAccessThroughPointer(currentType);
                    }
                }
                else
                {
                    bool previousTargetRemoved = false;

                    CheckAccess(currentMemberAccess.AccessMode);

                    if (currentMemberAccess.Member is MemberAccessExpressionNode &&
                        currentMemberAccess.AccessMode == DSharpMemberAccessMode.Pointer)
                    {
                        CompileAccessThroughPointer();
                    }

                    IDSharpMemberInfo? expressionMember = CompileValueExpression(method, currentMemberAccess.Target!, ref settings, previousTarget, context)
                        ?? throw new InvalidOperationException($"Unable to get type of expression: {currentMemberAccess.Target}");

                    if (currentMemberAccess.AccessMode == DSharpMemberAccessMode.NotNullReference)
                    {
                        expressionMember = CompileNotNull(expressionMember, ref currentMemberExtractedFromNullable);
                    }

                    if (settings.NextNonVirtualizedAccess &&
                        expressionMember.DeclaringType != context.CurrentMember)
                    {
                        throw new InvalidOperationException($"Unable to find \"{currentMemberAccess.Target}\" at \"{context.CurrentMember}\"");
                    }

                    if (!previousTargetRemoved && previousTarget != null &&
                        currentMember is not IDSharpType)
                    {
                        code.PopOffset(1);
                    }

                    currentMember = expressionMember;
                    bool expressionMemberSetted = false;

                    CheckPointerAccessAvailability(currentMemberAccess, !expressionMember.IsStatic, $"accessing to member from static \"{expressionMember}\"");

                    if (settings.LastMethodCallingInfo?.TryGetValue(currentMemberAccess.Target!, out var callingInfo) == true &&
                        callingInfo.GenericParameters.Count > 0 &&
                        callingInfo.Callable.ReturnType != null)
                    {
                        expressionMember = callingInfo.GetReturnType(Assembly)
                            ?? expressionMember;
                    }
                    if (!expressionMemberSetted &&
                        expressionMember is not IDSharpType &&
                        expressionMember.TryGetReturnType(out var expressionMemberType))
                    {
                        expressionMember = expressionMemberType;
                    }

                    settings.NextNonVirtualizedAccess = false;
                    currentType = expressionMember;
                }

                canUseThis = false;

                if (!currentIsThis)
                {
                    previousIsThis = false;
                }
                if (!currentIsBase)
                {
                    canUseBase = false;
                }
                if (!accessedAsLocalMember)
                {
                    lastAccessedAsLocalMember = false;
                }

                context = new(context, currentType);
                //context.CurrentMember = currentType;
                previousTarget = currentMemberAccess.Target;

                if (currentMemberAccess.Member is not MemberAccessExpressionNode nextMemberAccess)
                {
                    break;
                }

                currentMemberAccess = nextMemberAccess;
            }

            if (currentMemberAccess.Member == null)
            {
                throw new InvalidOperationException($"Incomplete expression: {currentMemberAccess}");
            }

            CheckAccess(currentMemberAccess.AccessMode);

            if (currentMemberAccess.AccessMode == DSharpMemberAccessMode.Pointer)
            {
                CompileAccessThroughPointer();
            }

            IDSharpMemberInfo? result = endPointHandler(previousTarget, currentMemberAccess.Member, ref settings, context);

            if (skipInstructions.Count > 0)
            {
                DSharpBytecodeBuilder.Instruction? endingInstruction = null;

                if (result != null &&
                    result.TryGetTypeOrReturnType(out var resultType) &&
                    !startDoNotCompileEndPointMemberValue)
                {
                    DSharpNullableType? nullableType = null;

                    if (resultType.GenericTemplate == Assembly.NullableType)
                    {
                        nullableType = DSharpNullableType.Create(resultType);
                    }
                    else if (resultType.IsValueType())
                    {
                        nullableType = DSharpNullableType.Create(Assembly.CreateNullable(resultType));
                    }
                    if (nullableType != null)
                    {
                        result = nullableType.Type;
                        code.Push(true);
                        code.New(nullableType.Constructor);
                        code.PopPreviousTwo();

                        var skip = code.Jump();
                        code.Push(false);
                        code.New(nullableType.Constructor);
                        code.PopPreviousTwo();
                        skip.ReferencedInstruction = code.Empty();
                    }
                }

                endingInstruction ??= code.Empty();

                foreach (var skipInstruction in skipInstructions)
                {
                    skipInstruction.ReferencedInstruction = endingInstruction;
                }

                skipHandler?.Invoke(endingInstruction);
            }

            settings.DoNotCompileEndPointMember = startDoNotCompileEndPointMemberValue;

            if (result != null && result.IsStatic &&
                (result is IDSharpMethodInfo resultMethod && !resultMethod.IsExtension) &&
                (currentMember is not IDSharpType ||
                previousTarget is ThisExpressionNode ||
                previousTarget is BaseExpressionNode))
            {
                throw new InvalidOperationException($"Unable to access to static member \"{result}\" through instance, use full path to access it: {currentMemberAccess.Member}");
            }
            if (result != null && !result.IsStatic &&
                result is not IDSharpType &&
                !lastAccessedAsLocalMember &&
                currentMember is IDSharpType &&
                !currentMemberExtractedFromNullable &&
                previousTarget is not IdentifierExpressionNode &&
                previousTarget is not ThisExpressionNode &&
                previousTarget is not BaseExpressionNode &&
                previousTarget is not ArrayAccessExpressionNode &&
                previousTarget is not ParenContainedExpressionNode &&
                previousTarget is not TypeOfExpressionNode &&
                previousTarget is not NameOfExpressionNode &&
                previousTarget is not LiteralExpressionNode &&
                previousTarget is not SizeOfExpressionNode)
            {
                throw new InvalidOperationException($"Unable to access to non static member \"{result}\" without object instance: {currentMemberAccess.Member}");
            }

            return result;
        }
        private IDSharpMemberInfo? CompileUnaryAssignmentExpressionOperation(DSharpMethodBuilder method, DSharpBytecodeBuilder code, ExpressionNode expression, DSharpUnaryOperator @operator, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default, bool popLast = true)
        {
            IDSharpType expressionType;

            try
            {
                var expressionMember = expression.GetExpressionType(Assembly, context);

                if (expressionMember == null || !expressionMember.TryGetTypeOrReturnType(out expressionType!))
                {
                    throw new DSharpCompilerException($"Unable to find type of expression", expression);
                }
            }
            catch (Exception error)
            {
                throw new DSharpCompilerException($"Unable to find type of expression", expression, error);
            }

            if (!expressionType.CanPerformUnaryOperation(@operator, out var unaryOperator, out var returnType))
            {
                throw new DSharpCompilerException($"\"{@operator}\" operator is can not be applied for type \"{expressionType}\"", expression);
            }

            void AddOperator()
            {
                if (unaryOperator != null)
                {
                    code.Call(unaryOperator.Method, DSharpMethodCallingType.Default);
                }
                else
                {
                    code.UnaryOperation(@operator);
                }
            }

            if (expression is IdentifierExpressionNode identifier &&
                (context.Scope == null ||
                !context.Scope.TryGetCapturedVariable(identifier, out _, out _)))
            {
                var localName = identifier.GetName(false);

                if (context.TryResolveVariable(localName, out var variable))
                {
                    if (unaryOperator == null && expressionType.IsNumber(true))
                    {
                        code.UnaryOperation(@operator, variable, !popLast);
                        settings.LastOperationIsReturnsValue |= !popLast;

                        return null;
                    }

                    code.LoadLocal(variable);
                    AddOperator();
                    code.StoreLocal(variable);

                    if (popLast)
                    {
                        code.Pop();
                    }
                    else
                    {
                        settings.LastOperationIsReturnsValue = true;
                    }

                    return null;
                }
            }

            var member = CompileEndPointMember(method, code, expression, null, ref settings, context)
                ?? throw new ArgumentException($"Unable to find member: {expression}", nameof(expression));

            if (member is IDSharpFieldInfo field && unaryOperator == null && expressionType.IsNumber(true))
            {
                code.UnaryOperation(@operator, field, !popLast);

                if (!field.IsStatic)
                {
                    if (popLast)
                    {
                        code.Pop();
                    }
                    else
                    {
                        code.PopOffset(1);
                    }
                }

                return member;
            }

            code.LoadPropertyOrField(member, settings.NextNonVirtualizedAccess);

            settings.NextNonVirtualizedAccess = false;
            AddOperator();
            //CompileEndPointMember(method, code, expression, null, ref settings, context);
            code.StorePropertyOrField(member, settings.NextNonVirtualizedAccess);
            settings.NextNonVirtualizedAccess = false;

            if (popLast)
            {
                if (member.IsStatic)
                {
                    code.Pop();
                }
                else
                {
                    code.PopRepeat(2);
                }
            }
            else if (!member.IsStatic)
            {
                code.PopOffset(1);
            }

            return member;
        }
        private void PrecompileParameters(DSharpMethodBuilder method, IList<ExpressionNode> expressions, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
        }
        private Dictionary<int, DSharpMemberSearchResult>? CompileParameterExpressions(DSharpMethodBuilder method, DSharpMethodCallingInfo calledMethodInfo, ExpressionNode parent, IList<ExpressionNode> expressions, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            var code = method.GetBytecodeBuilder();
            Dictionary<int, DSharpMemberSearchResult>? outputParameters = null;
            var calledMethod = calledMethodInfo.Callable;
            var argsContext = GetContext(context, method);
            argsContext.ParentExpression = parent;
            IDSharpType[] replacedParameterTypes = calledMethodInfo.GetCallingParameterTypes();
            var parameters = calledMethod.Parameters;
            int parametersOffset = 0;

            if (parameters.Count - 1 == expressions.Count &&
                parameters[0].Mode == DSharpMethodParameterMode.This)
            {
                parametersOffset = 1;
            }

            void CompileArgument(int index, ExpressionNode? expression, ref DSharpMethodCompileSettings settings)
            {
                var parameterType = replacedParameterTypes[index];

                if (expression == null)
                {
                    if (index >= parameters.Count)
                    {
                        throw new DSharpCompilerException("Parameter expression cannot be null for \"params\"", parent);
                    }

                    var currentParameter = parameters[index];

                    if (currentParameter.DefaultValue == null)
                    {
                        throw new DSharpCompilerException($"Parameter \"{currentParameter}\" requires value", parent);
                    }

                    var defaultValue = currentParameter.DefaultValue;

                    if (defaultValue.LiteralValue != null)
                    {
                        code.Push(defaultValue.LiteralValue.Value);
                    }
                    else if (defaultValue.IsMethodAsDelegate)
                    {
                        if (defaultValue.Member is not IDSharpMethodInfo method)
                        {
                            throw new DSharpCompilerException("Delegate value requires method", parent);
                        }
                        if (!method.SameSignatureToDelegate(currentParameter.Type))
                        {
                            throw new DSharpCompilerException("Delegate type not match to method", parent);
                        }

                        var delegateInfo = DSharpCustomDelegateType.Create(currentParameter.Type);

                        code.LoadMethodInformation(method);
                        code.New(delegateInfo.StaticConstructor);
                        code.PopOffset(1);
                    }
                    else if (defaultValue.Member is IDSharpType type)
                    {
                        CompileTypeInfoCreating(code, type);
                    }
                    else if (defaultValue.CallingInfo != null)
                    {
                        if (!defaultValue.CallingInfo.Callable.IsStatic)
                        {
                            throw new DSharpCompilerException($"Method should be static at default value for parameter \"{currentParameter}\"", parent);
                        }
                        if (defaultValue.CallingInfo.Parameters.Count > 0)
                        {
                            throw new DSharpCompilerException($"Calling method cannot have parameters at default value for parameter \"{currentParameter}\"", parent);
                        }

                        code.Call(defaultValue.CallingInfo);
                    }
                    else if (defaultValue.Member != null)
                    {
                        if (!defaultValue.Member.IsStatic)
                        {
                            throw new DSharpCompilerException($"Member should be static at default value for parameter \"{currentParameter}\"", parent);
                        }
                        if (defaultValue.Member is IDSharpMethodInfo method)
                        {
                            code.Call(method);
                        }
                        else if (defaultValue.Member is IDSharpPropertyInfo ||
                                 defaultValue.Member is IDSharpFieldInfo)
                        {
                            code.LoadPropertyOrField(defaultValue.Member);
                        }
                        else
                        {
                            throw new DSharpCompilerException($"Invalid member as default value for parameter \"{currentParameter}\"", parent);
                        }
                    }
                    else
                    {
                        throw new DSharpCompilerException($"Invalid default value for parameter \"{currentParameter}\"", parent);
                    }

                    return;
                }
                if (expression is OutExpressionNode outParameterExpression)
                {
                    DSharpMemberSearchResult member;
                    IDSharpType type;

                    if (outParameterExpression.Identifier == null)
                    {
                        throw new DSharpCompilerException("Output parameter should contains identifier", expression);
                    }
                    if (outParameterExpression.Type == null)
                    {
                        if (!context.TryResolveMember(outParameterExpression.Identifier, out member))
                        {
                            if (context.Scope != null &&
                                context.Scope.TryGetCapturedVariable(outParameterExpression.Identifier, out _, out var variableField))
                            {
                                member = new(variableField);
                            }
                            else
                            {
                                throw new DSharpCompilerException("Unable to resolve output member", outParameterExpression.Identifier);
                            }
                        }
                        if (!member.MemberInfo.TryGetTypeOrReturnType(out type!) || type == null)
                        {
                            throw new DSharpCompilerException("Unable to get member return type", outParameterExpression.Identifier);
                        }
                        if (member.IsNullable && type.IsValueType())
                        {
                            type = Assembly.CreateNullable(type);
                        }
                    }
                    else
                    {
                        var parameters = calledMethodInfo.Parameters;

                        if (index >= parameters.Count || 0 > index)
                        {
                            throw new DSharpCompilerException($"Invalid output parameter index: {index}", expression);
                        }

                        var currentParameter = parameters[index]
                            ?? throw new DSharpCompilerException($"Invalid output parameter should have type", expression);

                        if (outParameterExpression.Type.Name == DSharpAssemblyBuilder.VarName)
                        {
                            type = currentParameter;
                        }
                        else
                        {
                            try
                            {
                                type = (IDSharpType)Assembly.GetType(context.ResolveType(outParameterExpression.Type));
                            }
                            catch (Exception error)
                            {
                                throw new DSharpCompilerException("Unable to resolve output parameter type", outParameterExpression.Type, error);
                            }

                            if (!currentParameter.IsAssignableTo(type))
                            {
                                throw new DSharpCompilerException("Invalid output parameter type \"{type}\". Required same type or at least type that can be assigned to it", outParameterExpression.Type);
                            }
                        }

                        if (outParameterExpression.Identifier is not IdentifierExpressionNode variableIdentifier)
                        {
                            throw new DSharpCompilerException("Output parameter should have simple identifier for creating variable", outParameterExpression.Identifier);
                        }

                        var variable = CreateVariable(method, outParameterExpression.Identifier.Name, type, outParameterExpression, null, ref settings, context);

                        if (variable.ParameterVariable != null)
                        {
                            member = new(variable.ParameterVariable);
                        }
                        else
                        {
                            member = new(variable.FieldVariable!);
                        }
                    }

                    outputParameters ??= [];
                    outputParameters.Add(index, member);

                    code.PushSizedNull(type);
                    return;
                }
                else if (expression is RefExpressionNode refParameterExpression)
                {
                    var parameters = calledMethodInfo.Parameters;

                    if (index >= parameters.Count || 0 > index)
                    {
                        throw new DSharpCompilerException($"Invalid output parameter index: {index}", expression);
                    }

                    IDSharpMemberInfo? expressionMember;

                    try
                    {
                        expressionMember = refParameterExpression.GetExpressionType(Assembly, context);
                    }
                    catch (Exception error)
                    {
                        throw new DSharpCompilerException("Unable to get expression type", expression, error);
                    }

                    if (expressionMember == null || !expressionMember.TryGetTypeOrReturnType(out var memberType))
                    {
                        throw new DSharpCompilerException("Unable to get expression type", expression);
                    }
                    if (memberType != parameterType)
                    {
                        throw new DSharpCompilerException($"Provided reference should have exactly same type as parameter. Provided value is \"{memberType}\", but parameter is \"{parameterType}\"", expression);
                    }
                }

                CompileExpressionValueWithRequestedType(method, parameterType, code, expression, ref settings, null, argsContext);
            }

            if (calledMethod.HasParams)
            {
                var paramsParameters = DSharpMethodCallingInfo.GetCallingParams(calledMethod, calledMethodInfo.Parameters);
                var paramsParam = calledMethod.Parameters[^1];
                var genericParameter = paramsParam.Type.GenericParameters.FirstOrDefault()
                    ?? throw new DSharpCompilerException("Unable to call method with \"params\" parameter that not array and not span", parent);
                int normalParametersCount = expressions.Count - (paramsParameters?.Length ?? 0);

                for (int i = 0; i < normalParametersCount; i++)
                {
                    CompileArgument(i + parametersOffset, expressions[i], ref settings);
                }

                if (paramsParameters == null || paramsParameters.Length > 0)
                {
                    var isStack = paramsParam.Type.GenericTemplate == Assembly.SpanType;

                    CompileArrayCreation(method, code, genericParameter, isStack, expressions.Skip(normalParametersCount),
                                                                                  parent, ref settings, context);
                }
            }
            else
            {
                for (int i = parametersOffset; i < parameters.Count; i++)
                {
                    if (parametersOffset > i)
                    {
                        continue;
                    }

                    ExpressionNode? expression = null;
                    int expressionIndex = i - parametersOffset;

                    if (expressionIndex >= 0 && expressionIndex < expressions.Count)
                    {
                        expression = expressions[expressionIndex];
                    }

                    CompileArgument(Math.Min(i, replacedParameterTypes.Length - 1), expression, ref settings);
                }
            }

            return outputParameters;
        }
        private IDSharpMemberInfo? CompileEndPointMember(DSharpMethodBuilder method, DSharpBytecodeBuilder code, ExpressionNode expression, ExpressionNode? parentExpression, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            return CompileEndPointMember(method, code, expression, parentExpression, null, ref settings, context, out _);
        }
        private IDSharpMemberInfo? CompileEndPointMember(DSharpMethodBuilder method, DSharpBytecodeBuilder code, ExpressionNode expression, ExpressionNode? parentExpression, EndPointSkipInstructionHandler<DSharpBytecodeBuilder.Instruction>? skipInstructionHandler, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            return CompileEndPointMember(method, code, expression, parentExpression, skipInstructionHandler, ref settings, context, out _);
        }
        private IDSharpMemberInfo? CompileEndPointMember(DSharpMethodBuilder method, DSharpBytecodeBuilder code, ExpressionNode expression, ExpressionNode? parentExpression, EndPointSkipInstructionHandler<DSharpBytecodeBuilder.Instruction>? skipInstructionHandler, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context, out DSharpCompilerContext finalContext)
        {
            bool startDoNotCompileEndPointMember = settings.DoNotCompileEndPointMember;
            settings.DoNotCompileEndPointMember = true;
            IDSharpMemberInfo? member;
            var currentFinalContext = context;

            if (expression is MemberAccessExpressionNode leftMemberAccess)
            {
                bool instanceLoaded = false;

                member = CompileMemberAccessExpression(method, leftMemberAccess, (p, e, ref s, c) =>
                {
                    c.ParentExpression = p;
                    currentFinalContext = c;

                    if (p is ThisExpressionNode ||
                        p is BaseExpressionNode)
                    {
                        code.LoadInstance();
                        instanceLoaded = true;
                    }

                    try
                    {
                        if (c.TryResolveMember(e, out var resolvedMember))
                        {
                            return resolvedMember.MemberInfo;
                        }
                    }
                    catch (Exception error)
                    {
                        throw new InvalidOperationException($"Unable to resolve member: {e}", error);
                    }

                    throw new InvalidOperationException($"Unable to resolve member: {e}");
                }, i =>
                {
                    skipInstructionHandler?.Invoke(i, instanceLoaded);
                }, ref settings, context);
            }
            else
            {
                member = CompileValueExpression(method, expression, ref settings, parentExpression, context);
            }

            settings.DoNotCompileEndPointMember = startDoNotCompileEndPointMember;
            finalContext = currentFinalContext;

            return member;
        }
        private IDSharpType CompileArrayCreation(DSharpMethodBuilder method, DSharpBytecodeBuilder code, IDSharpType itemType, bool isStackAlloc, IEnumerable<ExpressionNode>? items, ExpressionNode parentExpression, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default, ExpressionNode? sizeExpression = null)
        {
            IDSharpType arrayType;

            if (sizeExpression != null)
            {
                CompileValueExpression(method, sizeExpression, ref settings, parentExpression, context);
            }
            else
            {
                if (items == null)
                {
                    throw new DSharpCompilerException($"Unable to create array with unknown size", parentExpression);
                }

                code.Push(items.Count());
            }

            if (isStackAlloc)
            {
                arrayType = Assembly.CreateSpan(itemType);
                code.NewStackArray(arrayType);
            }
            else
            {
                arrayType = Assembly.CreateArray(itemType);
                code.NewArray(arrayType);
            }

            code.PopOffset(1);

            if (items != null)
            {
                CompileArrayCreation(method, code, arrayType, items, parentExpression, ref settings, context);
            }

            return arrayType;
        }
        private void CompileArrayCreation(DSharpMethodBuilder method, DSharpBytecodeBuilder code, IDSharpType arrayType, IEnumerable<ExpressionNode> items, ExpressionNode parentExpression, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context = default)
        {
            int i = 0;
            var indexer = DSharpArrayType.GetIndexer(arrayType);

            foreach (var item in items)
            {
                CompileValueExpression(method, item, ref settings, parentExpression, context);
                code.Push(i);
                code.StorePropertyOrField(indexer);
                code.PopRepeat(2);
                i++;
            }
        }
        private bool TryCompileAccessToCapturedInstanceMember(DSharpBytecodeBuilder code, IDSharpMemberInfo member, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            if (context.Scope != null &&
                context.Scope.TryGetClosure(out var closure) &&
                closure.OriginalType == member.DeclaringType &&
                closure.OriginalType != code.Method.DeclaringType)
            {
                var instanceField = closure.GetOrCreateInstanceField();
                bool popPreviousTwo = false;

                code.LoadInstance();

                if (settings.IterationMethodInfo != null &&
                    settings.IterationMethodInfo.Enumerator == code.Method.DeclaringType)
                {
                    if (settings.IterationMethodInfo.ClosureField == null)
                    {
                        return false;
                    }

                    code.LoadPropertyOrField(settings.IterationMethodInfo.ClosureField);
                    popPreviousTwo = true;
                }

                code.LoadPropertyOrField(instanceField);

                if (popPreviousTwo)
                {
                    code.PopPreviousTwo();
                }
                else
                {
                    code.PopOffset(1);
                }

                return true;
            }

            return false;
        }
        private int CompilePointerIndexer(DSharpMethodBuilder method, DSharpBytecodeBuilder code, ExpressionNode arg, DSharpPointerType pointerTypeInfo, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            if (pointerTypeInfo.ValueType == null)
            {
                throw new ArgumentException("Compiling pointer indexer requires typed pointer", nameof(pointerTypeInfo));
            }

            code.LoadPropertyOrField(pointerTypeInfo.AddressField);
            code.LoadTypeSize(pointerTypeInfo.ValueType);

            CompileExpressionValueWithRequestedType(method, Assembly.Int32Type, code, arg, ref settings, null, context);

            code.Multiply();
            code.PopPreviousTwo();
            code.Add();

            // stack stores:
            // 0: destination address
            // 1: offset
            // 2: address
            // 3: pointer structure

            return 4;
        }
        private void CompileRemoveParametersAfterCalling(DSharpMethodBuilder method, DSharpBytecodeBuilder code, DSharpMethodCallingInfo calledMethodInfo, Dictionary<int, DSharpMemberSearchResult>? outputParameters, ExpressionNode parent, bool removeInstance, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            int popOffset = calledMethodInfo.Callable.ReturnType != null ||
                            calledMethodInfo.Callable.Type == DSharpMethodType.Constructor ? 1 : 0;
            int parametersCount = calledMethodInfo.Callable.Parameters.Count;

            for (int i = 0; i < parametersCount; i++)
            {
                bool forcePop0 = false;

                if (outputParameters != null)
                {
                    int argIndex = parametersCount - 1 - i;

                    if (outputParameters.TryGetValue(argIndex, out var outputMember))
                    {
                        if (popOffset != 0)
                        {
                            code.StackMove(0, 1);
                        }

                        if (outputMember.ParameterInfo != null)
                        {
                            code.StoreLocal(outputMember.ParameterInfo);
                        }
                        else
                        {
                            bool removeCapturedInstance = false;

                            if (TryCompileAccessToCapturedInstanceMember(code, outputMember.MemberInfo, ref settings, context))
                            {
                                code.StackMove(0, 1);
                                removeCapturedInstance = true;
                            }
                            else if (context.Scope != null &&
                                     context.Scope.TryGetClosure(out var closure) &&
                                     closure.Type == outputMember.MemberInfo.DeclaringType)
                            {
                                closure.LoadClosureContainer(code);
                                code.StackMove(0, 1);
                                removeCapturedInstance = true;
                            }
                            else if (settings.IterationMethodInfo != null &&
                                     settings.IterationMethodInfo.Enumerator == method.DeclaringType &&
                                     settings.IterationMethodInfo.Enumerator == outputMember.MemberInfo.DeclaringType)
                            {
                                code.LoadInstance();
                                code.StackMove(0, 1);
                                removeCapturedInstance = true;
                            }

                            code.StorePropertyOrField(outputMember.MemberInfo);

                            if (removeCapturedInstance)
                            {
                                code.PopOffset(1);
                            }
                        }

                        forcePop0 = true;
                    }
                }
                if (popOffset == 0 || forcePop0)
                {
                    code.Pop();
                    continue;
                }

                code.PopOffset(popOffset);
            }

            if (removeInstance)
            {
                if (popOffset == 0)
                {
                    code.Pop();
                }
                else
                {
                    code.PopOffset(1);
                }
            }
        }
        private void CaptureAction(DSharpMethodBuilder method, DSharpBytecodeBuilder code, DSharpCompilerMethodScope captureScope, AstNode node, Action variableHandler)
        {
            if (captureScope.Method == method)
            {
                if (captureScope.Closure == null)
                {
                    throw new DSharpCompilerException("Unable to load value from closure because scope does not contains it", node);
                }

                captureScope.Closure.LoadClosureContainer(code);
            }
            else
            {
                code.LoadInstance();
            }

            variableHandler();
            code.Pop();
        }
        private void AddIterationBreaking(DSharpBytecodeBuilder code, DSharpIterationMethodInfo iterationMethodInfo)
        {
            code.LoadInstance();
            code.Push(-1);
            code.StorePropertyOrField(iterationMethodInfo.InstructionField);
            code.Pop();
            code.Push(null);
            code.StorePropertyOrField(iterationMethodInfo.ValueField);

            code.Push(false);
            code.Return();
        }

        private void CompileScope(DSharpMethodBuilder method, BlockStatementNode body, DSharpBytecodeBuilder code, ScopeHandler scopeHandler, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            DSharpCompilerMethodScope scope = new(method, context.Scope);
            CompileScope(method, body, code, scope, scopeHandler, ref settings, context);
        }
        private void CompileScope(DSharpMethodBuilder method, BlockStatementNode body, DSharpBytecodeBuilder code, DSharpCompilerMethodScope scope, ScopeHandler scopeHandler, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            context.Scope = scope;
            int startInstructionsCount = code.Instructions.Count;
            var localFunctions = CompileLocalFunctions(method, scope, body, settings, context, out bool hasDelegates);
            var originalMethod = context.OriginalMethod ?? method;

            if (scope.Closure != null)
            {
                foreach (var parameter in originalMethod.Parameters)
                {
                    if (_createdParameters.TryGetValue(parameter, out var parameterNode) &&
                        scope.Closure.CapturedDeclaration.TryGetValue(parameterNode, out var parameterField))
                    {
                        parameterField.FieldType = parameter.Type;
                    }
                }
            }
            if (localFunctions != null && hasDelegates &&
                scope.Closure != null &&
                scope.Closure.InstanceField == null)
            {
                foreach (var localFunction in localFunctions.Keys)
                {
                    localFunction.IsStatic = false;
                }

                if (!method.IsStatic)
                {
                    scope.Closure.GetOrCreateInstanceField();
                }
            }

            do
            {
                scopeHandler(body, scope, ref settings, context);

                bool anyMethodChangeSignature = false;

                if (localFunctions != null)
                {
                    foreach (var info in localFunctions)
                    {
                        if (info.Value.Parent is DelegateExpressionNode)
                        {
                            continue;
                        }

                        bool startStatic = info.Key.IsStatic;
                        bool startInstanceCapturingExistence = scope.Closure?.InstanceField != null;
                        DSharpCompilerContext localFunctionContext = context;

                        if (info.Key.DeclaringType != method.DeclaringType)
                        {
                            localFunctionContext = new(localFunctionContext, info.Key);
                        }

                        if (localFunctionContext.Scope is DSharpCompilerMethodScope localFunctionScope)
                        {
                            localFunctionScope.IsRoot = true;
                        }

                        CompileMethod(info.Key, info.Value!, settings, localFunctionContext);

                        if (startStatic != info.Key.IsStatic ||
                            (scope.Closure?.InstanceField != null) != startInstanceCapturingExistence)
                        {
                            anyMethodChangeSignature = true;
                            break;
                        }
                    }

                    if (anyMethodChangeSignature)
                    {
                        foreach (var function in localFunctions.Keys)
                        {
                            var functionCode = function.GetBytecodeBuilder();
                            functionCode.Clear();
                        }
                    }
                }

                if (!anyMethodChangeSignature)
                {
                    break;
                }

                scope.Clear(bytecodeStartIndex: startInstructionsCount);
                settings.Clear();
            }
            while (true);

            var iterationMethodInfo = settings.IterationMethodInfo;

            if (scope.Closure != null)
            {
                var closure = scope.Closure;
                code.InstructionsAddMode = DSharpBytecodeInstructionAddMode.IndexWithCounting;
                code.InstructionsInsertIndex = 0;

                code.New(closure.Type);

                if (closure.InstanceField != null)
                {
                    if (closure.Scope.Parent != null &&
                        closure.Scope.Parent.TryGetClosure(out var parentClosure) &&
                        parentClosure.InstanceField != null)
                    {
                        parentClosure.LoadClosureContainer(code);
                        code.LoadPropertyOrField(parentClosure.InstanceField);
                        code.PopOffset(1);
                    }
                    else
                    {
                        code.LoadInstance();
                    }

                    code.StorePropertyOrField(closure.InstanceField);
                    code.Pop();
                }

                foreach (var capturedParameter in closure.CapturedParameters)
                {
                    code.LoadLocal(capturedParameter.Key);
                    code.StorePropertyOrField(capturedParameter.Value);
                    code.Pop();
                }

                if (iterationMethodInfo?.MethodParametersToEnumeratorFields != null &&
                    originalMethod.Parameters.Count > 0)
                {
                    foreach (var originalParameter in originalMethod.Parameters)
                    {
                        if (_createdParameters.TryGetValue(originalParameter, out var parameterNode) &&
                            closure.CapturedDeclaration.TryGetValue(parameterNode, out var closureParameterField) &&
                            iterationMethodInfo.MethodParametersToEnumeratorFields.TryGetValue(originalParameter, out var enumeratorField))
                        {
                            code.LoadInstance();
                            code.LoadPropertyOrField(enumeratorField);
                            code.PopOffset(1);
                            code.StorePropertyOrField(closureParameterField);
                            code.Pop();
                        }
                    }
                }

                closure.StoreClosureContainer(code);
                code.Pop();

                code.InstructionsAddMode = DSharpBytecodeInstructionAddMode.End;
                code.InstructionsInsertIndex = -1;
            }
            if (iterationMethodInfo != null && scope.Closure != null)
            {
                var resetCode = iterationMethodInfo.ResetMethod.GetBytecodeBuilder();

                resetCode.Push(null);
                scope.Closure.StoreClosureContainer(resetCode, null);
            }
            if (settings.UsingVariables != null && settings.UsingVariables.Count > 0)
            {
                List<DSharpBytecodeBuilder.Instruction> instructions = [];

                instructions.AddRange(code.Instructions);
                code.Instructions.Clear();

                CompileTryFinally(method, code, (code, ref _, _) =>
                {
                    code.Instructions.AddRange(instructions);
                }, (code, ref settings, _) =>
                {
                    if (settings.UsingVariables == null || settings.UsingVariables.Count == 0)
                    {
                        return;
                    }

                    foreach (var info in settings.UsingVariables)
                    {
                        code.LoadLocal(info.Key);
                        code.Push(null);
                        code.Equals();
                        var skipCallingInstruction = code.JumpIfTrue();
                        code.PopRepeat(2);
                        code.Call(info.Value);
                        code.Pop();
                        code.SkipNext();
                        skipCallingInstruction.ReferencedInstruction = code.PopRepeat(3);
                    }
                }, body, ref settings, context);

                settings.UsingVariables?.Clear();
            }
        }

        private void CompileSwitch(DSharpMethodBuilder method, DSharpBytecodeBuilder code, ExpressionNode valueExpression, IEnumerable<ICaseNode> cases, AstNode parent, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context, int depth = -1)
        {
            if (!cases.Any())
            {
                AddWarning("Empty switch block", parent);
                return;
            }

            IDSharpType GetAndValidateType(ExpressionNode expression, bool onlyConstantValue)
            {
                return valueExpression.GetRealExpressionType(Assembly, context);
            }

            var valueType = GetAndValidateType(valueExpression, false);

            CompileValueExpression(method, valueExpression, ref settings, null, context);

            var endInstruction = code.Empty(true);
            code.Instructions.Remove(endInstruction);

            var caseContext = context;
            caseContext.CurrentLoopEndInstruction = endInstruction;
            ICaseNode? defaultCase = null;
            IDSharpMethodInfo? equalsMethod = valueType.IsValueType() ? null : Assembly.ObjectTypeInfo.EqualsMethod;

            bool CompileCase(ICaseNode caseNode, ref DSharpMethodCompileSettings settings)
            {
                var valueNode = caseNode.ValueNode
                    ?? throw new DSharpCompilerException("Case should contains value", caseNode.AsNode());

                if (valueNode is StatementNode statement)
                {
                    CompileStatement(method, statement, null, depth, code, ref settings, caseContext);
                    return false;
                }
                else if (valueNode is ExpressionNode expression)
                {
                    var member = CompileExpression(method, expression, ref settings, null, context);
                    return DSharpExpressionAnalyzer.IsAlwaysReturnsValue(expression) ||
                           (member != null && member.TryGetTypeOrReturnType(out _));
                }

                throw new DSharpCompilerException("Invalid case body", valueNode);
            }

            foreach (var caseNode in cases)
            {
                if (caseNode.IsDefault)
                {
                    if (defaultCase != null)
                    {
                        throw new DSharpCompilerException("Default case already exists", caseNode.AsNode());
                    }

                    defaultCase = caseNode;
                    continue;
                }

                var keyExpression = caseNode.KeyExpression
                    ?? throw new DSharpCompilerException("Value not specified", caseNode.AsNode());
                var keyType = GetAndValidateType(keyExpression, true);

                if (!keyType.IsAssignableTo(valueType))
                {
                    throw new DSharpCompilerException("Case value should have same type as switching value or at least can bt implicit casted", keyExpression);
                }

                CompileExpressionValueWithRequestedType(method, valueType, code, keyExpression, ref settings, null, caseContext);

                if (equalsMethod != null)
                {
                    code.CallAuto(equalsMethod);
                }
                else
                {
                    code.Equals();
                }

                var skipToNext = code.JumpIfFalse();
                code.PopRepeat(3);
                bool returnsValue = CompileCase(caseNode, ref settings);

                if (returnsValue)
                {
                    code.Jump(endInstruction);
                }

                skipToNext.ReferencedInstruction = code.PopRepeat(2);
            }

            if (defaultCase != null)
            {
                CompileCase(defaultCase, ref settings);
            }

            code.Instructions.Add(endInstruction);
        }

        private void CompileTryFinally(DSharpMethodBuilder method, DSharpBytecodeBuilder code, BytecodeBuilderHandler tryBlockHandler, BytecodeBuilderHandler finallyBlockHandler, AstNode node, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            CompileTryCatchFinally(method, code, tryBlockHandler, (_, code, ref _, _) =>
            {
                code.Finally();
                code.Throw();
            }, finallyBlockHandler, node, ref settings, context, [null]);
        }
        private void CompileTryCatchFinally(DSharpMethodBuilder method, DSharpBytecodeBuilder code, BytecodeBuilderHandler tryBlockHandler, TypedBytecodeBuilderHandler? catchBlockHandler, BytecodeBuilderHandler? finallyBlockHandler, AstNode node, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context, params IEnumerable<IDSharpType?>? handingExceptionTypes)
        {
            if (finallyBlockHandler == null &&
                (handingExceptionTypes == null || !handingExceptionTypes.Any()))
            {
                throw new DSharpCompilerException("Try-catch-finally block should have at least one catch or finally block", node);
            }

            code.StartTrying();

            var endInstruction = code.StopTrying();
            code.Instructions.Remove(endInstruction);

            Dictionary<DSharpBytecodeBuilder.ReferenceInstruction, DSharpBytecodeBuilder.Instruction> sectionsLabel = [];
            Dictionary<IDSharpType, DSharpBytecodeBuilder.TypedReferenceInstruction>? typedCatchBlocksRegistration = null;
            DSharpBytecodeBuilder.ReferenceInstruction? catchBlockRegistration = null;
            DSharpBytecodeBuilder.ReferenceInstruction? finallyBlockRegistration = null;
            DSharpIterationMethodInfo.FinallyMethodInfo? finallyMethodInfo = null;

            void CompileCatchBlock(IDSharpType? type, DSharpBytecodeBuilder.ReferenceInstruction registration, ref DSharpMethodCompileSettings settings)
            {
                ApplyLabel(registration);

                var catchBlockContext = context;
                catchBlockContext.NowInCatchBlock = true;
                catchBlockHandler!(type, code, ref settings, catchBlockContext);

                if (finallyBlockRegistration != null)
                {
                    code.Finally();
                }

                code.Jump(endInstruction);
            }
            void ApplyLabel(DSharpBytecodeBuilder.ReferenceInstruction registration)
            {
                if (!sectionsLabel.TryGetValue(registration, out var label))
                {
                    label = code.Empty();
                }
                else
                {
                    code.Instructions.Add(label);
                }
            }
            DSharpBytecodeBuilder.Instruction CreateLabel()
            {
                var label = code.Empty(true);
                code.Instructions.Remove(label);

                return label;
            }

            if (handingExceptionTypes != null && handingExceptionTypes.Any())
            {
                if (catchBlockHandler == null)
                {
                    throw new DSharpCompilerException("Catch block handler should be provided when handling exception types was specified", node);
                }

                foreach (var handlingType in handingExceptionTypes)
                {
                    DSharpBytecodeBuilder.Instruction label;

                    if (handlingType == null)
                    {
                        if (catchBlockRegistration != null)
                        {
                            throw new DSharpCompilerException("Try-catch-finally block can contains only one catch block without exceptions filter", node);
                        }

                        catchBlockRegistration = code.RegisterCatch();
                        label = CreateLabel();
                        catchBlockRegistration.ReferencedInstruction = label;
                        sectionsLabel.Add(catchBlockRegistration, label);

                        continue;
                    }

                    typedCatchBlocksRegistration ??= [];

                    if (typedCatchBlocksRegistration.ContainsKey(handlingType))
                    {
                        throw new DSharpCompilerException("Try-catch-finally block can contains only one catch block per exception type", node);
                    }

                    var registration = code.RegisterTypedCatch(handlingType);
                    label = CreateLabel();
                    registration.ReferencedInstruction = label;
                    sectionsLabel.Add(registration, label);
                    typedCatchBlocksRegistration.Add(handlingType, registration);
                }
            }
            if (finallyBlockHandler != null)
            {
                finallyBlockRegistration = code.RegisterFinally();
                var label = CreateLabel();
                finallyBlockRegistration.ReferencedInstruction = label;
                sectionsLabel.Add(finallyBlockRegistration, label);
                context.HasFinally = true;
            }

            var skipBlocks = code.Jump();
            var currentGenerator = context.TryCatchFinallyRegistrationGenerator;
            context.TryCatchFinallyRegistrationGenerator = context =>
            {
                bool nowInCatchBlock = false;

                if (context.NowInCatchBlock)
                {
                    context.NowInCatchBlock = false;
                    nowInCatchBlock = true;
                }

                currentGenerator?.Invoke(context);
                bool emptyCatchGenerated = false;
                code.StartTrying();

                foreach (var info in sectionsLabel)
                {
                    if (nowInCatchBlock &&
                        (info.Key.Operation == DSharpBytecodeOperation.RegisterCatch ||
                        info.Key.Operation == DSharpBytecodeOperation.RegisterTypedCatch))
                    {
                        if (!emptyCatchGenerated)
                        {
                            emptyCatchGenerated = true;
                            var registration = code.RegisterCatch();
                            registration.ReferencedInstruction = code.Empty();
                            var skipCatchBlock = code.Jump();

                            if (finallyBlockRegistration != null)
                            {
                                code.Finally();
                            }

                            code.Throw();
                            skipCatchBlock.ReferencedInstruction = code.Empty();
                        }

                        continue;
                    }

                    var copy = info.Key.Copy(code);
                    code.Instructions.Add(copy);
                }
            };

            if (catchBlockRegistration != null)
            {
                CompileCatchBlock(null, catchBlockRegistration, ref settings);
            }
            if (typedCatchBlocksRegistration != null)
            {
                foreach (var info in typedCatchBlocksRegistration)
                {
                    CompileCatchBlock(info.Key, info.Value, ref settings);
                }
            }
            if (finallyBlockRegistration != null)
            {
                var finallyContext = context;
                finallyContext.NowInFinallyBlock = true;
                var finallyCode = code;

                ApplyLabel(finallyBlockRegistration);

                if (settings.IterationMethodInfo != null)
                {
                    var finallyMethod = settings.IterationMethodInfo.CreateFinalizationMethod();
                    finallyCode = finallyMethod.Method.GetBytecodeBuilder();
                    finallyMethodInfo = finallyMethod;

                    code.LoadInstance();
                    code.Call(finallyMethod.Method);
                    code.Pop();
                }

                finallyBlockHandler!(finallyCode, ref settings, finallyContext);

                code.Return();
            }

            skipBlocks.ReferencedInstruction = code.Empty();

            if (finallyMethodInfo != null)
            {
                code.LoadInstance();
                code.Push(true);
                code.StorePropertyOrField(finallyMethodInfo.Value.IsEnabledField);
                code.PopRepeat(2);
            }

            tryBlockHandler(code, ref settings, context);

            if (finallyBlockRegistration != null)
            {
                code.Finally();
            }

            code.Instructions.Add(endInstruction);
        }

        private CreatedVariableInfo CompileVariable(DSharpMethodBuilder method, VariableNode variableNode, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            return CompileVariable(method, variableNode, null, ref settings, context);
        }
        private CreatedVariableInfo CompileVariable(DSharpMethodBuilder method, VariableNode variableNode, IDSharpType? varType, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            IDSharpType variableType;

            if (variableNode.Type == null)
            {
                throw new DSharpCompilerException("Variable declaration requires type of variable", variableNode);
            }
            if (variableNode.Type.Token.Type == DSharpTokenType.Var)
            {
                if (variableNode.Initializer == null)
                {
                    if (varType == null)
                    {
                        throw new DSharpCompilerException($"Variable declaration with \"{variableNode.Type.Token.Type.ToString().ToLower()}\" as variable type requires initializer for detect type", variableNode);
                    }

                    variableType = varType;
                }
                else
                {
                    variableType = variableNode.Initializer.GetRealExpressionType(Assembly, context);
                }
            }
            else
            {
                try
                {
                    variableType = (IDSharpType)Assembly.GetType(context.ResolveType(variableNode.Type));
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException("Unable to resolve type", variableNode.Type, error);
                }
            }

            return CompileVariable(method, variableType, variableNode.Name, variableNode, variableNode.Initializer, ref settings, context);
        }
        private CreatedVariableInfo CompileVariable(DSharpMethodBuilder method, IDSharpType type, string name, AstNode identifierNode, ExpressionNode? initializer, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            CreatedVariableInfo variable;
            DSharpCompilerMethodScope.CaptureInfo? variableClosure = null;
            Func<IDSharpType> variableTypeGetter;

            IDSharpType GetFieldVariableType(DSharpFieldBuilder variableField)
            {
                if (variableField.FieldType == null)
                {
                    variableField.FieldType = Assembly.GetTypeToken(type);
                    return type;
                }

                return (IDSharpType)Assembly.GetType(variableField.FieldType);
            }

            if (context.Scope != null &&
                context.Scope.TryGetCapturedVariable(identifierNode, out var variableScope, out var variableField))
            {
                variableClosure = variableScope.Closure;
                variable = new(null!, null, null, variableField);
                variableTypeGetter = () => GetFieldVariableType(variableField);
            }
            else if (settings.IterationMethodInfo != null)
            {
                var iterationMethodInfo = settings.IterationMethodInfo;
                variableField = iterationMethodInfo.Enumerator.CreateField(name);
                iterationMethodInfo.VariableFields.Add(identifierNode, variableField);

                if (context.Scope != null)
                {
                    settings.IterationMethodInfo.AddScopedVariable(context.Scope, variableField);
                }

                variable = new(null!, null, null, variableField);
                variableTypeGetter = () => GetFieldVariableType(variableField);
            }
            else
            {
                if (method.Parameters.FirstOrDefault(p => p.Name == name) != null)
                {
                    throw new DSharpCompilerException($"Unable to declare local variable because current scope contains parameter with such name ({name})", identifierNode);
                }

                try
                {
                    var parameterVariable = CreateVariable(method, name, type, identifierNode, initializer, ref settings, context);
                    variable = parameterVariable;
                    variableTypeGetter = () => parameterVariable.Type;
                }
                catch (Exception error)
                {
                    throw new DSharpCompilerException($"Unable to create variable in current scope", identifierNode, error);
                }
            }

            var originalTypeResolver = context.TypeResolver;
            context.TypeResolver = obj =>
            {
                if ((obj == null || obj is NewExpressionNode newExpression && newExpression.Type == null) &&
                    variableTypeGetter() != null)
                {
                    return variableTypeGetter();
                }

                return originalTypeResolver?.Invoke(obj!);
            };

            if (initializer != null)
            {
                var code = method.GetBytecodeBuilder();

                if (variable.FieldVariable != null)
                {
                    if (variableClosure == null)
                    {
                        code.LoadInstance();
                    }
                    else
                    {
                        variableClosure.LoadClosureContainer(code);
                    }
                }

                CompileExpressionValueWithRequestedType(method, variableTypeGetter(), code, initializer, ref settings, null, context);

                if (variable.ParameterVariable != null)
                {
                    code.StoreLocal(variable.ParameterVariable);
                    code.Pop();
                }
                else if (variable.FieldVariable != null)
                {
                    code.StorePropertyOrField(variable.FieldVariable);
                    code.PopRepeat(2);
                }
                else
                {
                    throw new DSharpCompilerException($"Unknown variable type: {variable}", initializer);
                }
            }

            var variableType = variableTypeGetter();

            if (variableType == Assembly.PointerType ||
                variableType.GenericTemplate == Assembly.TypedPointerType)
            {
                context.CheckUnsafe(identifierNode);
            }

            return new(variableType, variable.ParameterVariable, variableClosure, variable.FieldVariable);
        }
        private CreatedVariableInfo CompileVariable(DSharpMethodBuilder method, string name, object type, AstNode parent, ExpressionNode? initializer, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            IDSharpType variableType;

            if (type is TypeInfoNode typeInfoNode)
            {
                var member = Assembly.GetType(context.ResolveType(typeInfoNode));

                if (member is not IDSharpType resolvedType)
                {
                    throw new DSharpCompilerException($"Resolved type info is not a type: \"{member}\"", typeInfoNode);
                }

                variableType = resolvedType;
            }
            else if (type is DSharpTypeToken providedTypeToken)
            {
                variableType = (IDSharpType)Assembly.GetType(providedTypeToken);
            }
            else if (type is IDSharpType providedType)
            {
                variableType = providedType;
            }
            else if (type is string typeName)
            {
                variableType = (IDSharpType)Assembly.GetType(context.ResolveType(typeName));
            }
            else
            {
                throw new ArgumentException($"Invalid object as type: {type}", nameof(type));
            }

            return CompileVariable(method, variableType, name, parent, initializer, ref settings, context);
        }
        private CreatedVariableInfo CreateVariable(DSharpMethodBuilder method, string name, object type, AstNode declarationNode, ExpressionNode? initializerExpression, ref DSharpMethodCompileSettings settings, DSharpCompilerContext context)
        {
            context.ParentExpression = initializerExpression;

            IDSharpType variableType;

            if (type is TypeInfoNode typeInfoNode)
            {
                var member = Assembly.GetType(context.ResolveType(typeInfoNode));

                if (member is not IDSharpType resolvedType)
                {
                    throw new DSharpCompilerException($"Resolved type info is not a type: \"{member}\"", typeInfoNode);
                }

                variableType = resolvedType;
            }
            else if (type is DSharpTypeToken providedTypeToken)
            {
                variableType = (IDSharpType)Assembly.GetType(providedTypeToken);
            }
            else if (type is IDSharpType providedType)
            {
                variableType = providedType;
            }
            else if (type is string typeName)
            {
                variableType = (IDSharpType)Assembly.GetType(context.ResolveType(typeName));
            }
            else
            {
                throw new ArgumentException($"Invalid object as type: {type}", nameof(type));
            }

            if (initializerExpression != null)
            {
                var originalTypeResolver = context.TypeResolver;
                context.TypeResolver = obj =>
                {
                    if (obj == initializerExpression)
                    {
                        return variableType;
                    }

                    return originalTypeResolver?.Invoke(obj);
                };
                var expressionValue = initializerExpression.GetExpressionType(Assembly, context, variableType);
                context.TypeResolver = originalTypeResolver;

                if (expressionValue == null || expressionValue is not IDSharpType valueType)
                {
                    throw new DSharpCompilerException("Unable to get type of expression", initializerExpression);
                }
                if (!valueType.IsAssignableTo(variableType))
                {
                    throw new DSharpCompilerException($"Unable to assign value with type \"{valueType}\" to variable with \"{variableType}\" type", initializerExpression);
                }
            }

            if (context.Scope == null)
            {
                throw new InvalidOperationException($"Unable to create variable \"{name}\" without scope at \"{method}\"");
            }

            CreatedVariableInfo CreateFieldVariable(DSharpTypeBuilder declaringType, DSharpCompilerMethodScope.CaptureInfo? closure)
            {
                if (context.Scope is not DSharpCompilerMethodScope methodScope)
                {
                    throw new InvalidOperationException($"Unable to create variable \"{name}\" in current context at \"{method}\"");
                }
                if (methodScope.TryGetVariable(name, out _))
                {
                    throw new InvalidOperationException($"Variable \"{name}\" with name already exists in current context at \"{method}\"");
                }

                var field = declaringType.CreateField(name);
                field.FieldType = Assembly.GetTypeToken(variableType);
                methodScope.Variables.Add(new(Assembly)
                {
                    Name = name,
                    Type = field.FieldType
                });

                return new(variableType, null, closure, field);
            }

            if (context.Scope.TryGetClosure(out DSharpCompilerMethodScope.CaptureInfo? closure) &&
                closure.Capture.ContainsDeclaration(declarationNode))
            {
                return CreateFieldVariable(closure.Type, closure);
            }
            else if (settings.IterationMethodInfo != null &&
                     settings.IterationMethodInfo.Enumerator == method.DeclaringType)
            {
                return CreateFieldVariable(settings.IterationMethodInfo.Enumerator, null);
            }
            else if (context.Scope.TryCreateVariable(name, variableType, out var result))
            {
                return new(variableType, result, null, null);
            }

            throw new InvalidOperationException($"Unable to create variable \"{name}\" at \"{method}\"");
        }

        private void CompileStore(DSharpBytecodeBuilder code, CreatedVariableInfo variableInfo, AstNode node, DSharpCompilerContext context)
        {
            if (variableInfo.ParameterVariable != null)
            {
                code.StoreLocal(variableInfo.ParameterVariable);
            }
            else if (variableInfo.FieldVariable != null)
            {
                if (context.Scope == null)
                {
                    throw new DSharpCompilerException("Scope should be provide for storing value in captured variable", node);
                }

                if (context.Scope.TryGetFirstIterationMethodInfo(out var iterationInfo) &&
                    iterationInfo.Enumerator == variableInfo.FieldVariable.DeclaringType &&
                    iterationInfo.Enumerator == code.Method.DeclaringType)
                {
                    code.LoadInstance();
                }
                else
                {
                    if (!context.Scope.TryGetScopeForCapturedVariable(variableInfo.FieldVariable, out _, out var closure))
                    {
                        throw new DSharpCompilerException("Information about captured variable not found", node);
                    }

                    closure.LoadClosureContainer(code);
                }

                code.StackMove(0, 1);
                code.StorePropertyOrField(variableInfo.FieldVariable);
                code.PopOffset(1);
            }
            else
            {
                throw new DSharpCompilerException("Invalid information about variable", node);
            }
        }
        private void CompileLoad(DSharpBytecodeBuilder code, CreatedVariableInfo variableInfo, AstNode node, DSharpCompilerContext context)
        {
            if (variableInfo.ParameterVariable != null)
            {
                code.LoadLocal(variableInfo.ParameterVariable);
            }
            else if (variableInfo.FieldVariable != null)
            {
                if (context.Scope == null)
                {
                    throw new DSharpCompilerException("Scope should be provide for storing value in captured variable", node);
                }

                if (context.Scope.TryGetFirstIterationMethodInfo(out var iterationInfo) &&
                    iterationInfo.Enumerator == variableInfo.FieldVariable.DeclaringType &&
                    iterationInfo.Enumerator == code.Method.DeclaringType)
                {
                    code.LoadInstance();
                }
                else
                {
                    if (!context.Scope.TryGetScopeForCapturedVariable(variableInfo.FieldVariable, out _, out var closure))
                    {
                        throw new DSharpCompilerException("Information about captured variable not found", node);
                    }

                    closure.LoadClosureContainer(code);
                }

                code.LoadPropertyOrField(variableInfo.FieldVariable);
                code.PopOffset(1);
            }
            else
            {
                throw new DSharpCompilerException("Invalid information about variable", node);
            }
        }

        #endregion

        #region Structs

        private record struct CreatedVariableInfo(IDSharpType Type, IDSharpParameterInfo? ParameterVariable, DSharpCompilerMethodScope.CaptureInfo? CaptureInfo, DSharpFieldBuilder? FieldVariable);
        private record struct CatchBlockInfo(TryStatementNode.CatchBlock Block, IDSharpType ExceptionVariableType, DSharpCompilerMethodScope Scope);

        #endregion
    }
}
