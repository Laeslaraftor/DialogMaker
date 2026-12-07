using DialogMaker.Core.Scripting.Compiler;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyMemberPresetValue(IDSharpAssembly assembly, DSharpMetadataToken memberToken, bool isMethodAsDelegate, bool isEnumValue) : DSharpPresetValue
    {
        public IDSharpAssembly Assembly { get; } = assembly;
        public override IDSharpMemberInfo? Member
        {
            get
            {
                if (field == null)
                {
                    if (IsMethodAsDelegate)
                    {
                        field = Assembly.GetMember<IDSharpCallableMember>(memberToken);
                    }
                    else if (IsEnumValue)
                    {
                        field = Assembly.GetMember<IDSharpFieldInfo>(memberToken);
                    }
                    else
                    {
                        throw new DSharpException($"Invalid preset value with member \"{Assembly.GetType(memberToken)}\"");
                    }
                }

                return field;
            }
        }
        public override DSharpMethodCallingInfo? CallingInfo => null;
        public override DSharpLiteralValue? LiteralValue => null;
        public override bool IsMethodAsDelegate { get; } = isMethodAsDelegate;
        public override bool IsEnumValue { get; } = isEnumValue;
    }
}
