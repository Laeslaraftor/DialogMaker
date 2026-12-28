namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal interface IDSharpGenericMember : IDSharpMemberInfo, IDSharpGenericReplacedTypesProvider, IDSharpTypeContainedMemberReference
    {
        /// <summary>
        /// <inheritdoc cref="IDSharpMemberInfo.MemberType"/>
        /// </summary>
        public new DSharpMetadataTokenType MemberType { get; }
    }
}
