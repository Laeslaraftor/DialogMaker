using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Lexer;
using DialogMaker.Core.Scripting.Runtime;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Compiler
{
    public partial class DSharpScriptCompiler
    {
        internal event EventHandler<TypeSetupRequestEventArgs>? TypeToSetupRequested;

        public ReadOnlyCollection<DSharpTypeBuilder> Types
        {
            get
            {
                field ??= new(_types);
                return field;
            }
        }

        private readonly Dictionary<DSharpTypeBuilder, ObjectDeclarationNode> _createdTypes = [];
        private readonly Dictionary<DSharpTypeBuilder, TypeInfoNode> _createdGenericTypes = [];
        private readonly Dictionary<DSharpFieldBuilder, FieldNode> _createdFields = [];
        private readonly Dictionary<DSharpFieldBuilder, ExpressionNode> _createdGlobalVariablesRawValueExpressions = [];
        private readonly Dictionary<DSharpFieldBuilder, VariableNode> _createdGlobalVariables = [];
        private readonly Dictionary<DSharpPropertyBuilder, FieldNode> _createdProperties = [];
        private readonly Dictionary<DSharpEventBuilder, EventNode> _createdEvents = [];
        private readonly Dictionary<DSharpMethodBuilder, MethodNode> _createdMethods = [];
        private readonly Dictionary<DSharpMethodBuilder, FinalizerNode> _createdFinalizers = [];
        private readonly Dictionary<DSharpIndexerBuilder, IndexerNode> _createdIndexers = [];
        private readonly Dictionary<DSharpOperatorBuilder, OperatorNode> _createdOperators = [];
        private readonly Dictionary<DSharpMethodBuilder, ConstructorNode> _createdConstructors = [];
        private readonly Dictionary<DSharpMethodBuilderParameter, ParameterExpressionNode> _createdParameters = [];
        private readonly Dictionary<DSharpTypeBuilder, DSharpCompilerDelegateDescription> _createdDelegates = [];
        private readonly Dictionary<DSharpAttributeDataBuilder, AttributeAttachInfo> _attachedAttributes = [];
        private readonly List<DSharpCompilerEnumDescription> _enumTypes = [];
        private readonly List<DSharpTypeBuilder> _types = [];
        private Dictionary<IDSharpType, ObjectDeclarationNode>? _typesToSetupBases;
        private string? _currentNamespace = null;

        #region Statements

        private void ParseStatements(IEnumerable<StatementNode> statements)
        {
            foreach (var statement in statements)
            {
                ParseStatement(statement);
            }
        }
        private void ParseStatement(StatementNode statement)
        {
            void AddNamespace(string @namespace)
            {
                var parts = @namespace.Split('.');
                string currentNamespace = string.Empty;
                var namespaces = Scope.Namespaces;

                foreach (var part in parts)
                {
                    if (!string.IsNullOrEmpty(currentNamespace))
                    {
                        currentNamespace += ".";
                    }

                    currentNamespace += part;

                    if (!namespaces.Contains(currentNamespace))
                    {
                        namespaces.Add(currentNamespace);
                    }
                }
            }

            if (statement is ObjectDeclarationStatementNode declarationNode)
            {
                if (declarationNode.ObjectDeclaration == null)
                {
                    throw new ArgumentException($"Object declaration is null at: {declarationNode}", nameof(statement));
                }

                CreateType(null, declarationNode.ObjectDeclaration);
            }
            else if (statement is UsingStatementNode usingStatement)
            {
                if (usingStatement.Identifier == null)
                {
                    throw new ArgumentException($"Using statement must contains namespace identifier: {usingStatement}", nameof(statement));
                }

                AddNamespace(usingStatement.GetNamespace());
            }
            else if (statement is BlockStatementNode block)
            {
                ParseStatements(block.Statements);
            }
            else if (statement is NamespaceBlockStatementBlock namespaceBlockStatement)
            {
                var previousNamespace = _currentNamespace;
                var currentNamespace = namespaceBlockStatement.GetName();

                if (previousNamespace != null)
                {
                    _currentNamespace += "." + currentNamespace;
                }
                else
                {
                    _currentNamespace = currentNamespace;
                }

                AddNamespace(_currentNamespace);

                if (namespaceBlockStatement.Block?.Statements != null)
                {
                    ParseStatements(namespaceBlockStatement.Block.Statements);
                }

                _currentNamespace = previousNamespace;
            }
            else if (statement is NamespaceStatementNode namespaceStatement)
            {
                _currentNamespace = namespaceStatement.GetName();
                AddNamespace(_currentNamespace);
            }
            else if (statement is InvokableStatementNode invokableStatement)
            {
                if (invokableStatement.Invokable == null)
                {
                    throw new ArgumentException($"Invokable statement must provide invokable node: {invokableStatement}", nameof(statement));
                }
                if (invokableStatement.Invokable is not MethodNode methodNode)
                {
                    throw new ArgumentException($"Only global functions can contains in root of script");
                }

                CreateMethod(null, methodNode);
            }
            else if (statement is VariableStatementNode variableStatement)
            {
                if (variableStatement.Variable == null)
                {
                    throw new ArgumentException($"Variable statement must provide variable node: {variableStatement}", nameof(statement));
                }

                CreateGlobalVariable(variableStatement.Variable);
            }
        }

        #endregion

        #region Creating type and members

        private void CreateType(DSharpTypeBuilder? parent, ObjectDeclarationNode declaration)
        {
            if (declaration.Identifier == null)
            {
                throw new ArgumentException($"Empty identifier of object: {declaration}", nameof(declaration));
            }
            if (declaration.IsAbstract && declaration.IsStatic)
            {
                throw new ArgumentException($"Object can not be abstract and static: {declaration}", nameof(declaration));
            }
            if (parent == null && declaration.Access != DSharpAccessModifier.Public &&
                                  declaration.Access != DSharpAccessModifier.Internal)
            {
                throw new ArgumentException($"Objects in namespace only can be public or internal: {declaration}", nameof(declaration));
            }
            if (declaration.Type == DSharpObjectType.Enum ||
                declaration.Type == DSharpObjectType.Delegate)
            {
                if (declaration.Type == DSharpObjectType.Delegate)
                {
                    if (declaration.IsStatic)
                    {
                        throw new DSharpCompilerException($"{declaration.Type} can not be static", declaration);
                    }
                    if (declaration.BaseTypes.Count > 0)
                    {
                        throw new DSharpCompilerException($"{declaration.Type} can not have base types", declaration);
                    }
                }
                if (declaration.IsAbstract)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not be abstract", declaration);
                }
                if (declaration.IsSealed)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not be sealed", declaration);
                }
                if (declaration.Methods.Count > 0)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains methods", declaration);
                }
                if (declaration.Finalizers.Count > 0)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains finalizer", declaration);
                }
                if (declaration.Constructors.Count > 0 ||
                    declaration.Type == DSharpObjectType.Enum &&
                    declaration.PrimaryConstructorParameters != null)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains constructors", declaration);
                }
                if (declaration.Indexers.Count > 0)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains indexers", declaration);
                }
                if (declaration.Operators.Count > 0)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains operators", declaration);
                }
                if (declaration.Events.Count > 0)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains events", declaration);
                }
                if (declaration.Children.Count > 0)
                {
                    throw new DSharpCompilerException($"{declaration.Type} can not contains children", declaration);
                }
            }

            DSharpTypeBuilder? type;

            if (declaration.Type == DSharpObjectType.Delegate)
            {
                type = CreateDelegate(declaration, parent);

                if (type == null)
                {
                    return;
                }
            }
            else
            {
                type = Assembly.CreateType(declaration.Identifier.Name, parent);
            }

            type.Access = declaration.Access;
            type.ObjectType = declaration.Type;
            type.Namespace = _currentNamespace;
            type.IsUnsafe = declaration.IsUnsafe;

            if (declaration.Type != DSharpObjectType.Delegate)
            {
                type.IsStatic = declaration.IsStatic;
                type.IsAbstract = declaration.IsAbstract;
                type.IsSealed = declaration.IsSealed;

                if (declaration.Type == DSharpObjectType.Enum)
                {
                    DSharpCompilerEnumDescription description = new(type, declaration);
                    _enumTypes.Add(description);
                    CreateEnumFields(description);
                }
                else
                {
                    CreateGenerics(type, declaration.Identifier.GenericParameters);

                    foreach (var childType in declaration.Children)
                    {
                        CreateType(type, childType);
                    }
                    foreach (var field in declaration.Fields)
                    {
                        CreateFieldOrProperty(type, field);
                    }
                    foreach (var indexer in declaration.Indexers)
                    {
                        CreateIndexer(type, indexer);
                    }
                    foreach (var method in declaration.Methods)
                    {
                        CreateMethod(type, method);
                    }
                    foreach (var finalizer in declaration.Finalizers)
                    {
                        CreateFinalizer(type, finalizer);
                    }
                    foreach (var @operator in declaration.Operators)
                    {
                        CreateOperator(type, @operator);
                    }
                    foreach (var constructor in declaration.Constructors)
                    {
                        CreateConstructor(type, constructor);
                    }
                    foreach (var @event in declaration.Events)
                    {
                        CreateEvent(type, @event);
                    }
                }
            }

            type.SetupHandler = () =>
            {
                TypeToSetupRequested?.Invoke(type, new(type));
            };

            CreateAttributes(type, declaration);

            _createdTypes.Add(type, declaration);
            _types.Add(type);
        }
        private void CreateFieldOrProperty(DSharpTypeBuilder? declareType, FieldNode fieldNode)
        {
            if (fieldNode.CustomGetterSetter)
            {
                CreateProperty(declareType, fieldNode);
                return;
            }

            CreateField(declareType, fieldNode);
        }
        private void CreateGlobalVariable(VariableNode variableNode)
        {
            var variable = Assembly.CreateGlobalVariable(variableNode.Name);
            variable.Namespace = _currentNamespace;
            variable.Access = DSharpAccessModifier.Public;
            variable.IsStatic = true;

            if (variableNode.Initializer?.TrySimplifyToLiteral(out var rawValue) == true)
            {
                variable.RawValue = DSharpPresetValue.Create(rawValue);
                _createdGlobalVariablesRawValueExpressions.Add(variable, variableNode.Initializer);
            }

            _createdGlobalVariables.Add(variable, variableNode);
        }
        private void CreateField(DSharpTypeBuilder? declareType, FieldNode fieldNode)
        {
            if (fieldNode.Identifier == null)
            {
                throw new ArgumentException($"Empty identifier of field: {fieldNode}", nameof(fieldNode));
            }
            if (declareType == null)
            {
                throw new ArgumentException($"Field must have a type that declares it: {fieldNode}", nameof(declareType));
            }

            DSharpFieldBuilder field = declareType.CreateField(fieldNode.Identifier.GetName(false));
            field.Access = fieldNode.Access;
            field.IsStatic = fieldNode.IsStatic;
            field.IsReadOnly = fieldNode.IsReadOnly;
            field.IsUnsafe = fieldNode.IsUnsafe;

            if (fieldNode.Initializer?.TrySimplifyToLiteral(out var rawValue) == true)
            {
                field.RawValue = DSharpPresetValue.Create(rawValue);
            }
            if (fieldNode.Initializer != null)
            {
                CreateInitializerIfNotExists(declareType, field.IsStatic);
            }

            CreateAttributes(field, fieldNode);

            _createdFields.Add(field, fieldNode);
        }
        private void CreateProperty(DSharpTypeBuilder? declareType, FieldNode fieldNode)
        {
            var property = CreateProperty(declareType, fieldNode, (t, n) => t.CreateProperty(n));

            if (fieldNode.Initializer != null)
            {
                if (property.DeclaringType is not DSharpTypeBuilder declaringTypeBuilder)
                {
                    throw new DSharpCompilerException("Unable to create initializer for field that not declared in builder", fieldNode);
                }

                CreateInitializerIfNotExists(declaringTypeBuilder, property.IsStatic);
            }

            _createdProperties.Add(property, fieldNode);
        }
        private void CreateMethod(DSharpTypeBuilder? declareType, MethodNode methodNode)
        {
            if (methodNode.Identifier == null)
            {
                throw new ArgumentException($"Empty identifier of method: {methodNode}", nameof(methodNode));
            }
            if ((methodNode.IsExtern || methodNode.IsStatic) &&
                ((methodNode.Body != null && methodNode.IsExtern) ||
                methodNode.Mode != DSharpObjectMemberMode.Default ||
                methodNode.IsSealed ||
                methodNode.IsOverride))
            {
                if (methodNode.IsExtern)
                {
                    throw new ArgumentException($"Extern method can be only static or instance: {methodNode}", nameof(methodNode));
                }
                else
                {
                    throw new ArgumentException($"Static method can not be virtual, abstract, sealed and overriden: {methodNode}", nameof(methodNode));
                }
            }
            if ((!methodNode.IsExtern && methodNode.Mode != DSharpObjectMemberMode.Abstract && declareType?.ObjectType != DSharpObjectType.Interface) && methodNode.Body == null)
            {
                throw new ArgumentException($"Method must have a body: {methodNode}", nameof(methodNode));
            }
            if (methodNode.Identifier.Name == DSharpTypeBuilder.FinalizerName)
            {
                throw new ArgumentException($"Invalid identifier of method, name \"{methodNode.Identifier.Name}\" was reserved for finalizer/destructor: {methodNode}", nameof(methodNode));
            }

            DSharpMethodBuilder method;

            if (declareType == null)
            {
                if (methodNode.Identifier.GenericParameters.Count != 0)
                {
                    throw new ArgumentException("Global function can not contains generic parameters");
                }

                method = Assembly.CreateGlobalFunction(methodNode.Identifier.Name);
                method.Namespace = _currentNamespace;
            }
            else
            {
                method = declareType.CreateMethod(methodNode.Identifier.Name);

                foreach (var genericType in methodNode.Identifier.GenericParameters)
                {
                    if (declareType.IsNameExists(genericType.Name))
                    {
                        throw new InvalidOperationException($"Name \"{genericType.Name}\" already exists in current context: {genericType}");
                    }

                    var genericParameter = method.CreateGenericParameter(genericType.Name);
                    CreateGenerics(genericParameter, genericType.GenericParameters);
                }
            }

            method.IsExtern = methodNode.IsExtern;
            method.IsStatic = methodNode.IsStatic || declareType == null;
            method.IsSealed = methodNode.IsSealed;
            method.IsAbstract = methodNode.Mode == DSharpObjectMemberMode.Abstract;
            method.IsVirtual = methodNode.Mode == DSharpObjectMemberMode.Virtual;
            method.IsUnsafe = methodNode.IsUnsafe;

            if (declareType == null)
            {
                method.Access = DSharpAccessModifier.Public;
            }
            else
            {
                method.Access = methodNode.Access;
            }

            CreateAttributes(method, methodNode);
            _createdMethods.Add(method, methodNode);
        }
        private void CreateFinalizer(DSharpTypeBuilder declareType, FinalizerNode finalizerNode)
        {
            if (finalizerNode.Parameters.Count > 0)
            {
                throw new ArgumentException($"Finalizers not supports parameters: {finalizerNode}", nameof(finalizerNode));
            }
            if (finalizerNode.Identifier == null)
            {
                throw new ArgumentException($"Finalizer should have identifier: {finalizerNode}", nameof(finalizerNode));
            }
            if (finalizerNode.Identifier.Name != declareType.Name)
            {
                throw new ArgumentException($"Finalizer identifier should be same to type that it contains ({declareType}): {finalizerNode}", nameof(finalizerNode));
            }

            DSharpMethodBuilder finalizer;

            try
            {
                finalizer = declareType.CreateFinalizer();
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Unable to create finalizer: {finalizerNode}", error);
            }

            CreateAttributes(finalizer, finalizerNode);
            _createdFinalizers.Add(finalizer, finalizerNode);
        }
        private void CreateIndexer(DSharpTypeBuilder? declareType, IndexerNode indexerNode)
        {
            if (indexerNode.Parameters.Count == 0)
            {
                throw new ArgumentException($"Indexers must contains at least one parameters: {indexerNode}", nameof(indexerNode));
            }
            if (indexerNode.IsStatic)
            {
                throw new ArgumentException($"Indexers can not be static: {indexerNode}", nameof(indexerNode));
            }

            var indexer = CreateProperty(declareType, indexerNode, (t, n) => t.CreateIndexer());
            _createdIndexers.Add(indexer, indexerNode);
        }
        private void CreateOperator(DSharpTypeBuilder declareType, OperatorNode operatorNode)
        {
            if (operatorNode.OperatorType != DSharpOperatorType.Binary &&
                operatorNode.Parameters.Count != 1)
            {
                throw new ArgumentException($"Explicit, implicit and unary operators must contains 1 parameters: {operatorNode}", nameof(operatorNode));
            }
            if (operatorNode.OperatorType == DSharpOperatorType.Binary &&
                operatorNode.Parameters.Count != 2)
            {
                throw new ArgumentException($"Binary operators must contains 2 parameters: {operatorNode}", nameof(operatorNode));
            }
            if (operatorNode.ReturnType == null)
            {
                throw new ArgumentException($"Operators must contains return type: {operatorNode}", nameof(operatorNode));
            }
            if (operatorNode.Body == null)
            {
                throw new ArgumentException($"Operators must contains body: {operatorNode}", nameof(operatorNode));
            }

            DSharpOperatorBuilder @operator;

            if (operatorNode.OperatorType == DSharpOperatorType.Implicit)
            {
                @operator = declareType.CreateImplicitOperator();
            }
            else if (operatorNode.OperatorType == DSharpOperatorType.Explicit)
            {
                @operator = declareType.CreateExplicitOperator();
            }
            else if (operatorNode.OperatorType == DSharpOperatorType.Unary)
            {
                @operator = declareType.CreateOperator(operatorNode.UnaryOperator.GetValueOrDefault());
            }
            else if (operatorNode.OperatorType == DSharpOperatorType.Binary)
            {
                var binaryOperator = operatorNode.BinaryOperator.GetValueOrDefault();

                try
                {
                    if (binaryOperator == DSharpBinaryOperator.LogicalAnd)
                    {
                        throw new InvalidOperationException($"Logical AND operator (&&) is unavailable for overloading: {operatorNode}");
                    }
                    else if (binaryOperator == DSharpBinaryOperator.LogicalOr)
                    {
                        throw new InvalidOperationException($"Logical OR operator (||) is unavailable for overloading: {operatorNode}");
                    }
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException($"Invalid logical operator. For logical operator like && and || use & and |: {operatorNode}", error);
                }

                @operator = declareType.CreateOperator(binaryOperator);
            }
            else
            {
                throw new ArgumentException($"Invalid operator type: {operatorNode}", nameof(operatorNode));
            }

            @operator.Access = operatorNode.Access;
            @operator.Type = operatorNode.OperatorType;
            @operator.BinaryOperator = operatorNode.BinaryOperator;
            @operator.UnaryOperator = operatorNode.UnaryOperator;
            @operator.IsUnsafe = operatorNode.IsUnsafe;

            CreateAttributes(@operator, operatorNode);
            _createdOperators.Add(@operator, operatorNode);
        }
        private void CreateEvent(DSharpTypeBuilder declareType, EventNode eventNode)
        {
            var @event = declareType.CreateEvent(eventNode.Name);
            @event.Access = eventNode.Access;
            @event.IsStatic = eventNode.IsStatic;
            @event.IsUnsafe = eventNode.IsUnsafe;

            CreateAttributes(@event, eventNode);
            _createdEvents.Add(@event, eventNode);
        }
        private void CreateConstructor(DSharpTypeBuilder? declareType, ConstructorNode constructorNode)
        {
            if (declareType == null)
            {
                throw new ArgumentException($"Unable to create constructor when type that should be constructed not provided: {constructorNode}", nameof(declareType));
            }
            if (constructorNode.Name != declareType.Name)
            {
                throw new ArgumentException($"Constructor should have same name to constructing type: {constructorNode}", nameof(constructorNode));
            }
            if (constructorNode.IsStatic && constructorNode.Parameters.Count > 0)
            {
                throw new ArgumentException($"Static constructors can not have parameters: {constructorNode}", nameof(constructorNode));
            }

            var constructor = declareType.CreateConstructor(constructorNode.IsStatic);
            constructor.Access = constructorNode.Access;
            constructor.IsUnsafe = constructorNode.IsUnsafe;

            CreateAttributes(constructor, constructorNode);
            _createdConstructors.Add(constructor, constructorNode);
        }
        private void CreateEnumFields(DSharpCompilerEnumDescription description)
        {
            if (description.DeclarationNode.Fields.Count > 0)
            {
                description.ValueFields ??= [];
            }

            var type = description.TypeBuilder;

            foreach (var fieldDeclaration in description.DeclarationNode.Fields)
            {
                if (fieldDeclaration.Identifier == null)
                {
                    throw new DSharpCompilerException($"Invalid enum field", fieldDeclaration);
                }

                var field = type.CreateField(fieldDeclaration.Identifier.Name);
                field.IsReadOnly = true;
                field.IsStatic = true;
                field.FieldType = type;

                description.ValueFields!.Add(field, fieldDeclaration);
                CreateAttributes(field, fieldDeclaration);
            }
        }
        private void CreateGenerics(DSharpTypeBuilder builder, IEnumerable<TypeInfoNode> types)
        {
            foreach (var type in types)
            {
                var genericType = builder.CreateGenericType(type.Name);
                _createdGenericTypes.Add(genericType, type);
                CreateGenerics(genericType, type.GenericParameters);
            }
        }
        private void CreateAttributes(DSharpMemberInfoBuilder member, IAttributableNode attributableNode)
        {
            if (attributableNode.Attributes == null)
            {
                return;
            }

            var context = Context;
            context = new(context, member);

            foreach (var attribute in attributableNode.Attributes)
            {
                if (attribute.Type == null)
                {
                    throw new DSharpCompilerException("Attribute should contains type", attribute);
                }

                DSharpAttributeDataBuilder attributeData = new(Assembly, () =>
                {
                    return (IDSharpType)Assembly.GetType(context.ResolveAttributeType(attribute.Type));
                });

                AttributeAttachInfo info = new(attributeData, attribute, member);
                attributeData.CompileRequest = () => CompileAttachedAttributes(info);
                member.Attributes.Add(attributeData);
                _attachedAttributes.Add(attributeData, info);
            }
        }

        private T CreateProperty<T>(DSharpTypeBuilder? declareType, FieldNode fieldNode, Func<DSharpTypeBuilder, string, T> fabric)
            where T : DSharpPropertyBuilder
        {
            if (fieldNode.Identifier == null)
            {
                throw new ArgumentException($"Empty identifier of property: {fieldNode}", nameof(fieldNode));
            }
            if (declareType == null)
            {
                throw new ArgumentException($"Property must have a type that declares it", nameof(declareType));
            }

            var property = fabric(declareType, fieldNode.Identifier.GetName(false));
            property.Access = fieldNode.Access;
            property.IsStatic = fieldNode.IsStatic;
            property.IsSealed = fieldNode.IsSealed;
            property.IsAbstract = fieldNode.Mode == DSharpObjectMemberMode.Abstract;
            property.IsVirtual = fieldNode.Mode == DSharpObjectMemberMode.Virtual;
            property.CanRead = fieldNode.CanRead;
            property.CanWrite = fieldNode.CanWrite;
            property.GetterAccess = fieldNode.GetterAccess;
            property.SetterAccess = fieldNode.SetterAccess;
            property.IsUnsafe = fieldNode.IsUnsafe;

            if (!property.IsAbstract)
            {
                if (fieldNode.CanRead && (fieldNode.Getter != null || declareType.ObjectType != DSharpObjectType.Interface))
                {
                    var getter = property.CreateGetter();
                    getter.GetBytecodeBuilder();
                }
                if (fieldNode.CanWrite && (fieldNode.Setter != null || declareType.ObjectType != DSharpObjectType.Interface))
                {
                    var setter = property.CreateSetter();
                    setter.GetBytecodeBuilder();
                }
            }

            CreateAttributes(property, fieldNode);

            return property;
        }
        private void CreateInitializerIfNotExists(DSharpTypeBuilder type, bool isStatic)
        {
            if (isStatic && type.StaticInitializer != null ||
                !isStatic && type.Initializer != null)
            {
                return;
            }

            type.CreateInitializer(isStatic);
        }

        private void SetupGenericDescription(DSharpTypeBuilder type, ObjectDeclarationNode declaration)
        {
            foreach (var genericDescription in declaration.GenericDescriptions)
            {
                SetupGenericDescription(type, n => type.GenericTypes.FirstOrDefault(t => t.Name == n), genericDescription);
            }
        }
        private void SetupGenericDescription(DSharpMemberInfoBuilder member, Func<string, DSharpTypeBuilder?> typeSelector, WhereNode genericDescription)
        {
            if (genericDescription.Type == null)
            {
                throw new InvalidOperationException($"Invalid generic description: {genericDescription}");
            }

            var typeName = genericDescription.Type.Name;
            var genericType = typeSelector(typeName)
                ?? throw new InvalidOperationException($"Unable to find generic type with name \"{typeName}\": {genericDescription}");

            genericType.GenericAttributes = genericDescription.Attributes;

            foreach (var baseType in genericDescription.BaseTypes)
            {
                var typeToken = ResolveType(member, baseType);
                genericType.AddBaseType(typeToken);
            }
        }

        #endregion

        #region Resolving types

        private void ResolveParameters(IDSharpMemberInfo member, List<ParameterExpressionNode> variables, IList<DSharpMethodBuilderParameter> parameters, DSharpCompilerContext context)
        {
            foreach (var parameter in parameters)
            {
                _createdParameters.Remove(parameter);
            }

            parameters.Clear();
            bool nowParametersWithDefaultValue = false;

            foreach (var parameter in variables)
            {
                if (parameter.Type == null)
                {
                    throw new DSharpCompilerException("Parameter must have a type", parameter);
                }
                if (parameter.DefaultValueExpression != null)
                {
                    if (parameter.Mode == DSharpMethodParameterMode.Out ||
                        parameter.Mode == DSharpMethodParameterMode.Ref)
                    {
                        throw new DSharpCompilerException("\"ref\" and \"out\" parameters cannot have default value", parameter);
                    }

                    nowParametersWithDefaultValue = true;
                }
                else if (nowParametersWithDefaultValue)
                {
                    throw new DSharpCompilerException("Required default value", parameter);
                }

                DSharpMethodBuilderParameter parameterBuilder = new(Assembly)
                {
                    Name = parameter.Name,
                    Mode = parameter.Mode,
                    TypeGetter = () => context.ResolveType(parameter.Type),
                    DefaultValueExpression = parameter.DefaultValueExpression,
                    DefaultValueGetter = p => CompileParameterDefaultValue(member, p)
                };

                _createdParameters.Add(parameterBuilder, parameter);
                parameters.Add(parameterBuilder);
            }
        }

        private void ResolveCreatedTypes()
        {
            T? FindBaseMember<T>(Func<IDSharpType, T> selector, IDSharpType type, Predicate<T>? extraPredicate = null)
                where T : IDSharpMemberInfo
            {
                var member = selector(type);

                if (member != null && extraPredicate?.Invoke(member) == true)
                {
                    member = default;
                }
                if (member == null && type != Assembly.ObjectType)
                {
                    var baseTypes = type.GetBaseTypes();

                    if (baseTypes.Length != 0)
                    {
                        foreach (var baseType in baseTypes)
                        {
                            if (baseType.ObjectType == DSharpObjectType.Interface)
                            {
                                continue;
                            }

                            member = FindBaseMember(selector, baseType, extraPredicate);

                            if (member != null)
                            {
                                break;
                            }
                        }
                    }
                }

                if (member == null && type != Assembly.ObjectType)
                {
                    member = FindBaseMember(selector, Assembly.ObjectType, extraPredicate);
                }

                return member;
            }
            void OverrideProperty(DSharpPropertyBuilder property, FieldNode node, string memberName, Func<IDSharpType, IDSharpPropertyInfo> selector)
            {
                if (!node.IsOverride)
                {
                    return;
                }

                var overrideProperty = FindBaseMember(selector, property.DeclaringType, m => m == property);

                if (overrideProperty == null)
                {
                    throw new InvalidOperationException($"Unable to override {memberName} \"{property}\" because property with same signature not found in parents: {node}");
                }
                if (overrideProperty.IsSealed)
                {
                    throw new InvalidOperationException($"Unable to override sealed {memberName} \"{overrideProperty}\" by \"{property}\"");
                }

                property.OverrideProperty = overrideProperty;
            }
            void ValidateInvokableNodeParameters(InvokableNode invokable)
            {
                try
                {
                    ValidateParameters(invokable.Parameters);
                }
                catch (Exception error)
                {
                    throw new ArgumentException($"Invalid parameters at: {invokable}", error);
                }
            }
            void ValidateParameters(List<ParameterExpressionNode> parameters)
            {
                int CountNames(string name)
                {
                    int count = 0;

                    foreach (var parameter in parameters)
                    {
                        if (parameter.Name == name)
                        {
                            count++;
                        }
                    }

                    return count;
                }

                int index = 0;
                bool hasThis = false;

                foreach (var parameter in parameters)
                {
                    if (parameter.Mode == DSharpMethodParameterMode.This)
                    {
                        if (hasThis)
                        {
                            throw new DSharpCompilerException($"Multiple \"this\" parameters now allowed", parameter);
                        }
                        if (index != 0)
                        {
                            throw new DSharpCompilerException($"\"this\" parameter should be first", parameter);
                        }

                        hasThis = true;
                    }
                    else if (parameter.Mode == DSharpMethodParameterMode.Params && index != parameters.Count - 1)
                    {
                        throw new DSharpCompilerException($"Parameter with \"params\" should be last", parameter);
                    }

                    int namesCount = CountNames(parameter.Name);

                    if (namesCount > 1)
                    {
                        throw new DSharpCompilerException($"Parameter \"{parameter.Name}\" repeat {namesCount} times. Parameter names should be unique", parameter);
                    }

                    index++;
                }
            }

            _typesToSetupBases ??= new(_createdTypes.Select(p => new KeyValuePair<IDSharpType, ObjectDeclarationNode>(p.Key, p.Value)));
            var typesToSetupBases = _typesToSetupBases;

            foreach (var info in _createdGlobalVariables)
            {
                if (info.Value.Type != null)
                {
                    info.Key.FieldTypeResolver = () => ResolveType(info.Key, info.Value.Type);
                }
            }
            foreach (var info in _createdFields)
            {
                DSharpCompilerContext context = new(Context, info.Key);

                if (info.Value.Type != null)
                {
                    info.Key.FieldTypeResolver = () => context.ResolveType(info.Value.Type);
                }
            }
            foreach (var info in _createdEvents)
            {
                DSharpCompilerContext context = new(Context, info.Key);

                if (info.Value.Type != null)
                {
                    info.Key.EventTypeResolver = () => context.ResolveType(info.Value.Type);
                }
            }
            foreach (var info in _createdProperties)
            {
                DSharpCompilerContext context = new(Context, info.Key);

                if (info.Value.Type != null)
                {
                    info.Key.PropertyTypeResolver = () => context.ResolveType(info.Value.Type);
                }
            }
            foreach (var info in _createdIndexers)
            {
                var context = Context;
                context.CurrentMember = info.Key;
                context.Scope = GetScope(info.Key.DeclaringType);

                if (info.Value.Type != null)
                {
                    info.Key.PropertyTypeResolver = () => context.ResolveType(info.Value.Type);
                }

                try
                {
                    ValidateParameters(info.Value.Parameters);
                }
                catch (Exception error)
                {
                    throw new ArgumentException($"Invalid parameters at: {info.Value}", error);
                }

                ResolveParameters(info.Key, info.Value.Parameters, info.Key.Parameters, context);
            }
            foreach (var info in _createdOperators)
            {
                var context = Context;
                context.CurrentMember = info.Key;
                context.Scope = GetScope(info.Key.DeclaringType);

                if (info.Value.ReturnType != null)
                {
                    info.Key.ReturnTypeResolver = () => ResolveType(info.Key, info.Value.ReturnType);
                }

                ValidateInvokableNodeParameters(info.Value);
                ResolveParameters(info.Key, info.Value.Parameters, info.Key.Parameters, context);
            }
            foreach (var info in _createdDelegates)
            {
                foreach (var invokeInfo in info.Value.InvokeMethods)
                {
                    if (invokeInfo.Value.PrimaryConstructorParameters == null)
                    {
                        throw new DSharpCompilerException("Delegate should have parameters", invokeInfo.Value);
                    }

                    var context = Context;
                    context.CurrentMember = invokeInfo.Key;
                    context.Scope = GetScope(invokeInfo.Key);

                    ResolveParameters(invokeInfo.Key, invokeInfo.Value.PrimaryConstructorParameters, invokeInfo.Key.Parameters, context);

                    if (invokeInfo.Value.DelegateReturnType != null && invokeInfo.Value.DelegateReturnType.Token.Type != DSharpTokenType.Void)
                    {
                        invokeInfo.Key.ReturnTypeResolver = () => context.ResolveType(invokeInfo.Value.DelegateReturnType);
                    }

                }
            }
            foreach (var info in _createdMethods)
            {
                var context = Context;
                context.CurrentMember = info.Key;
                context.Scope = GetScope(info.Key);

                ValidateInvokableNodeParameters(info.Value);
                ResolveParameters(info.Key, info.Value.Parameters, info.Key.Parameters, context);

                if (info.Value.ReturnType != null && info.Value.ReturnType.Token.Type != DSharpTokenType.Void)
                {
                    info.Key.ReturnTypeResolver = () => context.ResolveType(info.Value.ReturnType);
                }
            }
            foreach (var info in _createdConstructors)
            {
                var context = Context;
                context.CurrentMember = info.Key;
                context.Scope = GetScope(info.Key.DeclaringType!);

                ValidateInvokableNodeParameters(info.Value);
                ResolveParameters(info.Key, info.Value.Parameters, info.Key.Parameters, context);
            }

            bool TryGetBaseTypeToSetup(TypeInfoNode typeInfo, out KeyValuePair<IDSharpType, ObjectDeclarationNode> result)
            {
                result = default;

                foreach (var pair in typesToSetupBases)
                {
                    if (pair.Key.Name == typeInfo.Name)
                    {
                        result = pair;
                        return true;
                    }
                }

                return false;
            }
            void SetupBaseTypes(IDSharpType type, ObjectDeclarationNode declaration)
            {
                if (type is not DSharpTypeBuilder typeBuilder)
                {
                    return;
                }

                typesToSetupBases.Remove(type);
                typeBuilder.SetupHandler = null;

                if (type.ObjectType == DSharpObjectType.Enum)
                {
                    return;
                }

                try
                {
                    var declaringType = typeBuilder;

                    while (declaringType != null && _createdTypes.TryGetValue(declaringType, out var declaringDeclaration))
                    {
                        SetupGenericDescription(declaringType, declaringDeclaration);
                        declaringType = declaringType.DeclaringType as DSharpTypeBuilder;
                    }
                }
                catch
                {
                    typesToSetupBases.Add(type, declaration);
                    throw;
                }

                foreach (var baseTypeInfo in declaration.BaseTypes)
                {
                    bool setupCompleted = false;

                    if (TryGetBaseTypeToSetup(baseTypeInfo, out var baseTypePair))
                    {
                        SetupBaseTypes(baseTypePair.Key, baseTypePair.Value);
                        setupCompleted = true;
                    }

                    if (!setupCompleted)
                    {
                        DSharpTypeToken setupTypeToken;

                        try
                        {
                            setupTypeToken = ResolveType(typeBuilder, baseTypeInfo);
                        }
                        catch
                        {
                            typeBuilder.ClearBaseTypes();
                            typesToSetupBases.Add(type, declaration);
                            throw;
                        }

                        var baseType = Assembly.GetType(setupTypeToken);

                        if (baseType is DSharpTypeBuilder baseTypeBuilder &&
                            !_createdTypes.ContainsKey(baseTypeBuilder))
                        {
                            try
                            {
                                TypeToSetupRequested?.Invoke(this, new(baseTypeBuilder));
                            }
                            catch
                            {
                                typesToSetupBases.Add(type, declaration);
                                throw;
                            }
                        }
                    }

                    var typeToken = ResolveType(typeBuilder, baseTypeInfo);

                    try
                    {
                        typeBuilder.AddBaseType(typeToken);
                    }
                    catch
                    {
                        typesToSetupBases.Add(type, declaration);
                        throw;
                    }
                }
            }

            foreach (var info in _createdMethods)
            {
                if (info.Key.GenericParameters.Count == 0 ||
                    info.Value.GenericDescriptions.Count == 0)
                {
                    continue;
                }

                foreach (var genericParameter in info.Key.GenericParameters)
                {
                    genericParameter.ClearBaseTypes();
                }
                foreach (var genericDescription in info.Value.GenericDescriptions)
                {
                    SetupGenericDescription(info.Key, n => info.Key.GenericParameters.FirstOrDefault(t => t.Name == n), genericDescription);
                }
            }

            while (typesToSetupBases.Count > 0)
            {
                var firstPair = typesToSetupBases.First();
                SetupBaseTypes(firstPair.Key, firstPair.Value);
            }

            foreach (var info in _createdProperties)
            {
                OverrideProperty(info.Key, info.Value, "property", t => t.GetProperty(info.Key.Name));
            }
            foreach (var info in _createdIndexers)
            {
                OverrideProperty(info.Key, info.Value, "indexer", t => t.GetIndexer(info.Key.Parameters));
            }
            foreach (var info in _createdMethods)
            {
                if (!info.Value.IsOverride)
                {
                    continue;
                }

                if (info.Key.DeclaringType == null)
                {
                    throw new InvalidOperationException($"Unable to override global function \"{info.Key}\": {info.Value}");
                }

                var parameters = info.Key.GetParameters();
                var genericParameters = info.Key.GetGenericParameters();

                var overrideMethod = FindBaseMember(t => t.GetMethod(info.Key.Name), info.Key.DeclaringType, m =>
                {
                    return m.DeclaringType == info.Key.DeclaringType ||
                           !m.GetParameters().SequenceEqual(parameters, IDSharpParameterInfo.Comparer.Instance) ||
                           !m.GetGenericParameters().SequenceEqual(genericParameters);
                });

                if (overrideMethod == null)
                {
                    throw new InvalidOperationException($"Unable to override method \"{info.Key}\" because method with same signature not found in parents: {info.Value}");
                }
                if (overrideMethod.IsSealed)
                {
                    throw new InvalidOperationException($"Unable to override sealed method \"{overrideMethod}\" by \"{info.Key}\"");
                }

                info.Key.OverrideMethod = overrideMethod;
            }

            foreach (var description in _enumTypes)
            {
                SetupEnum(description);
            }
        }
        public partial void ValidateTypes()
        {
            foreach (var info in _createdTypes)
            {
                if (info.Key.ObjectType == DSharpObjectType.Interface)
                {
                    ValidateInterface(info.Key);
                    continue;
                }
                if (info.Key.ObjectType == DSharpObjectType.Attribute &&
                    (info.Key.GenericTypes.Count > 0 || info.Key.GenericParameters.Count > 0))
                {
                    throw new DSharpCompilerException($"Attribute \"{info.Key}\" cannot contains generic parameters", info.Value);
                }

                ValidateVirtualization(info.Key);

                if (info.Key.BaseTypes.Count > 0)
                {
                    foreach (var baseType in info.Key.BaseTypes)
                    {
                        if (baseType.ObjectType == DSharpObjectType.Interface)
                        {
                            CheckInterfaceImplementation(info.Key, baseType);
                        }
                    }
                }
            }
        }
        public void ValidateUnsafeTypes()
        {
            foreach (var type in _createdTypes.Keys)
            {
                ValidateUnsafe(type);
            }
        }

        private void ValidateUnsafe(DSharpTypeBuilder type)
        {
            var pointer = Assembly.PointerType;
            var typedPointer = Assembly.TypedPointerType;

            void CheckTypeToken(IDSharpMemberInfo member, DSharpTypeToken? token, AstNode node)
            {
                if (token == null)
                {
                    throw new DSharpCompilerException($"Type not specified at \"{member}\"", node);
                }
                if (!member.IsUnsafeRecursive())
                {
                    CheckType(member, (IDSharpType)Assembly.GetType(token), node);
                }
            }
            void CheckType(IDSharpMemberInfo member, IDSharpType type, AstNode node)
            {
                if (type == pointer || type.GenericTemplate == typedPointer)
                {
                    throw new DSharpCompilerException($"Pointers usage are forbidden for \"{member}\", it's can be used only in unsafe context", node);
                }
            }
            void CheckParameters(IDSharpMemberInfo member, IEnumerable<DSharpMethodBuilderParameter> parameters, AstNode node)
            {
                if (member.IsUnsafeRecursive())
                {
                    return;
                }

                foreach (var parameter in parameters)
                {
                    AstNode parameterNode = node;

                    if (_createdParameters.TryGetValue(parameter, out var createdParameterNode))
                    {
                        parameterNode = createdParameterNode;
                    }
                    if (parameter.Type == null)
                    {
                        throw new DSharpCompilerException($"Parameter \"{parameter.Name}\" at \"{member}\" should contains type", node);
                    }

                    CheckType(member, (IDSharpType)Assembly.GetType(parameter.Type), node);
                }
            }

            foreach (var constructor in type.Constructors)
            {
                if (!_createdConstructors.TryGetValue(constructor, out var constructorNode))
                {
                    continue;
                }

                CheckParameters(constructor, constructor.Parameters, constructorNode);
            }
            foreach (var method in type.Methods)
            {
                if (!_createdMethods.TryGetValue(method, out var methodNode))
                {
                    continue;
                }

                CheckParameters(method, method.Parameters, methodNode);

                if (!methodNode.ReturnType.IsVoid())
                {
                    CheckTypeToken(method, method.ReturnType, methodNode.ReturnType!);
                }
            }
            foreach (var @operator in type.Operators.Union(type.CastOperators))
            {
                if (!_createdOperators.TryGetValue(@operator, out var operatorNode))
                {
                    continue;
                }

                CheckParameters(@operator, @operator.Parameters, operatorNode);

                if (@operator.ReturnType == null || operatorNode.ReturnType.IsVoid())
                {
                    throw new DSharpCompilerException($"Operator \"{@operator}\" should have return type", operatorNode);
                }

                CheckTypeToken(@operator, @operator.ReturnType, operatorNode.ReturnType!);
            }
            foreach (var indexer in type.Indexers)
            {
                if (!_createdIndexers.TryGetValue(indexer, out var indexerNode))
                {
                    continue;
                }

                CheckParameters(indexer, indexer.Parameters, indexerNode);

                if (indexerNode.Type == null)
                {
                    throw new DSharpCompilerException($"Indexer \"{indexer}\" should have return type", indexerNode);
                }

                CheckTypeToken(indexer, indexer.PropertyType, indexerNode.Type);
            }
            foreach (var field in type.Fields)
            {
                if (!_createdFields.TryGetValue(field, out var fieldNode))
                {
                    continue;
                }
                if (fieldNode.Type == null)
                {
                    throw new DSharpCompilerException($"Field \"{field}\" should have containing value type", fieldNode);
                }

                CheckTypeToken(field, field.FieldType, fieldNode.Type);
            }
            foreach (var property in type.Properties)
            {
                if (!_createdProperties.TryGetValue(property, out var fieldNode))
                {
                    continue;
                }
                if (fieldNode.Type == null)
                {
                    throw new DSharpCompilerException($"Property \"{property}\" should have containing value type", fieldNode);
                }

                CheckTypeToken(property, property.PropertyType, fieldNode);
            }
            foreach (var @event in type.Events)
            {
                if (!_createdEvents.TryGetValue(@event, out var eventNode))
                {
                    continue;
                }
                if (eventNode.Type == null)
                {
                    throw new DSharpCompilerException($"Event \"{@event}\" should have containing value type", eventNode);
                }

                CheckTypeToken(@event, @event.EventType, eventNode);
            }
        }

        #endregion

        #region Structs

        private record struct AttributeAttachInfo(DSharpAttributeDataBuilder AttributeData, AttributeNode Node, DSharpMemberInfoBuilder Member);

        #endregion
    }
}
