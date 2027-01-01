using DialogMaker.Core.Scripting.Compiler.Formatter;
using DialogMaker.Core.Scripting.Runtime.Generics;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    public sealed class DSharpAssembly : IDSharpAssembly
    {
        private DSharpAssembly(DSharpAssemblyLoadContext context, DSharpAssemblyFormattedInfo info, out DSharpAssemblyData data)
        {
            Context = context;
            Name = info.Name;
            Version = info.Version;
            Dependencies = new DSharpAssemblyDependencies(context, info);

            data = new(this);
            _data = data;
        }

        public DSharpAssemblyLoadContext Context { get; }
        public string Name { get; }
        public DSharpAssemblyVersion Version { get; }
        public IDSharpAssemblyDependencies Dependencies { get; }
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
                field ??= this.GetType(DSharpBuildInTypes.Object);
                return field;
            }
        }

        private DSharpExternalMembersRegistration ExternalMembersRegistration
        {
            get
            {
                field ??= new(this, _data.GenericMemberReferences);
                return field;
            }
        }

        private readonly DSharpAssemblyData _data;
        private readonly Dictionary<IDSharpType, List<IDSharpType>> _genericTypes = [];

        #region Controls

        IDSharpAssembly IDSharpAssemblyDescription.Resolve() => this;

        public DSharpMetadataToken CreateToken(IDSharpMemberInfo memberInfo)
        {
            if (memberInfo is IDSharpGenericMember genericMember)
            {
                return ExternalMembersRegistration.Register(genericMember);
            }

            return _data.CreateToken(memberInfo);
        }
        public IDSharpType MakeGenericType(IDSharpType genericType, params IReadOnlyList<IDSharpType> parameters)
        {
            genericType = genericType.GenericTemplate ?? genericType;

            if (genericType.GenericTypes.Count != parameters.Count)
            {
                throw new ArgumentException($"Generic parameters count not match to generic types count at \"{genericType}\"", nameof(parameters));
            }
            if (genericType.Assembly != this)
            {
                return genericType.Assembly.MakeGenericType(genericType, parameters);
            }
                
            if (_genericTypes.TryGetValue(genericType, out var alreadyCreatedTypes))
            {
                var type = alreadyCreatedTypes.FirstOrDefault(t => t.GenericParameters.SequenceEqual(parameters));

                if (type != null)
                {
                    return type;
                }
            }
            else
            {
                alreadyCreatedTypes = [];
                _genericTypes.Add(genericType, alreadyCreatedTypes);
            }

            DSharpGenericType result = new(ExternalMembersRegistration, genericType, parameters, null);
            alreadyCreatedTypes.Add(result);

            return result;
        }

        public override string ToString() => DSharpMembersStringFormatter.AssemblyToString(new(this));

        #endregion

        #region Type getting

        IDSharpMethodInfo[] IDSharpAssembly.GetGlobalFunctions() => [];
        IDSharpFieldInfo[] IDSharpAssembly.GetGlobalVariables() => [];

        public IDSharpMemberInfo GetType(DSharpMetadataToken metadataToken)
        {
            if (metadataToken.Mode == DSharpMetadataTokenMode.Local)
            {
                if (metadataToken.IsExtra)
                {
                    return _data.ExtraMembers[metadataToken.Index];
                }
                if (metadataToken.IsGeneric)
                {
                    if (_data.GenericMemberReferences.TryGetValue(metadataToken.Type, out var genericReferences) &&
                        metadataToken.Index < genericReferences.Count)
                    {
                        return genericReferences[metadataToken.Index].Resolve();
                    }

                    return ExternalMembersRegistration[metadataToken];
                }

                var members = _data.Members[metadataToken.Type];

                return members[metadataToken.Index];
            }

            return _data.MemberReferences[metadataToken.Index].Resolve();
        }

        public bool TryGetType(string fullName, [NotNullWhen(true)] out IDSharpType? result)
        {
            result = Types.Union(_genericTypes.SelectMany(static p => p.Value)).FirstOrDefault(t => t.FullName == fullName);

            if (result != null)
            {
                return true;
            }

            foreach (var assembly in Dependencies)
            {
                result = assembly.Resolve().Types.FirstOrDefault(t => t.FullName == fullName);

                if (result != null)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Constants

        /// <summary>
        /// D# assembly file extesion (D-Sharp Assembly)
        /// </summary>
        public const string FileExtension = "dsa";

        #endregion

        #region Static

        internal static DSharpAssemblyLoadContext GlobalLoadContext
        {
            get
            {
                field ??= new();
                return field;
            }
        }

        private static readonly ReadOnlyCollection<IDSharpType> _emptyTypes = new([]);

        internal static DSharpAssembly Create(DSharpAssemblyLoadContext context, DSharpAssemblyFormattedInfo info, out DSharpAssemblyData data)
        {
            return new(context, info, out data);
        }

        /// <summary>
        /// Read D# assembly from file by name and create it's instance
        /// </summary>
        /// <param name="name">Name of file that contains D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromName(string name)
        {
            var context = GlobalLoadContext;

            lock (context)
            {
                return context.Load(name);
            }
        }
        /// <summary>
        /// Read D# assembly from file and create it's instance
        /// </summary>
        /// <param name="filePath">Path to file that contains D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromFile(string filePath)
        {
            using FileStream stream = File.OpenRead(filePath);
            var context = GlobalLoadContext;

            lock (context)
            {
                return context.Load(stream);
            }
        }
        /// <summary>
        /// Read D# assembly from byte array and create it's instance
        /// </summary>
        /// <param name="data">Byte array that represents D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromData(byte[] data)
        {
            using MemoryStream stream = new(data);
            var context = GlobalLoadContext;

            lock (context)
            {
                return context.Load(stream);
            }
        }
        /// <summary>
        /// Read D# assembly from stream and create it's instance
        /// </summary>
        /// <param name="stream">Stream that contains D# assembly</param>
        /// <returns>New D# assembly instance that was read from provided stream</returns>
        public static IDSharpAssembly FromStream(Stream stream)
        {
            var context = GlobalLoadContext;

            lock (context)
            {
                return context.Load(stream);
            }
        }

        #endregion
    }
}
