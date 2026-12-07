namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpReadOnlyPresetValue(IDSharpMemberInfo? member, DSharpMethodCallingInfo? callingInfo, DSharpLiteralValue? literalValue, bool isMethodAsDelegate, bool isEnumValue) : DSharpPresetValue
    {
        public DSharpReadOnlyPresetValue(IDSharpFieldInfo enumField)
            : this(enumField, null, null, false, true)
        {
            if (!enumField.IsStatic && enumField.DeclaringType?.ObjectType != DSharpObjectType.Enum)
            {
                throw new DSharpException("Provided field is not enum field");
            }
        }
        public DSharpReadOnlyPresetValue(IDSharpMemberInfo member, bool isMethodAsDelegate = false)
            : this(member, null, null, isMethodAsDelegate, false)
        {
            if (!member.IsStatic)
            {
                throw new DSharpException($"Preset value can be created only with static members, got \"{member}\"");
            }
            if (isMethodAsDelegate && member is not IDSharpMethodInfo)
            {
                throw new DSharpException($"Preset value with methods as delegate requires method member, got \"{member}\"");
            }
        }
        public DSharpReadOnlyPresetValue(DSharpLiteralValue literalValue)
            : this(null, null, literalValue, false, false)
        {
        }
        public DSharpReadOnlyPresetValue(DSharpMethodCallingInfo callingInfo)
            : this(null, callingInfo, null, false, false)
        {
        }

        public override IDSharpMemberInfo? Member { get; } = member;
        public override DSharpMethodCallingInfo? CallingInfo { get; } = callingInfo;
        public override DSharpLiteralValue? LiteralValue { get; } = literalValue;
        public override bool IsMethodAsDelegate { get; } = isMethodAsDelegate;
        public override bool IsEnumValue { get; } = isEnumValue;
    }
}
