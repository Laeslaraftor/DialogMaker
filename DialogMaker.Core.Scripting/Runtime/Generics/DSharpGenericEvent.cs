namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericEvent(IDSharpAssembly assembly, IDSharpEventInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<IDSharpEventInfo>(assembly, genericTemplate, newDeclaringType), IDSharpEventInfo
    {
        public IDSharpType EventType => this.GetReplacedOrOriginal(GenericTemplate.EventType);
        public IDSharpMethodInfo AddMethod => throw new NotImplementedException();
        public IDSharpMethodInfo RemoveMethod => throw new NotImplementedException();
        public IDSharpFieldInfo? HandlersField => throw new NotImplementedException();
        public IReadOnlyList<IDSharpEventInfo> ImplementedEvents => throw new NotImplementedException();
    }
}
