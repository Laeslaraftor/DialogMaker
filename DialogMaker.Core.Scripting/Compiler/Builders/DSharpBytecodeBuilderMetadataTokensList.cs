using DialogMaker.Core.Scripting.Runtime;
using System.Collections;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    internal sealed class DSharpBytecodeBuilderMetadataTokensList(DSharpBytecodeBuilder builder) : IReadOnlyList<DSharpMetadataToken>
    {
        public DSharpMetadataToken this[int index] => _enumerable.ElementAt(index);
        public int Count => _enumerable.Count();

        private readonly IEnumerable<DSharpMetadataToken> _enumerable = builder.Method.Parameters.Cast<IDSharpParameterInfo>()
                                                                                                 .Select(static p => p.Type)
                                                                                                 .Union(builder.LocalVariables.Cast<IDSharpParameterInfo>()
                                                                                                                              .Select(static p => p.Type))
                                                                                                 .Union(builder.Instructions.SelectMany(static i => i.GetReferencedMembers()))
                                                                                                 .Distinct()
                                                                                                 .Select(m => (DSharpMetadataToken)builder.Method.Assembly.GetTypeToken(m));

        #region Controls

        public IEnumerator<DSharpMetadataToken> GetEnumerator()
        {
            return _enumerable.GetEnumerator();
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
