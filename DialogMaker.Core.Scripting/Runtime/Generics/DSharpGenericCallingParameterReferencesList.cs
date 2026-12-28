using DialogMaker.Core.Scripting.Runtime.References;
using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericCallingParameterReferencesList(IDSharpAssembly assembly, IReadOnlyList<IDSharpParameterInfo> parameters) : IReadOnlyList<IDSharpParameterReference>
    {
        public IDSharpParameterReference this[int index] => GetReference(index);
        public int Count => parameters.Count;

        private readonly List<KeyValuePair<IDSharpParameterInfo, IDSharpParameterReference?>> _references = [];

        #region Controls

        private IDSharpParameterReference GetReference(int index)
        {
            var parameter = parameters[index];
            IDSharpParameterReference result;

            if (index < _references.Count)
            {
                var pair = _references[index];

                if (pair.Value == null || pair.Key != parameter)
                {
                    var reference = CreateReference(parameter);
                    pair = new(parameter, reference);
                    _references[index] = pair;
                }

                result = pair.Value!;
            }
            else
            {
                result = CreateReference(parameter);

                while (_references.Count < index)
                {
                    _references.Add(new(parameters[_references.Count], null));
                }

                _references.Add(new(parameter, result));
            }

            return result;
        }
        private IDSharpParameterReference CreateReference(IDSharpParameterInfo parameter)
        {
            if (parameter is not IDSharpParameterReference reference)
            {
                reference = new DSharpParameterWrapperReference(assembly, parameter);
            }

            return reference;
        }

        #endregion

        #region Enumerable

        public IEnumerator<IDSharpParameterReference> GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
            {
                yield return GetReference(i);
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
