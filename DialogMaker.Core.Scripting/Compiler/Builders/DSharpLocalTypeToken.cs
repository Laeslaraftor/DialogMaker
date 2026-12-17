using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    internal class DSharpLocalTypeToken(IDSharpMemberInfo memberInfo) : DSharpTypeToken
    {
        public override IDSharpAssembly Assembly => memberInfo.Assembly;
        public override DSharpMetadataTokenType Type => memberInfo.MemberType;
        public override DSharpMetadataTokenMode Mode => DSharpMetadataTokenMode.Local;
        public override int Index => memberInfo.Assembly.MembersInfoProvider.Members[memberInfo.MemberType].IndexOf(memberInfo);

        #region Controls

        public override IDSharpMemberInfo Resolve() => memberInfo;

        #endregion
    }
}
