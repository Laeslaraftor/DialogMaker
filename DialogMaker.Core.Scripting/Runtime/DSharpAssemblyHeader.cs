using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# assembly header with base information such as name and version
    /// </summary>
    public readonly struct DSharpAssemblyHeader(string name, DSharpAssemblyVersion version) 
        : IEquatable<DSharpAssemblyHeader>, IEquatable<IDSharpAssemblyDescription>
    {
        public DSharpAssemblyHeader(IDSharpAssemblyDescription description)
            : this(description.Name, description.Version)
        {
        }

        /// <summary>
        /// Assembly name
        /// </summary>
        public string Name { get; } = name;
        /// <summary>
        /// Assembly version
        /// </summary>
        public DSharpAssemblyVersion Version { get; } = version;


        #region Controls

        public override bool Equals([NotNullWhen(true)] object? obj)
        {
            if (obj is DSharpAssemblyHeader header)
            {
                return Equals(header);
            }
            else if (obj is IDSharpAssemblyDescription description)
            {
                return Equals(description);
            }

            return false;
        }
        public bool Equals(DSharpAssemblyHeader other)
        {
            return Name == other.Name &&
                   Version == other.Version;
        }
        public bool Equals(IDSharpAssemblyDescription? other)
        {
            return other != null &&
                   Name == other.Name &&
                   Version == other.Version;
        }
        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Version);
        }
        public override string ToString() => DSharpMembersStringFormatter.AssemblyToString(this);

        #endregion

        #region Operators

        public static bool operator ==(DSharpAssemblyHeader l, DSharpAssemblyHeader r) => l.Equals(r);
        public static bool operator !=(DSharpAssemblyHeader l, DSharpAssemblyHeader r) => !l.Equals(r);

        #endregion
    }
}
