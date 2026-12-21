namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericEvent(IDSharpAssembly assembly, IDSharpEventInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<IDSharpEventInfo>(assembly, genericTemplate, newDeclaringType), IDSharpEventInfo
    {
        public IDSharpType EventType => this.GetReplacedOrOriginal(GenericTemplate.EventType);
        public IDSharpMethodInfo AddMethod => GetGenericMember(GenericTemplate.AddMethod);
        public IDSharpMethodInfo RemoveMethod => GetGenericMember(GenericTemplate.RemoveMethod);
        public IDSharpFieldInfo? HandlersField => GetGenericMemberOrDefault(GenericTemplate.HandlersField);
        public IReadOnlyList<IDSharpEventInfo> ImplementedEvents
        {
            get
            {
                field ??= new DSharpGenericImplementedMembersList<IDSharpEventInfo>(this, GenericTemplate.ImplementedEvents);
                return field;
            }
        }
    }
}
