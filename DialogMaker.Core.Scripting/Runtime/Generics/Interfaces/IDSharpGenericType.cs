namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal interface IDSharpGenericType : IDSharpType, IDSharpGenericMember
    {
        public IDSharpMemberInfo GetGenericMember(IDSharpMemberInfo memberInfo);
    }
}
