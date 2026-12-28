namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal interface IDSharpGenericMemberRegistration
    {
        public IDSharpAssembly Assembly { get; }

        public DSharpMetadataToken Register(IDSharpGenericMember memberInfo);
    }
}
