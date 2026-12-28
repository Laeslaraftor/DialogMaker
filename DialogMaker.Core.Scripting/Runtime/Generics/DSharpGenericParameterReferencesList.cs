using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericParameterReferencesList(IDSharpAssembly assembly, IReadOnlyList<IDSharpType> genericParameters) 
        : IReadOnlyList<IDSharpTypeReference>
    {
        public IDSharpTypeReference this[int index]
        {
            get
            {
                var type = genericParameters[index];

                if (type is IDSharpTypeReference reference)
                {
                    return reference;
                }

                return assembly.MembersInfoProvider.GetReference<IDSharpTypeReference>(type);
            }
        }
        public int Count => genericParameters.Count;

        #region Enumerable

        public IEnumerator<IDSharpTypeReference> GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
            {
                yield return this[i];
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
