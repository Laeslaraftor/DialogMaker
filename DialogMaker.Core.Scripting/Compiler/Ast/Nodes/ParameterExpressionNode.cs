using DialogMaker.Core.Scripting.Compiler.Lexer;
using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Ast.Nodes
{
    /// <summary>
    /// Expression that represents parameter declaration
    /// </summary>
    /// <param name="token">Token that represents identifier of parameter</param>
    public partial class ParameterExpressionNode(DSharpToken token) : ExpressionNode(token), IAttributableNode
    {
        /// <summary>
        /// Type of parameter
        /// </summary>
        public TypeInfoNode? Type { get; set; }
        /// <summary>
        /// Parameter mode
        /// </summary>
        public DSharpMethodParameterMode Mode { get; set; }
        /// <summary>
        /// Expression of default value
        /// </summary>
        public ExpressionNode? DefaultValueExpression { get; set; }
        /// <summary>
        /// Parameter attributes
        /// </summary>
        public List<AttributeNode> Attributes { get; set; } = [];

        #region Static

        /// <summary>
        /// Parse parameter expression starts with current token
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <param name="allowType">Allow parameter type definition</param>
        /// <param name="allowDefaultValue">Allow default value definition</param>
        /// <param name="allowModes">Allow different parameter modes (this, ref, out)</param>
        /// <returns>Parsed parameter expression</returns>
        public static ParameterExpressionNode Parse(AstParserStream stream, bool allowType = true, bool allowDefaultValue = true, bool allowModes = true)
        {
            var attributes = AttributeNode.ParseAll(stream);

            DSharpMethodParameterMode mode = DSharpMethodParameterMode.Default;

            if (allowModes)
            {
                if (stream.Check(DSharpTokenType.Ref))
                {
                    mode = DSharpMethodParameterMode.Ref;
                    stream.Eat(DSharpTokenType.Ref);
                }
                else if (stream.Check(DSharpTokenType.This))
                {
                    mode = DSharpMethodParameterMode.This;
                    stream.Eat(DSharpTokenType.This);
                }
                else if (stream.Check(DSharpTokenType.Out))
                {
                    mode = DSharpMethodParameterMode.Out;
                    stream.Eat(DSharpTokenType.Out);
                }
                else if (stream.Check(DSharpTokenType.Params))
                {
                    mode = DSharpMethodParameterMode.Params;
                    stream.Eat(DSharpTokenType.Params);
                }
            }

            TypeInfoNode? typeInfo = null;

            if (allowType)
            {
                typeInfo = TypeInfoNode.Parse(stream, true, true);
            }
            
            var identifier = stream.Eat(DSharpTokenType.Identifier);

            ParameterExpressionNode result = new(identifier)
            {
                Mode = mode,
                Type = typeInfo,
                Attributes = attributes
            };
            attributes.SetParent(result);
            typeInfo?.Parent = result;

            if (stream.Check(DSharpTokenType.Assign))
            {
                if (!allowDefaultValue)
                {
                    stream.ThrowPositionException("Parameter default value not allowed in current context");
                }

                stream.Eat(DSharpTokenType.Assign);
                result.DefaultValueExpression = ParseExpression(stream);
                result.DefaultValueExpression.Parent = result;
            }

            return result;
        }
        /// <summary>
        /// Parse list of parameters
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <param name="endToken">Token that indicated end of parameters list</param>
        /// <param name="allowType">Allow parameter type definition</param>
        /// <param name="allowDefaultValue">Allow default value definition</param>
        /// <returns>List of parsed parameters</returns>
        public static List<ParameterExpressionNode> ParseMultiple(AstParserStream stream, DSharpTokenType endToken = DSharpTokenType.RightParen, bool allowType = true, bool allowDefaultValue = true)
        {
            List<ParameterExpressionNode> buffer = [];
            ParseMultiple(stream, buffer, endToken, allowType, allowDefaultValue);

            return buffer;
        }
        /// <summary>
        /// Parse list of parameters
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <param name="buffer">Buffer for writing parsed parameters</param>
        /// <param name="endToken">Token that indicated end of parameters list</param>
        /// <param name="allowType">Allow parameter type definition</param>
        /// <param name="allowDefaultValue">Allow default value definition</param>
        public static void ParseMultiple(AstParserStream stream, List<ParameterExpressionNode> buffer, DSharpTokenType endToken = DSharpTokenType.RightParen, bool allowType = true, bool allowDefaultValue = true)
        {
            while (!stream.Check(endToken))
            {
                var parameter = Parse(stream, allowType, allowDefaultValue);
                buffer.Add(parameter);

                if (!ArrayExpressionNode.CheckTokenAfterComma(stream, endToken))
                {
                    stream.ThrowPositionException("Expected parameter");
                }
            }
        }

        #endregion
    }
}
