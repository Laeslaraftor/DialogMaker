using DialogMaker.Core.Scripting.Runtime;
using System.Collections;

namespace DialogMaker.Core.Scripting.Compiler.Builders.References
{
    internal class DSharpParameterReferenceBuildersList(IDSharpReferencesProvider referencesProvider, IReadOnlyList<IDSharpParameterInfo> parameters) 
        : IReadOnlyList<IDSharpParameterReference>
    {
        public IDSharpParameterReference this[int index]
        {
            get
            {
                lock (parameters)
                {
                    if (_references.Length != parameters.Count)
                    {
                        Update();
                    }

                    var result = _references[index];

                    if (result.Key != parameters[index])
                    {
                        Update();
                        result = _references[index];
                    }

                    return result.Value;
                }
            }
        }
        public int Count => parameters.Count;

        private KeyValuePair<IDSharpParameterInfo, IDSharpParameterReference>[] _references = [];

        #region Controls

        private void Update()
        {
            KeyValuePair<IDSharpParameterInfo, IDSharpParameterReference>[] references = new KeyValuePair<IDSharpParameterInfo, IDSharpParameterReference>[parameters.Count];

            for (int i = 0; i < references.Length; i++)
            {
                var parameter = parameters[i];
                DSharpParameterReferenceBuilder reference = new(referencesProvider, parameter);
                references[i] = new(parameter, reference);
            }

            _references = references;
        }

        #endregion

        #region Enumeration

        public IEnumerator<IDSharpParameterReference> GetEnumerator()
        {
            if (_references.Length != parameters.Count)
            {
                Update();
            }

            for (int i = 0; i < parameters.Count; i++)
            {
                yield return _references[i].Value;
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
