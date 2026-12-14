using DialogMaker.Core.Scripting.Compiler.Formatter;

namespace DialogMaker.Core.Scripting.Runtime
{
    public abstract class DSharpEventInfo(IDSharpAssembly assembly, DSharpMemberFormattedInfo memberInfo)
        : DSharpMemberInfo(assembly, memberInfo), IDSharpEventInfo
    {
        public abstract IDSharpType EventType { get; }
        public abstract IDSharpMethodInfo AddMethod { get; }
        public abstract IDSharpMethodInfo RemoveMethod { get; }
        public abstract IDSharpFieldInfo? HandlersField { get; }
        public abstract IReadOnlyList<IDSharpEventInfo> ImplementedEvents { get; }
    }
}
