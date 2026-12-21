using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    public class DSharpAssembly : IDSharpAssembly
    {
        /// <summary>
        /// List of names that requires for this assembly
        /// </summary>
        public ReadOnlyCollection<string> RequiredAssembliesReferenceName { get; }
        public string Name { get; }
        public ReadOnlyCollection<DSharpType> Types { get; }
        public ReadOnlyCollection<DSharpFieldInfo> GlobalVariables { get; }
        public ReadOnlyCollection<DSharpMethodInfo> GlobalFunctions { get; }

        IReadOnlyCollection<IDSharpType> IDSharpAssembly.Types => Types;

        public IDSharpType ObjectType => throw new NotImplementedException();

        public IReadOnlyList<IDSharpAssembly> Dependencies => throw new NotImplementedException();

        public IDSharpAssemblyMembersInfoProvider MembersInfoProvider => throw new NotImplementedException();

        public IReadOnlyList<IDSharpMemberReference> MemberReferences => throw new NotImplementedException();

        private readonly Dictionary<string, DSharpAssembly> _references = [];

        #region Управление

        public DSharpMemberInfo GetType(DSharpMetadataToken metadataToken)
        {
            throw new NotImplementedException();
        }
        public DSharpType GetType(string fullName)
        {
            return Types.First(t => t.FullName == fullName);
        }
        public DSharpFieldInfo GetGlobalVariable(string name)
        {
            if (!TryGetGlobalVariable(name, out var result))
            {
                throw new ArgumentException($"Unknown global variable: {name}", nameof(name));
            }

            return result;
        }
        public DSharpMethodInfo GetGlobalFunction(string name)
        {
            if (!TryGetGlobalFunction(name, out var result))
            {
                throw new ArgumentException($"Unknown global function: {name}", nameof(name));
            }

            return result;
        }
        public bool TryGetType(string fullName, [NotNullWhen(true)] out IDSharpType? result)
        {
            result = Types.FirstOrDefault(t => t.FullName == fullName);
            return result != null;
        }
        public bool TryGetGlobalVariable(string name, [NotNullWhen(true)] out DSharpFieldInfo? result)
        {
            result = GlobalVariables.FirstOrDefault(v => v.Name == name);
            return result != null;
        }
        public bool TryGetGlobalFunction(string name, [NotNullWhen(true)] out DSharpMethodInfo? result)
        {
            result = GlobalFunctions.FirstOrDefault(f => f.Name == name);
            return result != null;
        }

        IDSharpMemberInfo IDSharpAssembly.GetType(DSharpMetadataToken metadataToken)
        {
            return GetType(metadataToken);
        }

        public IDSharpFieldInfo[] GetGlobalVariables()
        {
            throw new NotImplementedException();
        }

        public IDSharpMethodInfo[] GetGlobalFunctions()
        {
            throw new NotImplementedException();
        }

        IDSharpType IDSharpAssembly.GetType(string fullName)
        {
            return GetType(fullName);
        }

        public List<IDSharpType> GetTypes(string fullName)
        {
            throw new NotImplementedException();
        }

        public List<IDSharpType> GetTypes(string? @namespace, string name)
        {
            throw new NotImplementedException();
        }

        public DSharpMetadataToken CreateToken(IDSharpMemberInfo memberInfo)
        {
            throw new NotImplementedException();
        }

        public IDSharpType MakeGenericType(IDSharpType genericType, params IReadOnlyList<IDSharpType> parameters)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}
