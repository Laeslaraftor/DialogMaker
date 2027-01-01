using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime.Generics
{
    internal sealed class DSharpGenericEvent(IDSharpGenericMemberRegistration registration, IDSharpEventInfo genericTemplate, IDSharpGenericType newDeclaringType)
        : DSharpGenericMember<IDSharpEventInfo>(registration, genericTemplate, newDeclaringType), IDSharpEventInfo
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

        #region Controls

        public override string ToString() => DSharpMembersStringFormatter.EventToString(this);

        protected override void WriteAsReference(IDSharpAssembly assembly, Stream stream) => DSharpReferenceFormatter.Write(assembly, this, stream);

        #endregion
    }
}
