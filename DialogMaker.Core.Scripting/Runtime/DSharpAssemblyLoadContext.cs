using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Context that contains loaded D# assemblies
    /// </summary>
    public class DSharpAssemblyLoadContext
    {
        /// <summary>
        /// Dictionary of all loaded assemblies and it's headers
        /// </summary>
        public ReadOnlyDictionary<DSharpAssemblyHeader, IDSharpAssembly> Assemblies
        {
            get
            {
                field ??= new(_assemblies);
                return field;
            }
        }

        /// <summary>
        /// Path to directory from which assemblies can be loaded by name
        /// </summary>
        protected virtual string WorkDirectory => Environment.CurrentDirectory;

        private readonly Dictionary<DSharpAssemblyHeader, IDSharpAssembly> _assemblies = [];

        #region Controls

        /// <summary>
        /// Try get already loaded assembly that have same name and equals or greater version
        /// </summary>
        /// <param name="header">Header of required assembly</param>
        /// <param name="result">D# assembly that was found</param>
        /// <returns><c>True</c> when assembly successfully found, otherwise - <c>False</c></returns>
        public bool TryGetAssembly(DSharpAssemblyHeader header, [NotNullWhen(true)] out IDSharpAssembly? result)
        {
            foreach (var info in _assemblies)
            {
                var otherHeader = info.Key;

                if (otherHeader.Name == header.Name &&
                    otherHeader.Version >= header.Version)
                {
                    result = info.Value;
                    return true;
                }
            }

            result = null;
            return false;
        }

        /// <summary>
        /// Try to load D# assembly from file in work directory by name
        /// </summary>
        /// <param name="name">Name of D# assembly file (with extension or without)</param>
        /// <param name="header">Header of loading assembly</param>
        /// <param name="result">D# assembly that was load</param>
        /// <returns>D# assembly loading result</returns>
        public DSharpAssemblyLoadResult TryLoad(string name, out DSharpAssemblyHeader header, out IDSharpAssembly? result)
        {
            var filePath = Path.Combine(WorkDirectory, name);

            if (!File.Exists(filePath))
            {
                filePath += "." + DSharpAssembly.FileExtension;

                if (!File.Exists(filePath))
                {
                    header = default;
                    result = null;
                    return DSharpAssemblyLoadResult.FileNotFound;
                }
            }

            using FileStream stream = File.OpenRead(filePath);

            if (TryLoad(stream, out header, out result))
            {
                return DSharpAssemblyLoadResult.Success;
            }

            return DSharpAssemblyLoadResult.AssemblyWithSameHeaderAlreadyLoaded;
        }

        /// <summary>
        /// Try to load 
        /// </summary>
        /// <param name="stream">Stream of assembly data</param>
        /// <param name="header">Header of loading assembly</param>
        /// <param name="result">D# assembly that was load</param>
        /// <returns><c>True</c> when assembly successfully loaded, otherwise - <c>False</c></returns>
        public bool TryLoad(Stream stream, out DSharpAssemblyHeader header, [NotNullWhen(true)] out IDSharpAssembly? result)
        {
            var startPosition = stream.Position;
            header = DSharpAssemblyFormatter.ReadHeader(stream, readMagic: true);
            stream.Position = startPosition;

            if (_assemblies.ContainsKey(header))
            {
                result = null;
                return false;
            }

            result = DSharpAssemblyFormatter.Read(this, stream);
            _assemblies.Add(new(result), result);

            return true;
        }

        #endregion
    }
}
