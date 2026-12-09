using DialogMaker.Core.Scripting.Compiler.Ast;
using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;
using DialogMaker.Core.Scripting.Compiler.Builders;
using DialogMaker.Core.Scripting.Compiler.Scopes;
using DialogMaker.Core.Scripting.Runtime;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DialogMaker.Core.Scripting.Compiler
{
    public struct DSharpCompilerContext
    {
        public DSharpCompilerContext()
        {
        }
        public DSharpCompilerContext(DSharpCompilerContext context)
            : this(context, context.CurrentMember)
        {
        }
        public DSharpCompilerContext(DSharpCompilerContext context, IDSharpMemberInfo? currentMember)
        {
            Assembly = context.Assembly;
            Compiler = context.Compiler;
            Usings = context.Usings;
            TypeResolver = context.TypeResolver;
            MemberResolver = context.MemberResolver;
            CurrentMember = currentMember;
            ResolvedTypes = context.ResolvedTypes;
            ParentExpression = context.ParentExpression;
            CurrentLoopStartInstruction = context.CurrentLoopStartInstruction;
            CurrentLoopEndInstruction = context.CurrentLoopEndInstruction;
            HasFinally = context.HasFinally;
            NowInCatchBlock = context.NowInCatchBlock;
            NowInFinallyBlock = context.NowInFinallyBlock;
            CaptureInfo = context.CaptureInfo;
            IsUnsafe = context.IsUnsafe;
            AccessThroughPointer = context.AccessThroughPointer;
            OriginalMethod = context.OriginalMethod;
            SelfScopedBy = context.SelfScopedBy;
            TryCatchFinallyRegistrationGenerator = context.TryCatchFinallyRegistrationGenerator;

            if (context.Compiler != null && context.CurrentMember != currentMember)
            {
                if (currentMember == null)
                {
                    Scope = null;
                }
                else
                {
                    Scope = context.Compiler.GetScope(currentMember, context.Scope);
                }
            }
            else
            {
                Scope = context.Scope;
            }
        }

        public DSharpAssemblyBuilder? Assembly { get; set; }
        public DSharpScriptCompiler? Compiler { get; set; }
        public IEnumerable<string>? Usings { get; set; }
        public Func<object, IDSharpType?>? TypeResolver { get; set; }
        public Func<DSharpCompilerContext, object, IDSharpMemberInfo?>? MemberResolver { get; set; }
        public IDSharpMemberInfo? CurrentMember { get; set; }
        public Dictionary<string, DSharpTypeToken>? ResolvedTypes { get; set; }
        public ExpressionNode? ParentExpression { get; set; }
        public DSharpBytecodeBuilder.Instruction? CurrentLoopStartInstruction { get; set; }
        public DSharpBytecodeBuilder.Instruction? CurrentLoopEndInstruction { get; set; }
        public bool HasFinally { get; set; }
        public bool NowInCatchBlock { get; set; }
        public bool NowInFinallyBlock { get; set; }
        public DSharpCompilerScope? Scope { get; set; }
        public DSharpCaptureInfo? CaptureInfo { get; set; }
        public bool IsUnsafe
        {
            readonly get => Scope?.IsUnsafe ?? field;
            set;
        }
        public bool AccessThroughPointer { get; set; }
        public DSharpMethodBuilder? OriginalMethod { get; set; }
        public BlockStatementNode? SelfScopedBy { get; set; }
        public Action<DSharpCompilerContext>? TryCatchFinallyRegistrationGenerator { get; set; }

        #region Access

        /// <summary>
        /// Check current context on unsafe flag and throw exception when it sets as <c>False</c>
        /// </summary>
        /// <param name="node">Current node</param>
        /// <exception cref="DSharpCompilerException">Using pointers available only in unsafe context</exception>
        public readonly void CheckUnsafe(AstNode? node)
        {
            const string Message = "Using pointers available only in unsafe context";

            if (!IsUnsafe)
            {
                if (node == null)
                {
                    throw new DSharpException(Message);
                }

                throw new DSharpCompilerException(Message, node);
            }
        }

        /// <summary>
        /// Check access availability to specified member from current context
        /// </summary>
        /// <param name="member">Accessible member</param>
        /// <returns>Is member can be accessed from current context</returns>
        public readonly bool CanAccessTo(IDSharpMemberInfo member)
        {
            if (member.DeclaringType == null &&
                member.Access == DSharpAccessModifier.Public ||
                member.Access == DSharpAccessModifier.Internal &&
                member.Assembly == Assembly)
            {
                return true;
            }

            var assembly = Assembly;

            // true - contains, false - not contains, null - contains with no access
            bool? ContainsInType(IDSharpType type, bool includeDeclaringType, bool allowProtected)
            {
                if (type.GetAllLocalMembers().Any(m => m == member ||
                                                       (m is IDSharpType typeMember && (typeMember.GenericTemplate == member ||
                                                                                        member is IDSharpType checkTypeMember && checkTypeMember.GenericTemplate == typeMember))))
                {
                    return true;
                }

                bool? ContainsInBaseType(IDSharpType type)
                {
                    foreach (var baseType in type.BaseTypes)
                    {
                        var contains = ContainsInType(baseType, false, false);

                        if (contains == null)
                        {
                            return null;
                        }
                        if (contains == false)
                        {
                            continue;
                        }

                        if (IsPublic(member, false))
                        {
                            return true;
                        }

                        return null;
                    }

                    return false;
                }

                var containsInBaseType = ContainsInBaseType(type);

                if (containsInBaseType != false || !includeDeclaringType)
                {
                    return containsInBaseType;
                }

                var currentType = type;

                while (currentType != null)
                {
                    var isContains = ContainsInType(type, false, allowProtected);

                    if (isContains != false)
                    {
                        return isContains;
                    }

                    currentType = currentType.DeclaringType;
                }

                return false;
            }
            bool IsPublic(IDSharpMemberInfo type, bool allowPrivate, bool allowProtected = true)
            {
                if (type.Access == DSharpAccessModifier.Internal &&
                    type.Assembly != assembly)
                {
                    return false;
                }
                if (allowPrivate)
                {
                    return true;
                }

                return type.Access == DSharpAccessModifier.Public ||
                       type.Access == DSharpAccessModifier.Protected && allowProtected;
            }

            var currentType = CurrentMember as IDSharpType ?? CurrentMember?.DeclaringType;

            if (currentType != null)
            {
                var isContains = ContainsInType(currentType, true, true);

                if (isContains == true)
                {
                    return true;
                }
                else if (isContains == null)
                {
                    return false;
                }
            }

            var memberDeclaringType = member as IDSharpType ?? member.DeclaringType;

            while (memberDeclaringType != null)
            {
                if (memberDeclaringType == currentType)
                {
                    return true;
                }

                var contains = ContainsInType(memberDeclaringType, false, false);

                if (contains == true)
                {
                    return true;
                }
                else if (contains == null)
                {
                    return false;
                }

                memberDeclaringType = memberDeclaringType.DeclaringType;
            }

            return IsPublic(member, false);
        }

        public readonly DSharpCompilerException UnexpectedCallable(string expected, DSharpMethodCallingInfo callingInfo, AstNode node)
        {
            return new DSharpCompilerException($"Unexpected callable member has been returned when \"{expected}\" was expected \"{callingInfo.Callable}\"", node);
        }
        [DoesNotReturn]
        public readonly void ThrowCanNotAccessException(IDSharpMemberInfo member)
        {
            string message = $"Can not access to {member.Access.ToString().ToLower()} \"{member}\"";

            if (CurrentMember != null)
            {
                message += $" from \"{CurrentMember}\"";
            }

            throw new InvalidOperationException(message);
        }
        [DoesNotReturn]
        public readonly void ThrowThisOrBaseIsUnavailable(ExpressionNode expression)
        {
            if (expression is ThisExpressionNode)
            {
                ThrowThisIsUnavailable(expression);
            }
            else if (expression is BaseExpressionNode)
            {
                ThrowBaseIsUnavailable(expression);
            }

            throw new DSharpCompilerException($"Expression is unavailable in current context", expression);
        }
        [DoesNotReturn]
        public readonly void ThrowThisIsUnavailable(ExpressionNode expression)
        {
            throw new DSharpCompilerException($"\"this\" is unavailable in current context", expression);
        }
        [DoesNotReturn]
        public readonly void ThrowBaseIsUnavailable(ExpressionNode expression)
        {
            throw new DSharpCompilerException($"\"base\" is unavailable in current context", expression);
        }

        #endregion

        #region Controls

        /// <summary>
        /// Get context with first parent method scope
        /// </summary>
        /// <returns>Context with method scope</returns>
        public readonly DSharpCompilerContext ToFirstMethodScope()
        {
            if (Scope == null ||
                !Scope.TryGetFirstMethodScope(out var methodScope))
            {
                return this;
            }

            var methodsContext = this;
            methodsContext.Scope = methodScope;
            methodsContext.CurrentMember = methodScope.Method;

            return methodsContext;
        }

        #endregion

        #region Type searching

        public readonly bool TryResolveVariable(string name, [NotNullWhen(true)] out IDSharpParameterInfo? result)
        {
            if (Scope == null)
            {
                result = null;
                return false;
            }

            return Scope.TryGetVariable(name, out result);
        }

        /// <summary>
        /// Try to resolve type that referenced by identifier. 
        /// It finds element (method/function parameter/local variable, property, field, method) 
        /// that represents by expression and return it's type
        /// </summary>
        /// <param name="expression">Expression that contains identifier of element</param>
        /// <param name="result">Resolved type</param>
        /// <returns>Resolve status</returns>
        public readonly bool TryResolveTypeOfExpression(ExpressionNode expression, [NotNullWhen(true)] out IDSharpType? result)
        {
            result = null;

            if (expression is IdentifierExpressionNode identifier)
            {
                if (CurrentMember is IDSharpMethodInfo method)
                {
                    var parameters = method.Parameters;
                    var parameter = parameters.FirstOrDefault(p => p.Name == identifier.Name);

                    if (parameter != null)
                    {
                        result = parameter.Type;
                        return true;
                    }
                }
                if (Assembly != null)
                {
                    var variables = Assembly.GetGlobalVariables();
                    var variable = variables.FirstOrDefault(v => v.Name == identifier.Name);

                    if (variable != null)
                    {
                        result = variable.FieldType;
                        return true;
                    }
                }
                if (CurrentMember?.DeclaringType != null)
                {
                    var property = CurrentMember.DeclaringType.GetProperty(identifier.Name);

                    if (property != null)
                    {
                        result = property.PropertyType;
                        return true;
                    }

                    var field = CurrentMember.DeclaringType.GetField(identifier.Name);

                    if (field != null)
                    {
                        result = field.FieldType;
                        return true;
                    }
                }
            }
            else if (expression is MemberAccessExpressionNode &&
                     TryResolveMember(expression, out var resolvedMember) &&
                     resolvedMember.MemberInfo.TryGetReturnType(out result))
            {
                if (Assembly != null && resolvedMember.IsNullable && result.IsValueType())
                {
                    result = Assembly.CreateNullable(result);
                }

                return true;
            }
            if (TypeResolver != null)
            {
                var member = TypeResolver(expression);

                if (member == null)
                {
                    return false;
                }
                if (member is IDSharpType typeMember)
                {
                    result = typeMember;
                    return true;
                }
                if (member.TryGetReturnType(out result))
                {
                    return true;
                }
            }

            return false;
        }
        /// <summary>
        /// Try to resolve type by information
        /// </summary>
        /// <param name="expression">Expression that represents accessing to member</param>
        /// <param name="result">Resolved type</param>
        /// <returns>Resolve status</returns>
        public readonly bool TryResolveMember(ExpressionNode expression, [NotNullWhen(true)] out DSharpMemberSearchResult result)
        {
            return TryResolveMember(expression, null, out result);
        }
        /// <summary>
        /// Try to resolve type by information
        /// </summary>
        /// <param name="expression">Expression that represents accessing to member</param>
        /// <param name="directRequiredType">Required type that should be returned by accessed member</param>
        /// <param name="result">Resolved type</param>
        /// <returns>Resolve status</returns>
        public readonly bool TryResolveMember(ExpressionNode expression, IDSharpType? directRequiredType, [NotNullWhen(true)] out DSharpMemberSearchResult result)
        {
            result = default;

            if (expression is ParenContainedExpressionNode parentContained)
            {
                expression = parentContained.GetContent();

                if (TryResolveMember(expression, directRequiredType, out result))
                {
                    return true;
                }
                if (Assembly == null)
                {
                    return false;
                }

                var expressionType = expression.GetExpressionType(Assembly, this);

                if (expressionType == null)
                {
                    return false;
                }

                result = new(expressionType);

                return true;
            }
            if (expression is IdentifierExpressionNode identifier)
            {
                var name = identifier.GetName(true);
                var assembly = Assembly;

                if (assembly != null && assembly.TryGetStandardType(name, out var standardTypeToken))
                {
                    result = new(assembly.GetType(standardTypeToken));
                    return true;
                }
                if (Scope != null)
                {
                    bool isMethodIdentifier = expression.Parent is CallExpressionNode parentCalling && parentCalling.Callee == expression;

                    if (Scope.TryGetVariable(name, out var variable))
                    {
                        result = new(variable);
                        return true;
                    }
                    else if (Scope.TryResolveMember(name, out var resultMember) &&
                             ((resultMember is not IDSharpMethodInfo && isMethodIdentifier) || !isMethodIdentifier))
                    {
                        if (identifier.GenericParameters.Count > 0)
                        {
                            if (assembly == null || resultMember is not IDSharpType typeMember)
                            {
                                return false;
                            }
                            if (typeMember.GenericTemplate != null)
                            {
                                typeMember = typeMember.GenericTemplate;
                            }

                            List<IDSharpType> genericTypes = [.. ResolveTypes(identifier.GenericParameters).Select(t => (IDSharpType)assembly.GetType(t))];

                            result = new(assembly.FillGeneric(typeMember, genericTypes));
                        }
                        else
                        {
                            result = new(resultMember);
                        }

                        return true;
                    }
                    else if (Scope.TryGetClosure(out var closure))
                    {
                        var field = closure.Type.Fields.FirstOrDefault(f => f.Name == name);

                        if (field != null)
                        {
                            result = new(field);
                            return true;
                        }
                    }
                    if (isMethodIdentifier)
                    {
                        return false;
                    }
                    if (Scope.TryGetFirstMethodScope(out var methodScope))
                    {
                        IEnumerable<IDSharpMemberInfo>? methods = null;

                        try
                        {
                            methods = GetCallableMembers<IDSharpMethodInfo>(name, DSharpMethodType.Default);
                        }
                        catch (Exception error)
                        {
                            Debug.WriteLine(error);
                        }

                        if (methods != null && methods.Any())
                        {
                            IDSharpMemberInfo? firstMethod = null;

                            foreach (var method in methods)
                            {
                                if (firstMethod != null)
                                {
                                    throw new DSharpCompilerException($"Unable to choice most suitable overloading for \"{name}\"", expression);
                                }
                                if (directRequiredType != null &&
                                    (method is not IDSharpMethodInfo methodMember ||
                                    !methodMember.SameSignatureToDelegate(directRequiredType, false)))
                                {
                                    continue;
                                }

                                firstMethod = method;
                                break;
                            }

                            if (firstMethod != null)
                            {
                                result = new(firstMethod);
                                return true;
                            }
                        }
                    }
                    //else if (TryResolveType(identifier, out var typeToken))
                    //{
                    //    var type = Scope.Assembly.GetType(typeToken);
                    //    result = new(type);
                    //    return true;
                    //}
                }

                if (result.IsEmpty && Assembly != null)
                {
                    IDSharpMemberInfo? globalMember = Assembly.GlobalVariables.FirstOrDefault(v => v.Name == name);
                    globalMember ??= Assembly.GlobalFunctions.FirstOrDefault(f => f.Name == name);

                    if (globalMember != null)
                    {
                        result = new(globalMember);
                    }
                    else if (MemberResolver != null)
                    {
                        var member = MemberResolver(this, expression);

                        if (member != null)
                        {
                            result = new(member);
                        }
                    }
                }
            }
            else if (expression.TrySimplifyToLiteral(out var simplifiedLiteral))
            {
                if (Assembly == null)
                {
                    throw new InvalidOperationException($"Unable to get literal type when assembly not provided");
                }

                var type = Assembly.GetType(simplifiedLiteral.Type);
                result = new(type);

                return true;
            }
            else if (expression is ThisExpressionNode thisExpression)
            {
                var currentMember = CurrentMember;

                if (Scope != null && Scope.TryGetClosure(out var closure) &&
                    closure.OriginalType != null)
                {
                    currentMember = closure.OriginalType;
                }
                if (currentMember is not IDSharpType)
                {
                    currentMember = currentMember?.DeclaringType;
                }
                if (currentMember != null && currentMember.IsStatic)
                {
                    ThrowThisIsUnavailable(expression);
                }
                if (currentMember == null)
                {
                    return false;
                }

                result = new(currentMember);
                return true;
            }
            else if (expression is BaseExpressionNode baseExpression)
            {
                var currentMember = CurrentMember;

                if (Scope != null && Scope.TryGetClosure(out var closure) &&
                    closure.OriginalType != null)
                {
                    currentMember = closure.OriginalType;
                }
                if (currentMember is not IDSharpType)
                {
                    currentMember = currentMember?.DeclaringType;
                }
                if (currentMember == null || Assembly == null)
                {
                    return false;
                }
                if (currentMember.IsStatic)
                {
                    ThrowBaseIsUnavailable(expression);
                }

                IDSharpType? type = currentMember as IDSharpType ?? currentMember.DeclaringType;

                if (type == null)
                {
                    return false;
                }

                if (type == Assembly.ObjectType)
                {
                    ThrowBaseIsUnavailable(expression);
                }

                type = type.BaseTypes.FirstOrDefault(t => t.ObjectType != DSharpObjectType.Interface) ?? Assembly.ObjectType;

                result = new(type);

                return true;
            }
            else if (expression is AwaitExpressionNode awaitExpression)
            {
                if (awaitExpression.Expression == null)
                {
                    throw new ArgumentException($"Invalid expression: {awaitExpression}", nameof(expression));
                }

                return TryResolveMember(awaitExpression.Expression, directRequiredType, out result);
            }
            else if (expression is TypeOfExpressionNode)
            {
                if (Assembly == null)
                {
                    return false;
                }

                result = new(Assembly.TypeType);
                return true;
            }
            else if (expression is SizeOfExpressionNode)
            {
                if (Assembly == null)
                {
                    return false;
                }

                result = new(Assembly.Int32Type);
                return true;
            }
            else if (expression is NameOfExpressionNode)
            {
                if (Assembly == null)
                {
                    return false;
                }

                result = new(Assembly.StringType);
                return true;
            }
            else if (expression is CallExpressionNode callExpression)
            {
                bool findMethod = true;

                if (Assembly != null &&
                    callExpression.Callee != null &&
                    callExpression.Callee.TryGetTypeAsDelegateReturnType(Assembly, this, out var delegateType))
                {
                    var delegateInfo = DSharpCustomDelegateType.Create(delegateType);
                    var callingInfo = CreateCallingInfo(delegateInfo.InvokeMethod, callExpression.Arguments, out _);

                    if (callingInfo != null)
                    {
                        result = new(callingInfo);
                        findMethod = false;
                    }
                }

                if (findMethod)
                {
                    result = new(FindMethod(callExpression));
                }
            }
            else if (expression is ArrayAccessExpressionNode arrayExpression)
            {
                result = new(FindIndexer(arrayExpression));
            }
            else if (expression is MemberAccessExpressionNode memberAccess)
            {
                if (memberAccess.Target == null || memberAccess.Member == null)
                {
                    throw new ArgumentException($"Incomplete expression: {expression}", nameof(expression));
                }
                if (!TryResolveMember(memberAccess.Target, directRequiredType, out var memberSearchResult))
                {
                    throw new InvalidOperationException($"Unable to resolve member for expression: {memberAccess.Target}");
                }

                var member = memberSearchResult.MemberInfo;
                var assembly = Assembly;

                if (Assembly != null && memberSearchResult.MethodCallingInfo != null)
                {
                    member = memberSearchResult.MethodCallingInfo.GetReturnType(Assembly)
                        ?? member;
                }
                if (member is not IDSharpType)
                {
                    if (member.TryGetReturnType(out var memberType))
                    {
                        member = memberType;
                    }
                    else
                    {
                        throw new DSharpCompilerException($"Unable to get returning type of \"{member}\"", memberAccess.Target);
                    }
                }

                var typeMember = (IDSharpType)member;

                if (assembly != null)
                {
                    if (memberSearchResult.IsNullable && typeMember.IsValueType())
                    {
                        typeMember = assembly.CreateNullable(typeMember);
                    }
                    else if (typeMember.GenericTemplate == assembly.NullableType &&
                             memberAccess.AccessMode == DSharpMemberAccessMode.NotNullReference ||
                             typeMember.GenericTemplate == assembly.TypedPointerType &&
                             memberAccess.AccessMode == DSharpMemberAccessMode.Pointer)
                    {
                        member = typeMember.GenericParameters.Count > 0 ? typeMember.GenericParameters[0] : null;
                    }
                }

                DSharpCompilerContext context = new(this, member);

                if (!context.TryResolveMember(memberAccess.Member, directRequiredType, out result))
                {
                    return false;
                }
                if (memberAccess.HasAnyNotNullAccess() &&
                    result.MemberInfo.TryGetTypeOrReturnType(out var resultType) &&
                    resultType.IsValueType())
                {
                    result = new(result, true);
                }

                return true;
            }

            if (result.IsEmpty && TypeResolver != null)
            {
                var type = TypeResolver(expression);

                if (type == null)
                {
                    return false;
                }

                result = new(type);
            }

            return !result.IsEmpty;
        }
        public readonly bool TryResolveMember(string name, [NotNullWhen(true)] out IDSharpMemberInfo? result)
        {
            return TryResolveMember(name, false, out result);
        }
        public readonly bool TryResolveType(ExpressionNode typeExpression, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            return TryResolveType(typeExpression, out result, out _);
        }
        public readonly bool TryResolveType(ExpressionNode typeExpression, [NotNullWhen(true)] out DSharpTypeToken? result, [NotNullWhen(true)] out string? name)
        {
            name = null;

            if (typeExpression is IdentifierExpressionNode identifier)
            {
                if (TryResolveType(identifier.Name, identifier.GenericParameters, 0, 0, [], false, out result))
                {
                    name = identifier.GetName(false);
                    return true;
                }
            }
            else if (typeExpression is MemberAccessExpressionNode memberAccess)
            {
                IdentifierExpressionNode? endPointIdentifier = null;
                var memberAccessFull = memberAccess.GetName(false, false);
                var memberAccessName = memberAccess.GetName(false, true);

                do
                {
                    if (memberAccess.Member is IdentifierExpressionNode endIdentifier)
                    {
                        endPointIdentifier = endIdentifier;
                        break;
                    }
                    if (memberAccess.Member is MemberAccessExpressionNode nextMemberAccess)
                    {
                        memberAccess = nextMemberAccess;
                    }
                    else
                    {
                        break;
                    }
                }
                while (true);

                if (endPointIdentifier != null && TryResolveType(memberAccessName, endPointIdentifier.GenericParameters, 0, 0, [], false, out result))
                {
                    name = memberAccessFull;
                    return true;
                }
            }

            result = null;
            return false;
        }
        public readonly bool TryResolveType(TypeInfoNode typeInfo, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            if (TryResolveType(typeInfo, false, out result))
            {
                return true;
            }

            return TryResolveType(typeInfo, true, out result);
        }
        public readonly bool TryResolveType(string name, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            result = null;

            if (Assembly == null || Scope == null)
            {
                return false;
            }
            if (Scope.TryResolveType(name, out var resultType, null))
            {
                result = Assembly.GetTypeToken(resultType);
                return true;
            }

            return false;
        }
        public readonly List<DSharpTypeToken> ResolveTypes(IEnumerable<TypeInfoNode> typeInfos)
        {
            var context = this;
            List<DSharpTypeToken> result = [.. typeInfos.Select(context.ResolveType)];
            return result;
        }
        public readonly DSharpTypeToken ResolveAttributeType(TypeInfoNode typeInfo)
        {
            bool[] nullables = [.. typeInfo.ArrayNullability, typeInfo.IsNullable];
            var fullName = typeInfo.GetSimpleFullName();

            if (!fullName.EndsWith(nameof(Attribute)))
            {
                fullName += nameof(Attribute);
            }
            if (TryResolveType(fullName, typeInfo.GenericParameters, typeInfo.PointerDepth, typeInfo.ArrayDimensions, nullables, true, out var result))
            {
                return result;
            }

            throw new DSharpCompilerException($"Unable to resolve attribute type \"{typeInfo.GetFullName(false, false)}\"", typeInfo);
        }
        public readonly DSharpTypeToken ResolveType(TypeInfoNode typeInfo)
        {
            if (TryResolveType(typeInfo, out var result))
            {
                return result;
            }

            throw new DSharpCompilerException($"Unable to resolve type \"{typeInfo.GetFullName(false, false)}\"", typeInfo);
        }
        public readonly DSharpTypeToken ResolveType(string typeName)
        {
            if (TryResolveType(typeName, out var result))
            {
                return result;
            }

            throw new ArgumentException($"Unable to resolve type \"{typeName}\"", nameof(typeName));
        }
        public readonly IDSharpMemberInfo FindAnyAvailableMember(IdentifierExpressionNode identifier)
        {
            try
            {
                return FindAnyAvailableMember<IDSharpMemberInfo>(identifier.GetName(true));
            }
            catch (Exception error)
            {
                if (Assembly != null && TryResolveType(identifier.Name, identifier.GenericParameters, 0, 0, [], true, out var result))
                {
                    return Assembly.GetType(result);
                }

                throw new InvalidOperationException($"Unable to find any available member for: {identifier}", error);
            }
        }
        public readonly IDSharpMemberInfo FindAnyAvailableMember(string name)
        {
            return FindAnyAvailableMember<IDSharpMemberInfo>(name);
        }
        public readonly T FindAnyAvailableMember<T>(string name)
            where T : IDSharpMemberInfo
        {
            var members = FindAvailableMembers<T>(name);

            if (members.Count == 1)
            {
                return members.First();
            }
            else if (members.Count > 1)
            {
                StringBuilder builder = new();
                builder.AppendLine($"Found multiple members with the same name \"{name}\" in {CurrentMember}");
                int i = 1;

                foreach (var member in members)
                {
                    builder.AppendLine($"{i}: {member}");
                    i++;
                }

                throw new ArgumentException(builder.ToString().TrimEnd(), nameof(name));
            }

            throw new ArgumentException($"Unknown member \"{name}\" at \"{CurrentMember}\"", nameof(name));
        }
        public readonly HashSet<T> FindAvailableMembers<T>(string name)
            where T : IDSharpMemberInfo
        {
            HashSet<T> result = [];

            bool Add(IDSharpMemberInfo member)
            {
                if (member is T typedMember)
                {
                    result.Add(typedMember);
                    return true;
                }

                return false;
            }
            int AddRange(IEnumerable<IDSharpMemberInfo> members)
            {
                int count = 0;

                foreach (var member in members)
                {
                    if (Add(member))
                    {
                        count++;
                    }
                }

                return count;
            }

            if (Scope != null)
            {
                if (Scope.TryGetClosure(out var closure) &&
                    closure.OriginalType != null)
                {
                    AddRange(closure.OriginalType.GetAllLocalMembers(m => m.Name == name, false, false));
                }
                if (Scope.TryGetFirstIterationMethodInfo(out var iterationInfo) &&
                    iterationInfo.TryGetScopedVariable(Scope, name, out var variableField))
                {
                    Add(variableField);
                    return result;
                }
            }
            if (Assembly != null)
            {
                if (TryResolveMember(name, true, out var typeToken))
                {
                    Add(typeToken);
                    return result;
                }

                var variable = Assembly.GetGlobalVariables().FirstOrDefault(f => f.Name == name);
                var functions = Assembly.GetGlobalFunctions().Where(f => f.Name == name);

                if (variable != null)
                {
                    Add(variable);
                }

                AddRange(functions);
            }
            if (CurrentMember == null)
            {
                return result;
            }

            IDSharpType? type = CurrentMember as IDSharpType ?? CurrentMember.DeclaringType;

            if (type == null)
            {
                return result;
            }

            int FindMember(IDSharpType type, Predicate<IDSharpMemberInfo> predicate)
            {
                var properties = type.GetProperties(predicate);
                var fields = type.GetFields(predicate);
                var methods = type.GetMethods(predicate);
                var @events = type.GetEvents(predicate);

                return AddRange(properties) + AddRange(fields) + AddRange(methods) + AddRange(@events);
            }
            int FindBaseTypeMember(IDSharpType type, Predicate<IDSharpMemberInfo> predicate)
            {
                int count = 0;

                foreach (var baseType in type.BaseTypes)
                {
                    count += FindMember(baseType, predicate);
                    count += FindBaseTypeMember(baseType, predicate);
                }

                count += FindMember(type.Assembly.ObjectType, predicate);

                return count;
            }
            int FindInDeclaringType(IDSharpType type)
            {
                if (type.DeclaringType == null)
                {
                    return 0;
                }

                type = type.DeclaringType;
                int count = FindMember(type, m => m.Name == name && m.IsStatic);

                return count + FindInDeclaringType(type);
            }

            AddRange(type.ChildrenTypes.Where(t => t.Name == name));
            FindMember(type, m => m.Name == name);
            FindBaseTypeMember(type, m => m.Name == name &&
                                          (m.Access == DSharpAccessModifier.Public ||
                                           m.Access == DSharpAccessModifier.Protected) &&
                                          (type.ObjectType == DSharpObjectType.Interface ||
                                           (type.ObjectType != DSharpObjectType.Interface &&
                                            m.DeclaringType?.ObjectType != DSharpObjectType.Interface)));

            if (ParentExpression == null)
            {
                FindInDeclaringType(type);
            }

            return result;
        }
        public readonly IEnumerable<IDSharpMemberInfo> GetCallableMembers<T>(string name, DSharpMethodType type)
            where T : IDSharpCallableMember
        {
            IDSharpType? currentType = CurrentMember as IDSharpType ?? CurrentMember?.DeclaringType;
            IEnumerable<IDSharpMemberInfo> members;

            if (CurrentMember is IDSharpMethodInfo methodMember &&
                Scope != null && Scope.TryGetLocalFunction(name, out _, out var localFunction))
            {
                members = localFunction.Enumerate().Where(f => f.MatchType(type));
            }
            else if (currentType == null)
            {
                if (Assembly == null)
                {
                    throw new InvalidOperationException($"Unable to find method when current member and assembly not provided");
                }

                members = Assembly.GetGlobalFunctions().Where(m => m is T && m.Name == name && m.MatchType(type));
            }
            else
            {
                members = currentType.GetAllMembers(m => m.Name == name &&
                                                         m is T callable &&
                                                         callable.MatchType(type));

                if (Scope != null)
                {
                    var extensionMethods = Scope.ResolveAllTypes().Where(t => t.IsStatic)
                                                                  .SelectMany(t => t.Methods.Where(m => m is T &&
                                                                                                        m.Name == name &&
                                                                                                        m.MatchType(type) &&
                                                                                                        m.IsExtension));
                    members = members.Union(extensionMethods);
                }
            }

            return members;
        }
        public readonly DSharpMethodCallingInfo? FindConstructor(IEnumerable<ExpressionNode> parameters)
        {
            var arguments = GetArgumentTypes(parameters);
            return FindConstructor(arguments);
        }
        public readonly DSharpMethodCallingInfo? FindConstructor(params IDSharpTypeProvider[]? parameters)
        {
            if (CurrentMember == null)
            {
                throw new InvalidOperationException("Unable to find constructor with no provided current member");
            }

            var type = (CurrentMember as IDSharpType ?? CurrentMember.DeclaringType)
                ?? throw new InvalidOperationException($"Unable to find constructor using member: {CurrentMember}");

            if (!type.Constructors.Any(m => !m.IsStatic))
            {
                if (parameters != null)
                {
                    throw new ArgumentException($"Unable to find any constructor at {type}");
                }

                return null;
            }

            return FindCallable<IDSharpMethodInfo>(DSharpTypeBuilder.ConstructorName, DSharpMethodType.Constructor, parameters!);
        }
        public readonly DSharpMethodCallingInfo FindMethod(CallExpressionNode callExpression, IDSharpMemberInfo? argumentsMember = null)
        {
            if (callExpression.Callee == null)
            {
                throw new DSharpCompilerException("Incomplete expression", callExpression);
            }

            string name;
            ExpressionNode callee = callExpression.Callee;
            var context = this;

            while (callee is ParenContainedExpressionNode parenContainedExpression)
            {
                callee = parenContainedExpression.GetContent();
            }

            if (callExpression.Callee is MemberAccessExpressionNode memberAccess)
            {
                if (Assembly == null)
                {
                    throw new DSharpCompilerException("Unable to find method with member access without specified assembly builder", callExpression);
                }

                while (memberAccess.Member is MemberAccessExpressionNode accessMember)
                {
                    var type = memberAccess.GetExpressionType(Assembly, context);
                    context.CurrentMember = type;

                    memberAccess = accessMember;
                }

                if (memberAccess.Member == null)
                {
                    throw new DSharpCompilerException("Incomplete expression", memberAccess);
                }

                if (memberAccess.Member is CallExpressionNode memberAccessCallExpression)
                {
                    if (memberAccessCallExpression.Callee == null)
                    {
                        throw new DSharpCompilerException("Incomplete expression", memberAccessCallExpression);
                    }

                    callee = memberAccessCallExpression.Callee;
                }
                else
                {
                    callee = memberAccess.Member;
                }
            }
            if (callee is IdentifierExpressionNode identifier)
            {
                name = identifier.Name;
            }
            else
            {
                throw new DSharpCompilerException("Invalid method or function identifier", callee);
            }

            IDSharpTypeProvider[] parameters;
            IDSharpType[]? genericParameters = null;

            if (argumentsMember == null)
            {
                parameters = GetArgumentTypes(callExpression.Arguments);

                if (identifier.GenericParameters.Count > 0)
                {
                    genericParameters = GetArgumentTypes(identifier.GenericParameters);
                }
            }
            else
            {
                DSharpCompilerContext argumentsContext = Create(this, argumentsMember);
                parameters = argumentsContext.GetArgumentTypes(callExpression.Arguments);

                if (identifier.GenericParameters.Count > 0)
                {
                    genericParameters = argumentsContext.GetArgumentTypes(identifier.GenericParameters);
                }
            }

            try
            {
                return context.FindMethod(name, parameters, genericParameters);
            }
            catch (Exception error)
            {
                throw new DSharpCompilerException($"Unable to find method \"{name}\" with {parameters.Length} parameters", callExpression, error);
            }
        }
        public readonly DSharpMethodCallingInfo FindIndexer(ArrayAccessExpressionNode arrayAccessExpression, IDSharpMemberInfo? argumentsMember = null)
        {
            if (arrayAccessExpression.Array == null)
            {
                throw new ArgumentException($"Invalid expression: {arrayAccessExpression}", nameof(arrayAccessExpression));
            }
            if (Assembly == null)
            {
                throw new InvalidOperationException($"Unable to find indexer when assembly not provided: {arrayAccessExpression}");
            }
            if (arrayAccessExpression.Array.GetExpressionType(Assembly, this) is not IDSharpType arrayType)
            {
                throw new InvalidOperationException($"Unable to get array type: {arrayAccessExpression.Array}");
            }

            IDSharpTypeProvider[] parameters;
            DSharpCompilerContext arrayContext = new(this, arrayType);

            if (argumentsMember == null)
            {
                parameters = GetArgumentTypes(arrayAccessExpression.Arguments);
            }
            else
            {
                DSharpCompilerContext argumentsContext = Create(this, argumentsMember);
                parameters = argumentsContext.GetArgumentTypes(arrayAccessExpression.Arguments);
            }

            try
            {
                return arrayContext.FindIndexer(parameters);
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Unable to find indexer for expression: {arrayAccessExpression}", error);
            }
        }
        public readonly DSharpMethodCallingInfo FindIndexer(params IDSharpTypeProvider[] parameters)
        {
            return FindCallable<IDSharpIndexerInfo>(DSharpTypeBuilder.IndexerName, DSharpMethodType.Default, parameters);
        }
        public readonly DSharpMethodCallingInfo FindMethod(string name, IDSharpTypeProvider[] parameters, IDSharpType[]? genericParameters = null, List<int>? outParametersIndex = null)
        {
            return FindCallable<IDSharpMethodInfo>(name, DSharpMethodType.Default, parameters, genericParameters, outParametersIndex);
        }
        public readonly DSharpMethodCallingInfo FindCallable<T>(string name, DSharpMethodType type, IDSharpTypeProvider[] parameters, IDSharpType[]? genericParameters = null, List<int>? outParametersIndex = null)
            where T : IDSharpCallableMember
        {
            var members = GetCallableMembers<T>(name, type);
            return FindCallable(name, members, parameters, genericParameters, outParametersIndex);
        }
        public readonly DSharpMethodCallingInfo FindCallable(string name, IEnumerable<IDSharpMemberInfo> callables, IDSharpTypeProvider[] parameters, IDSharpType[]? genericParameters = null, List<int>? outParametersIndex = null)
        {
            IDSharpType? currentType = CurrentMember as IDSharpType ?? CurrentMember?.DeclaringType;
            Dictionary<DSharpMethodCallingInfo, IDSharpType[]> callingInfosParameters = [];
            List<Exception> callingExceptions = [];

            bool IsOverriden(IDSharpCallableMember callable)
            {
                foreach (var methodCallingInfo in callingInfosParameters.Keys)
                {
                    if (methodCallingInfo.Callable.OverridenCallable != null)
                    {
                        var currentOverride = methodCallingInfo.Callable.OverridenCallable;
                        bool skipMethod = false;

                        while (currentOverride != null)
                        {
                            if (currentOverride == callable)
                            {
                                skipMethod = true;
                                break;
                            }

                            currentOverride = currentOverride.OverridenCallable;
                        }

                        if (skipMethod)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            foreach (var member in callables)
            {
                if (member is not IDSharpCallableMember callable ||
                    callingInfosParameters.Count > 0 && IsOverriden(callable))
                {
                    continue;
                }

                try
                {
                    var callingInfo = CreateCallingInfo(callable, currentType, parameters, genericParameters, out var filledCallingParameters);

                    if (callingInfo == null)
                    {
                        continue;
                    }

                    callingInfosParameters.Add(callingInfo, filledCallingParameters);
                }
                catch (Exception error)
                {
                    callingExceptions.Add(error);
                }
            }

            if (callingInfosParameters.Count > 0)
            {
                return DSharpMethodCallingInfo.GetMostSuitable(callingInfosParameters);
            }

            Exception? innerException = callingExceptions.LastOrDefault();

            string message = $"Can not find method \"{name}\" in \"{currentType}\" with {parameters.Length} parameters";

            if (parameters.Length > 0)
            {
                message += ":";
                StringBuilder builder = new();
                builder.AppendLine(message);

                for (int i = 0; i < parameters.Length; i++)
                {
                    builder.AppendLine($"{i}: {parameters[i]}");
                }

                message = builder.ToString().TrimEnd();
            }
            if (genericParameters != null && genericParameters.Length > 0)
            {
                message += $" and {genericParameters.Length} generic parameters: ";
                StringBuilder builder = new();
                builder.AppendLine(message);

                for (int i = 0; i < genericParameters.Length; i++)
                {
                    builder.AppendLine($"{i}: {genericParameters[i]}");
                }

                message = builder.ToString().TrimEnd();
            }

            if (innerException == null)
            {
                throw new DSharpException(message);
            }
            else
            {
                throw new DSharpException(message, innerException);
            }
        }
        public readonly DSharpMethodCallingInfo? CreateCallingInfo(IDSharpCallableMember callable, IDSharpType? currentType, IDSharpTypeProvider[] parameters, IDSharpType[]? genericParameters, out IDSharpType[] filledCallingParameters)
        {
            filledCallingParameters = [];

            if (Assembly == null)
            {
                return null;
            }

            IDSharpTypeProvider[]? callingExtensionParameters = null;
            var callableParameters = callable.Parameters;
            var callableGenericParameters = callable.GenericParameters;
            var callingParameters = parameters;
            bool isExtensionCalling = callable.IsExtension && currentType != null;
            bool hasParams = callable.HasParams;
            var parametersContext = ToFirstMethodScope();

            if (isExtensionCalling && currentType != callable.DeclaringType && currentType != null)
            {
                callingExtensionParameters ??= [.. parameters.Prepend(currentType)];
                callingParameters = callingExtensionParameters;
            }
            if ((!hasParams && callableParameters.Count < callingParameters.Length) ||
                (hasParams && callableParameters.Count - 1 > callingParameters.Length))
            {
                return null;
            }

            filledCallingParameters = new IDSharpType[callingParameters.Length];

            for (int i = 0; i < filledCallingParameters.Length; i++)
            {
                var callingParameter = callingParameters[i];
                var parameter = callableParameters[Math.Min(callableParameters.Count - 1, i)];
                callingParameter ??= parameter.Type;
                filledCallingParameters[i] = callingParameter.GetType(parametersContext, parameter.Type);
            }

            return DSharpMethodCallingInfo.Create(Assembly, callable, filledCallingParameters, genericParameters);
        }
        public readonly DSharpMethodCallingInfo? CreateCallingInfo(IDSharpCallableMember callable, IEnumerable<ExpressionNode> parameters, out IDSharpType[] filledCallingParameters)
        {
            var parametersProvider = GetArgumentTypes(parameters);
            return CreateCallingInfo(callable, null, parametersProvider, null, out filledCallingParameters);
        }
        public readonly IDSharpType[] GetArgumentTypes(IEnumerable<TypeInfoNode> typesInfo)
        {
            if (Assembly == null)
            {
                throw new InvalidOperationException("Unable to resolve types when assembly not specified");
            }

            IDSharpType[] parameters = new IDSharpType[typesInfo.Count()];
            int i = 0;

            foreach (var info in typesInfo)
            {
                var typeToken = ResolveType(info);
                parameters[i] = (IDSharpType)Assembly.GetType(typeToken);
                i++;
            }

            return parameters;
        }
        public readonly IDSharpTypeProvider[] GetArgumentTypes(IEnumerable<ExpressionNode> arguments)
        {
            if (Assembly == null)
            {
                throw new InvalidOperationException("Unable to resolve argument types when assembly not specified");
            }

            IDSharpTypeProvider[] parameters = new IDSharpTypeProvider[arguments.Count()];
            int i = 0;

            foreach (var arg in arguments)
            {
                var argumentExpression = arg;

                if (argumentExpression.IsNullExpression())
                {
                    parameters[i] = SameTypeProvider.Instance;
                    i++;
                    continue;
                }
                else if (argumentExpression is DelegateExpressionNode delegateExpression)
                {
                    parameters[i] = new DelegateExpressionTypeProvider(delegateExpression);
                    i++;
                    continue;
                }
                else if (argumentExpression is OutExpressionNode outExpression)
                {
                    if (outExpression.Identifier == null)
                    {
                        throw new DSharpCompilerException("Out expression should contains identifier", argumentExpression);
                    }
                    if (outExpression.Type != null)
                    {
                        var typeInfo = outExpression.Type;

                        if (typeInfo.Name == DSharpAssemblyBuilder.VarName)
                        {
                            parameters[i] = SameTypeProvider.Instance;
                        }
                        else
                        {
                            parameters[i] = new ResolverTypeProvider(Assembly, typeInfo);
                        }

                        i++;
                        continue;
                    }

                    argumentExpression = outExpression.Identifier;
                }

                parameters[i] = new ExpressionTypeProvider(Assembly, argumentExpression);
                i++;
            }

            return parameters;
        }

        private readonly bool TryResolveMember(string name, bool recursive, [NotNullWhen(true)] out IDSharpMemberInfo? result)
        {
            result = null;

            if (Assembly == null)
            {
                return false;
            }

            if (CurrentMember != null && !recursive)
            {
                try
                {
                    result = FindAnyAvailableMember(name);
                    return true;
                }
                catch
                {
                }
            }
            if (MemberResolver != null)
            {
                result = MemberResolver(this, name);

                if (result != null)
                {
                    return true;
                }
            }
            if (TypeResolver != null)
            {
                result = TypeResolver(name);

                if (result != null)
                {
                    return true;
                }
            }

            if (TryResolveType(name, out var resolvedType))
            {
                result = Assembly.GetType(resolvedType);
            }

            return result != null;
        }
        private readonly bool TryResolveType(TypeInfoNode typeInfo, bool simplifyGenerics, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            bool[] nullables = [.. typeInfo.ArrayNullability, typeInfo.IsNullable];
            return TryResolveType(typeInfo.GetSimpleFullName(), typeInfo.GenericParameters, typeInfo.PointerDepth, typeInfo.ArrayDimensions, nullables, simplifyGenerics, out result);
        }
        private readonly bool TryResolveType(string typeName, List<TypeInfoNode> generics, int pointerDepth, int arrayDimension, bool[] nullables, bool simplifyGenerics, [NotNullWhen(true)] out DSharpTypeToken? result)
        {
            result = null;
            List<DSharpTypeToken> genericParameters = [];

            foreach (var generic in generics)
            {
                if (!TryResolveType(generic, out var genericTypeToken))
                {
                    throw new InvalidOperationException($"Unable to resolve generic parameter: {generic}");
                }

                genericParameters.Add(genericTypeToken);

            }

            List<IDSharpType> genericParametersTypes;

            if (Assembly != null)
            {
                var context = this;
                genericParametersTypes = [.. genericParameters.Select(p => (IDSharpType)context.Assembly.GetType(p))];
            }
            else
            {
                genericParametersTypes = [];
            }

            if (typeName == DSharpAssemblyBuilder.VarName)
            {
                if (ParentExpression != null)
                {
                    if (Assembly == null)
                    {
                        throw new InvalidOperationException($"Unable to resolve type because assembly builder not specified");
                    }

                    var member = ParentExpression.GetExpressionType(Assembly, this);

                    if (member != null)
                    {
                        result = Assembly.GetTypeToken(member);
                    }
                }

                return result != null;
            }

            if (Assembly == null || Scope == null)
            {
                return false;
            }
            if (Scope.TryResolveType(typeName, pointerDepth, arrayDimension, nullables, out var resultType, genericParametersTypes))
            {
                result = Assembly.GetTypeToken(resultType);
                return true;
            }

            return false;
        }

        #endregion

        #region Static

        /// <summary>
        /// Create context with next scope
        /// </summary>
        /// <param name="other">Base context</param>
        /// <param name="currentMember">Scope member</param>
        /// <returns>Context with next scope</returns>
        public static DSharpCompilerContext Create(DSharpCompilerContext other, IDSharpMemberInfo currentMember)
        {
            if (other.Compiler != null && currentMember is DSharpMethodBuilder methodInfo)
            {
                return other.Compiler.GetContext(other, methodInfo);
            }

            return new(other, currentMember);
        }

        #endregion
    }
}
