using DialogMaker.Core.Scripting.Runtime;
using System.Collections;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpTypeReferenceBuildersList(IDSharpReferencesProvider referencesProvider, IReadOnlyList<IDSharpType> types)
        : IReadOnlyList<IDSharpTypeReference>
    {
        public IDSharpTypeReference this[int index]
        {
            get
            {
                lock (types)
                {
                    if (_typeReferences.Length != types.Count)
                    {
                        Update();
                    }

                    var result = _typeReferences[index];

                    if (result.Key != types[index])
                    {
                        Update();
                        result = _typeReferences[index];
                    }

                    return result.Value;
                }
            }
        }
        public int Count => types.Count;

        private KeyValuePair<IDSharpType, IDSharpTypeReference>[] _typeReferences = [];

        #region Controls

        private void Update()
        {
            KeyValuePair<IDSharpType, IDSharpTypeReference>[] references = new KeyValuePair<IDSharpType, IDSharpTypeReference>[types.Count];

            for (int i = 0; i < references.Length; i++)
            {
                var type = types[i];
                var reference = referencesProvider.GetReference(type);

                if (reference is not IDSharpTypeReference typeReference)
                {
                    throw new InvalidOperationException($"Created reference is not type reference for \"{type}\"");
                }

                references[i] = new(type, typeReference);
            }

            _typeReferences = references;
        }

        #endregion

        #region Enumeration

        public IEnumerator<IDSharpTypeReference> GetEnumerator()
        {
            if (_typeReferences.Length != types.Count)
            {
                Update();
            }

            for (int i = 0; i < types.Count; i++)
            {
                yield return _typeReferences[i].Value;
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
