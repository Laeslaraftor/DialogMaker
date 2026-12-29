using System.Runtime.InteropServices;
using System.Globalization;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# assembly version
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct DSharpAssemblyVersion
        : IEquatable<DSharpAssemblyVersion>
    {
        public DSharpAssemblyVersion(string version)
        {
            var parts = version.Split('.');

            if (parts.Length != 4)
            {
                throw new ArgumentException($"Version should consist with 4 parts with dot separator: Major.Minor.Build.Revision");
            }

            try
            {
                Major = int.Parse(parts[0], CultureInfo.InvariantCulture);
            }
            catch (Exception error)
            {
                throw new ArgumentException($"Unable to parse major version number with value: \"{parts[0]}\"", error);
            }
            try
            {
                Minor = int.Parse(parts[1], CultureInfo.InvariantCulture);
            }
            catch (Exception error)
            {
                throw new ArgumentException($"Unable to parse minor version number with value: \"{parts[1]}\"", error);
            }
            try
            {
                Build = int.Parse(parts[2], CultureInfo.InvariantCulture);
            }
            catch (Exception error)
            {
                throw new ArgumentException($"Unable to parse build number with value: \"{parts[2]}\"", error);
            }
            try
            {
                Revision = int.Parse(parts[3], CultureInfo.InvariantCulture);
            }
            catch (Exception error)
            {
                throw new ArgumentException($"Unable to parse revision number with value: \"{parts[3]}\"", error);
            }
        }
        public DSharpAssemblyVersion(int major, int minor, int build, int revision)
        {
            Major = major;
            Minor = minor;
            Build = build;
            Revision = revision;
        }

        /// <summary>
        /// Major version number
        /// </summary>
        public int Major { get; }
        /// <summary>
        /// Minor version number
        /// </summary>
        public int Minor { get; }
        /// <summary>
        /// Build number
        /// </summary>
        public int Build { get; }
        /// <summary>
        /// Revision number
        /// </summary>
        public int Revision { get; } 

        #region Controls

        public override bool Equals(object? obj)
        {
            return obj is DSharpAssemblyVersion other && Equals(other);
        }
        public bool Equals(DSharpAssemblyVersion other)
        {
            return Major == other.Major &&
                   Minor == other.Minor &&
                   Build == other.Build &&
                   Revision == other.Revision;
        }
        public override int GetHashCode()
        {
            return HashCode.Combine(Major, Minor, Build, Revision);
        }
        public override string ToString()
        {
            return $"{Major}.{Minor}.{Build}.{Revision}";
        }

        #endregion

        #region Operators

        public static bool operator ==(DSharpAssemblyVersion l, DSharpAssemblyVersion r) => l.Equals(r);
        public static bool operator !=(DSharpAssemblyVersion l, DSharpAssemblyVersion r) => !l.Equals(r);
        public static bool operator >(DSharpAssemblyVersion l, DSharpAssemblyVersion r)
        {
            if (l.Major > r.Major)
            {
                return true;
            }
            else if (l.Major == r.Major)
            {
                if (l.Minor > r.Minor)
                {
                    return true;
                }
                else if (l.Minor == r.Minor)
                {
                    if (l.Build > r.Build)
                    {
                        return true;
                    }
                    else if (l.Build == r.Build)
                    {
                        return l.Revision > r.Revision;
                    }
                }
            }

            return false;
        }
        public static bool operator >=(DSharpAssemblyVersion l, DSharpAssemblyVersion r)
        {
            if (l.Major > r.Major)
            {
                return true;
            }
            else if (l.Major == r.Major)
            {
                if (l.Minor > r.Minor)
                {
                    return true;
                }
                else if (l.Minor == r.Minor)
                {
                    if (l.Build > r.Build)
                    {
                        return true;
                    }
                    else if (l.Build == r.Build)
                    {
                        return l.Revision >= r.Revision;
                    }
                }
            }

            return false;
        }
        public static bool operator <(DSharpAssemblyVersion l, DSharpAssemblyVersion r)
        {
            if (l.Major < r.Major)
            {
                return true;
            }
            else if (l.Major == r.Major)
            {
                if (l.Minor < r.Minor)
                {
                    return true;
                }
                else if (l.Minor == r.Minor)
                {
                    if (l.Build < r.Build)
                    {
                        return true;
                    }
                    else if (l.Build == r.Build)
                    {
                        return l.Revision < r.Revision;
                    }
                }
            }

            return false;
        }
        public static bool operator <=(DSharpAssemblyVersion l, DSharpAssemblyVersion r)
        {
            if (l.Major < r.Major)
            {
                return true;
            }
            else if (l.Major == r.Major)
            {
                if (l.Minor < r.Minor)
                {
                    return true;
                }
                else if (l.Minor == r.Minor)
                {
                    if (l.Build < r.Build)
                    {
                        return true;
                    }
                    else if (l.Build == r.Build)
                    {
                        return l.Revision <= r.Revision;
                    }
                }
            }

            return false;
        }

        #endregion

        #region Static

        /// <summary>
        /// First version
        /// </summary>
        public static readonly DSharpAssemblyVersion First = new(1, 0, 0, 0);

        /// <summary>
        /// Try to parse D# assembly version from provided string value
        /// </summary>
        /// <param name="value">D# assembly version in format Major.Minor.Build.Revision</param>
        /// <param name="result">D# assembly version that was parsed</param>
        /// <returns><c>True</c> when assembly version successfully parsed, otherwise - <c>False</c></returns>
        public static bool TryParse(string value, out DSharpAssemblyVersion result)
        {
            return TryParse(value, CultureInfo.InvariantCulture, out result);
        }
        /// <summary>
        /// Try to parse D# assembly version from provided string value
        /// </summary>
        /// <param name="value">D# assembly version in format Major.Minor.Build.Revision</param>
        /// <param name="formatProvider">Format provider</param>
        /// <param name="result">D# assembly version that was parsed</param>
        /// <returns><c>True</c> when assembly version successfully parsed, otherwise - <c>False</c></returns>
        public static bool TryParse(string value, IFormatProvider formatProvider, out DSharpAssemblyVersion result)
        {
            var parts = value.Split('.');

            if (parts.Length != 4 ||
                !int.TryParse(parts[0], NumberStyles.Integer, formatProvider, out var major) ||
                !int.TryParse(parts[1], NumberStyles.Integer, formatProvider, out var minor) ||
                !int.TryParse(parts[2], NumberStyles.Integer, formatProvider, out var build) ||
                !int.TryParse(parts[3], NumberStyles.Integer, formatProvider, out var revision))
            {
                result = default;
                return false;
            }

            result = new(major, minor, build, revision);
            return true;
        }

        #endregion
    }
}
