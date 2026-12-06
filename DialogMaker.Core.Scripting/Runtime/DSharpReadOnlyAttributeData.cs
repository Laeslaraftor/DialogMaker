using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpReadOnlyAttributeData(IDSharpAssembly assembly, IDSharpType type, IDSharpMethodInfo? constructor, IList<DSharpPresetValue>? constructorParameters, IDictionary<IDSharpMemberInfo, DSharpPresetValue>? memberValues) 
        : DSharpAttributeData(assembly)
    {
        public override IDSharpType AttributeType { get; } = type;
        public override IDSharpMethodInfo? Constructor { get; } = constructor;
        public override ReadOnlyCollection<DSharpPresetValue> ConstructorParameters { get; } = new(constructorParameters ?? []);
        public override ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> MemberValues { get; } = new(memberValues ?? new Dictionary<IDSharpMemberInfo, DSharpPresetValue>());
    }
}
