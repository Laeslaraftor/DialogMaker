using DialogMaker.Core.Scripting.Runtime;
using System.Collections;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// D# assembly builder dependencies information
    /// </summary>
    public class DSharpAssemblyBuilderDependencies : IDSharpAssemblyDependencies
    {
        /// <summary>
        /// Main assembly dependencies
        /// </summary>
        public List<IDSharpAssembly> Main { get; } = [];
        public IReadOnlyList<IDSharpAssemblyDescription> Secondary
        {
            get
            {
                field ??= new SecondaryDependenciesList(Main);
                return field;
            }
        }
        public IDSharpAssemblyDescription this[int index] => DSharpMetadataExtensions.get_Item(this, index);
        public int Count => Main.Count + Secondary.Count;
        IReadOnlyList<IDSharpAssemblyDescription> IDSharpAssemblyDependencies.Main => Main;

        #region Enumerable

        public IEnumerator<IDSharpAssemblyDescription> GetEnumerator()
        {
            var main = Main;

            for (int i = 0; i < main.Count; i++)
            {
                yield return main[i];
            }

            foreach (var secondary in Secondary)
            {
                yield return secondary;
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Classes

        private sealed class SecondaryDependenciesList(List<IDSharpAssembly> assemblies) : IReadOnlyList<IDSharpAssemblyDescription>
        {
            public IDSharpAssemblyDescription this[int index] => Enumerable.ElementAt(index);
            public int Count => Enumerable.Count();

            private IEnumerable<IDSharpAssemblyDescription> Enumerable
            {
                get
                {
                    field ??= Enumerate();
                    return field;
                }
            }

            #region Controls

            private IEnumerable<IDSharpAssemblyDescription> Enumerate()
            {
                static IEnumerable<IDSharpAssemblyDescription> EnumerateInner(IDSharpAssembly assembly)
                {
                    var main = assembly.Dependencies.Main;

                    for (int i = 0; i < main.Count; i++)
                    {
                        var dependency = main[i];

                        foreach (var inner in EnumerateInner(dependency.Resolve()))
                        {
                            yield return inner;
                        }

                        yield return dependency;
                    }
                }

                for (int i = 0; i < assemblies.Count; i++)
                {
                    var dependency = assemblies[i];

                    foreach (var inner in EnumerateInner(dependency))
                    {
                        yield return inner;
                    }

                    yield return dependency;
                }
            }

            #endregion

            #region Enumerable

            public IEnumerator<IDSharpAssemblyDescription> GetEnumerator() => Enumerable.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            #endregion
        }

        #endregion
    }
}
