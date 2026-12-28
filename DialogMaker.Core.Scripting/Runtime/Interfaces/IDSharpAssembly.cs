using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# assembly
    /// </summary>
    public interface IDSharpAssembly
    {
        /// <summary>
        /// List of assemblies from which current dependencies
        /// </summary>
        public IReadOnlyList<IDSharpAssembly> Dependencies { get; }
        /// <summary>
        /// Name of assembly
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// Assembly version
        /// </summary>
        public DSharpAssemblyVersion Version { get; }
        /// <summary>
        /// All types in current assembly
        /// </summary>
        public IReadOnlyList<IDSharpType> Types { get; }
        /// <summary>
        /// Root type of all D# object (<see cref="DSharpBuildInTypes.Object"/>)
        /// </summary>
        public IDSharpType ObjectType { get; }
        /// <summary>
        /// Information about members that contains in current assembly provider
        /// </summary>
        public IDSharpAssemblyMembersInfoProvider MembersInfoProvider { get; }
        /// <summary>
        /// List of references to member. Metadata tokens points to current list
        /// </summary>
        public IReadOnlyList<IDSharpMemberReference> MemberReferences { get; }

        /// <summary>
        /// Get assembly global variables
        /// </summary>
        /// <returns>Array of global variables</returns>
        public IDSharpFieldInfo[] GetGlobalVariables();
        /// <summary>
        /// Get assembly global functions
        /// </summary>
        /// <returns>Array of global functions</returns>
        public IDSharpMethodInfo[] GetGlobalFunctions();

        /// <summary>
        /// Get member by it's metadata token
        /// </summary>
        /// <param name="metadataToken">Member metadata token</param>
        /// <returns>Member with specified metadata token</returns>
        public IDSharpMemberInfo GetType(DSharpMetadataToken metadataToken);
        /// <summary>
        /// Get type by it full name
        /// </summary>
        /// <param name="fullName">Full name of type</param>
        /// <returns>Type with same full name</returns>
        public IDSharpType GetType(string fullName);
        public List<IDSharpType> GetTypes(string fullName);
        public List<IDSharpType> GetTypes(string? @namespace, string name);
        /// <summary>
        /// Try to get type by full name
        /// </summary>
        /// <param name="fullName">Full name of required type</param>
        /// <param name="result">Type with equals full name</param>
        /// <returns>Is type was successfully found</returns>
        public bool TryGetType(string fullName, [NotNullWhen(true)] out IDSharpType? result);

        /// <summary>
        /// Create token for D# member
        /// </summary>
        /// <param name="memberInfo">D# member for referencing to it through token</param>
        /// <returns>Token that points to reference to provided member</returns>
        public DSharpMetadataToken CreateToken(IDSharpMemberInfo memberInfo);
        /// <summary>
        /// Make generic type with provided type parameters
        /// </summary>
        /// <param name="genericType">Generic type which will be used as base</param>
        /// <param name="parameters">
        /// Types that should replace generic parameter in provided type. 
        /// This collections should have same types count to provided type generics
        /// </param>
        /// <returns>Generic type with provided generic parameters</returns>
        public IDSharpType MakeGenericType(IDSharpType genericType, params IReadOnlyList<IDSharpType> parameters);
    }
}
