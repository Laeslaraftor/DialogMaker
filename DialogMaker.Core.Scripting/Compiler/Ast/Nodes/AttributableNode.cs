using DialogMaker.Core.Scripting.Compiler.Lexer;

namespace DialogMaker.Core.Scripting.Compiler.Ast.Nodes
{
    /// <summary>
    /// Node to which can be attached attributes
    /// </summary>
    /// <param name="token">Token that represents attributable node</param>
    public partial class AttributableNode(DSharpToken token) : AstNode(token), IAttributableNode
    {
        public List<AttributeNode>? Attributes { get; set; }
    }
}
