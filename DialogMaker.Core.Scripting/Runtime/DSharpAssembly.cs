using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    public class DSharpAssembly : IDSharpAssembly
    {
        private DSharpAssembly(DSharpAssemblyFormattedInfo info, out DSharpAssemblyData data)
        {
            Name = info.Name;
            Version = info.Version;

            data = new(this);
            _data = data;
        }

        public string Name { get; }
        public DSharpAssemblyVersion Version { get; }
        public IReadOnlyList<IDSharpAssembly> Dependencies => throw new NotImplementedException();
        public IReadOnlyList<IDSharpType> Types
        {
            get
            {
                if (field == null)
                {
                    if (_data.Members.TryGetValue(DSharpMetadataTokenType.TypeDefinition, out var typesList))
                    {
                        field = new CastList<IDSharpMemberInfo, IDSharpType>(typesList, static m => (IDSharpType)m);
                    }
                    else
                    {
                        field = _emptyTypes;
                    }
                }

                return field;
            }
        }
        public IDSharpAssemblyMembersInfoProvider MembersInfoProvider => _data;
        public IReadOnlyList<IDSharpMemberReference> MemberReferences => _data.MemberReferences;
        public IDSharpType ObjectType
        {
            get
            {
                field ??= GetType(DSharpBuildInTypes.Object);
                return field;
            }
        }

        private readonly DSharpAssemblyData _data;

        #region Controls

        public DSharpMetadataToken CreateToken(IDSharpMemberInfo memberInfo)
        {
            throw new NotImplementedException();
        }
        public IDSharpType MakeGenericType(IDSharpType genericType, params IReadOnlyList<IDSharpType> parameters)
        {
            throw new NotImplementedException();
        }

        #endregion

        #region Type getting

        IDSharpMethodInfo[] IDSharpAssembly.GetGlobalFunctions() => [];
        IDSharpFieldInfo[] IDSharpAssembly.GetGlobalVariables() => [];

        public IDSharpMemberInfo GetType(DSharpMetadataToken metadataToken)
        {
            throw new NotImplementedException();
        }

        public IDSharpType GetType(string fullName)
        {
            throw new NotImplementedException();
        }
        public List<IDSharpType> GetTypes(string fullName)
        {
            throw new NotImplementedException();
        }
        public List<IDSharpType> GetTypes(string? @namespace, string name)
        {
            throw new NotImplementedException();
        }

        public bool TryGetType(string fullName, [NotNullWhen(true)] out IDSharpType? result)
        {
            throw new NotImplementedException();
        }

        #endregion

        #region Constants

        /// <summary>
        /// D# assembly file extesion (D-Sharp Assembly)
        /// </summary>
        public const string FileExtension = "dsa";

        #endregion

        #region Static

        private static readonly ReadOnlyCollection<IDSharpType> _emptyTypes = new([]);

        internal static DSharpAssembly Create(DSharpAssemblyFormattedInfo info, out DSharpAssemblyData data) => new(info, out data);

        /// <summary>
        /// Read D# assembly from file and create it's instance
        /// </summary>
        /// <param name="filePath">Path to file that contains D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromFile(string filePath)
        {
            using FileStream stream = File.OpenRead(filePath);
            return FromStream(stream);
        }
        /// <summary>
        /// Read D# assembly from byte array and create it's instance
        /// </summary>
        /// <param name="data">Byte array that represents D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromData(byte[] data)
        {
            using MemoryStream stream = new(data);
            return FromStream(stream);
        }
        /// <summary>
        /// Read D# assembly from stream and create it's instance
        /// </summary>
        /// <param name="stream">Stream that contains D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromStream(Stream stream) => DSharpAssemblyFormatter.Read(stream);

        #endregion
    }
}
