namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal class DSharpGenericCallableMember<T>(IDSharpGenericMemberRegistration registration, T genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<T>(registration, genericTemplate, newDeclaringType), IDSharpCallableMember
        where T : IDSharpCallableMember
    {
        public IDSharpType? ReturnType => this.GetReplacedOrOriginalNullable(GenericTemplate.ReturnType);
        public bool CanBeCalledDirectly => GenericTemplate.CanBeCalledDirectly;
        public IReadOnlyList<IDSharpParameterInfo> Parameters
        {
            get
            {
                field ??= new DSharpGenericParametersList(this, GenericTemplate.Parameters);
                return field;
            }
        }
        public IReadOnlyList<IDSharpType> GenericParameters => GenericTemplate.GenericParameters;
        public IDSharpCallableMember? OverridenCallable => GenericTemplate.OverridenCallable;

        #region Controls

        public IEnumerable<IDSharpMethodInfo> GetMethods()
        {
            foreach (var method in GenericTemplate.GetMethods())
            {
                yield return GetGenericMember(method);
            }
        }

        #endregion
    }
}
