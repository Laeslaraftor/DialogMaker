using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal sealed class DSharpAssemblyDependencies(DSharpAssemblyLoadContext context, DSharpAssemblyFormattedInfo info)
        : IDSharpAssemblyDependencies
    {
        public IDSharpAssemblyDescription this[int index] => DSharpMetadataExtensions.get_Item(this, index);
        public IReadOnlyList<IDSharpAssemblyDescription> Main
        {
            get
            {
                field ??= new DependenciesList(context, info.Dependencies);
                return field;
            }
        }
        public IReadOnlyList<IDSharpAssemblyDescription> Secondary
        {
            get
            {
                field ??= new DependenciesList(context, info.SecondaryDependencies);
                return field;
            }
        }
        public int Count => Main.Count + Secondary.Count;

        #region Enumerable

        public IEnumerator<IDSharpAssemblyDescription> GetEnumerator()
        {
            var main = Main;

            for (int i = 0; i < main.Count; i++)
            {
                yield return main[i];
            }

            var secondary = Secondary;

            for (int i = 0; i < secondary.Count; i++)
            {
                yield return secondary[i];
            }
        }
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Classes

        private sealed class DependenciesList(DSharpAssemblyLoadContext context, DSharpAssemblyHeader[] headers) : IReadOnlyList<IDSharpAssemblyDescription>
        {
            public IDSharpAssemblyDescription this[int index]
            {
                get
                {
                    var descriptions = Descriptions;
                    var description = descriptions[index];

                    if (description == null)
                    {
                        description = new AssemblyDescription(context, headers[index]);
                        descriptions[index] = description;
                    }

                    return description;
                }
            }
            public int Count => headers.Length;

            private AssemblyDescription?[] Descriptions
            {
                get
                {
                    field ??= new AssemblyDescription[headers.Length];
                    return field;
                }
            }

            #region Enumerable

            public IEnumerator<IDSharpAssemblyDescription> GetEnumerator()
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
        private sealed class AssemblyDescription(DSharpAssemblyLoadContext context, DSharpAssemblyHeader header) : IDSharpAssemblyDescription
        {
            public string Name { get; } = header.Name;
            public DSharpAssemblyVersion Version { get; } = header.Version;

#if NET9_0_OR_GREATER
            private readonly Lock _lock = new();
#else
            private readonly object _lock = new();
#endif
            private IDSharpAssembly? _assembly;

            #region Controls

            public IDSharpAssembly Resolve()
            {
                lock (_lock)
                {
                    if (!context.TryGetAssembly(header, out _assembly))
                    {
                        _assembly = context.Load(Name);
                    }
                }

                return _assembly;
            }
            public override string ToString() => DSharpMembersStringFormatter.AssemblyToString(header);

            #endregion
        }

        #endregion
    }
}
