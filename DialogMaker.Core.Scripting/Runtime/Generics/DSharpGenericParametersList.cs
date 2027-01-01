using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericParametersList(IDSharpGenericMember owner, IReadOnlyList<IDSharpParameterInfo> parameters) 
        : IReadOnlyList<IDSharpParameterInfo>
    {
        public IDSharpParameterInfo this[int index]
        {
            get
            {
                if (_newParameters == null || _newParameters.Length != parameters.Count)
                {
                    _newParameters = new KeyValuePair<IDSharpParameterInfo, DSharpGenericParameterInfo>?[parameters.Count];
                }

                var result = _newParameters[index];

                if (result == null)
                {
                    var template = parameters[index];
                    result = new(template, new(template, owner));
                    _newParameters[index] = result;
                }

                return result.Value.Value;
            }
        }
        public int Count => parameters.Count;

        private KeyValuePair<IDSharpParameterInfo, DSharpGenericParameterInfo>?[]? _newParameters;

        #region Enumerable

        public IEnumerator<IDSharpParameterInfo> GetEnumerator()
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
