using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpAttributeDataReference(IDSharpAttributeData original) : IDSharpAttributeData
    {
        public IDSharpType AttributeType => original.AttributeType;
        public IDSharpMethodInfo? Constructor => original.Constructor;
        public ReadOnlyCollection<DSharpPresetValue> ConstructorParameters => original.ConstructorParameters;
        public ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> MemberValues => original.MemberValues;

        public IDSharpAttributeData Clone() => original.Clone();
    }
}
