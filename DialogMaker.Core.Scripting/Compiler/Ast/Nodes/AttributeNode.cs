using DialogMaker.Core.Scripting.Compiler.Lexer;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DialogMaker.Core.Scripting.Compiler.Ast.Nodes
{
    /// <summary>
    /// Attribute node
    /// </summary>
    /// <param name="token">Token that represents name of attribute</param>
    public partial class AttributeNode(DSharpToken token) : AstNode(token)
    {
        /// <summary>
        /// Type of this attribute
        /// </summary>
        public TypeInfoNode? Type { get; set; }
        /// <summary>
        /// Attribute arguments
        /// </summary>
        public List<ExpressionNode> Arguments { get; set; } = [];
        /// <summary>
        /// Members and it's values
        /// </summary>
        public Dictionary<IdentifierExpressionNode, ExpressionNode> MembersValue { get; } = [];

        #region Controls

        public override string ToString()
        {
            if (Type == null)
            {
                return base.ToString();
            }

            StringBuilder builder = new();
            builder.AppendLine(base.ToString());
            builder.AppendLine($"Type: {Type}");

            if (Arguments.Count > 0)
            {
                builder.AppendLine("Arguments:");

                foreach (var arg in Arguments)
                {
                    builder.AppendLine(arg.ToString().Trim());
                }
            }

            return builder.ToString();
        }

        #endregion

        #region Static

        /// <summary>
        /// Parse one attribute node starts with current token
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <returns>Parsed attribute node</returns>
        public static AttributeNode ParseOne(AstParserStream stream)
        {
            var type = TypeInfoNode.Parse(stream, false, false);
            AttributeNode node = new(type.Token)
            {
                Type = type
            };

            if (stream.Check(DSharpTokenType.LeftParen))
            {
                stream.Eat(DSharpTokenType.LeftParen);
                bool nowParameters = true;

                while (!stream.Check(DSharpTokenType.RightParen))
                {
                    if (nowParameters)
                    {
                        if (stream.Check(DSharpTokenType.Identifier) && stream.Check(DSharpTokenType.Assign, 1))
                        {
                            nowParameters = false;
                            continue;
                        }

                        var valueExpression = ExpressionNode.ParseExpression(stream);
                        node.Arguments.Add(valueExpression);
                    }
                    else
                    {
                        var memberIdentifier = IdentifierExpressionNode.Parse(stream, false);
                        stream.Eat(DSharpTokenType.Assign);
                        var valueExpression = ExpressionNode.ParseExpression(stream);
                        node.MembersValue.Add(memberIdentifier, valueExpression);
                    }

                    if (stream.Check(DSharpTokenType.Comma))
                    {
                        stream.Eat(DSharpTokenType.Comma);
                    }
                }

                stream.Eat(DSharpTokenType.RightParen);
            }

            return node;
        }
        /// <summary>
        /// Parse list of attributes nodes starts with current token
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <param name="buffer">Buffer for storing parsed attribute nodes</param>
        /// <returns>Amount of parsed attribute nodes</returns>
        public static int ParseMany(AstParserStream stream, List<AttributeNode> buffer)
        {
            int count = 0;

            do
            {
                buffer.Add(ParseOne(stream));
                count++;

                if (!stream.Check(DSharpTokenType.Comma))
                {
                    break;
                }

                stream.Eat(DSharpTokenType.Comma);
            }
            while (true);

            return count;
        }
        /// <summary>
        /// Parse list of attributes nodes starts with current token
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <returns>Parsed attribute nodes</returns>
        public static List<AttributeNode> ParseMany(AstParserStream stream)
        {
            List<AttributeNode> result = [];
            ParseMany(stream, result);

            return result;
        }

        /// <summary>
        /// Try parse attributes
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <param name="result">List of parsed attributes</param>
        /// <returns>Returns true if attributes successfully parsed</returns>
        public static bool TryParse(AstParserStream stream, [NotNullWhen(true)] out List<AttributeNode>? result)
        {
            if (!stream.Check(DSharpTokenType.LeftBracket))
            {
                result = null;
                return false;
            }
            
            result = [];

            do
            {
                stream.Eat(DSharpTokenType.LeftBracket);
                ParseMany(stream, result);
                stream.Eat(DSharpTokenType.RightBracket);
            }
            while (stream.Check(DSharpTokenType.LeftBracket));

            return true;
        }
        /// <summary>
        /// Parse attributes starts with current token
        /// </summary>
        /// <param name="stream">Abstract syntax tree parser stream</param>
        /// <returns>List of parsed attributes</returns>
        public static List<AttributeNode> ParseAll(AstParserStream stream)
        {
            if (TryParse(stream, out var attributes))
            {
                return attributes;
            }

            return [];
        }

        #endregion
    }
}
