namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# assembly types information provider
    /// </summary>
    public interface IDSharpAssemblyMembersInfoProvider
    {
        /// <summary>
        /// All member that contains in assembly
        /// </summary>
        public IReadOnlyDictionary<DSharpMetadataTokenType, IReadOnlyList<IDSharpMemberInfo>> Members { get; }

        /// <summary>
        /// Get information about D# member inside assembly that contains it
        /// </summary>
        /// <param name="memberInfo">Member for which need to get information</param>
        /// <returns>Information about member</returns>
        public DSharpAssemblyMemberInfo GetMemberInfo(IDSharpMemberInfo memberInfo);
        /// <summary>
        /// Get member by assembly information about it
        /// </summary>
        /// <param name="assemblyMemberInfo">Assembly information about member which need to find</param>
        /// <returns>Member that was found by provided information</returns>
        public IDSharpMemberInfo GetMember(DSharpAssemblyMemberInfo assemblyMemberInfo);
    }
}
