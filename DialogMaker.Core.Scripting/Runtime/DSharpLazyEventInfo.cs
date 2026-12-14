using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyEventInfo(IDSharpAssembly assembly, DSharpEventFormattedInfo eventInfo)
        : DSharpEventInfo(assembly, eventInfo.MemberInfo)
    {
        public override IDSharpType EventType => GetMember(eventInfo.EventTypeToken, ref field);
        public override IDSharpMethodInfo AddMethod => GetMember(eventInfo.AddMethodToken, ref field);
        public override IDSharpMethodInfo RemoveMethod => GetMember(eventInfo.RemoveMethodToken, ref field);
        public override IDSharpFieldInfo? HandlersField => GetMember(eventInfo.HandlersFieldToken, ref field);
        public override IReadOnlyList<IDSharpEventInfo> ImplementedEvents => GetMembers(eventInfo.ImplementedEventTokens, ref field);
    }
}
