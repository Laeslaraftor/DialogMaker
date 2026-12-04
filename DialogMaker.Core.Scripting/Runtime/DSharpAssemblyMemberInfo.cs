namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Information about D# member inside assembly that it contains 
    /// </summary>
    /// <param name="MemberType">Type of member</param>
    /// <param name="Index">Member index among members with same type</param>
    public record struct DSharpAssemblyMemberInfo(DSharpMetadataTokenType MemberType, int Index);
}
