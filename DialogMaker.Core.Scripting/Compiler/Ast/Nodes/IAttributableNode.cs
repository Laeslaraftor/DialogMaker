namespace DialogMaker.Core.Scripting.Compiler.Ast.Nodes
{
    /// <summary>
    /// Interface of node to which attributes can be attached
    /// </summary>
    public interface IAttributableNode
    {
        /// <summary>
        /// Attributes that attached to current node
        /// </summary>
        public List<AttributeNode>? Attributes { get; }
    }
}
