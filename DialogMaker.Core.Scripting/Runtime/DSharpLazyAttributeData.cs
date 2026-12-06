using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpLazyAttributeData(IDSharpAssembly assembly, DSharpMetadataToken typeToken, DSharpMetadataToken? constructorToken, DSharpPresetValue[] constructorParameters, KeyValuePair<DSharpMetadataToken, DSharpPresetValue>[] memberValues) 
        : DSharpAttributeData(assembly)
    {
        public override IDSharpType AttributeType
        {
            get
            {
                field ??= Assembly.GetMember<IDSharpType>(typeToken);
                return field;
            }
        }
        public override IDSharpMethodInfo? Constructor
        {
            get
            {
                if (field == null && constructorToken != null)
                {
                    field = Assembly.GetMember<IDSharpMethodInfo>(constructorToken.Value);
                }

                return field;
            }
        }
        public override ReadOnlyCollection<DSharpPresetValue> ConstructorParameters
        {
            get
            {
                field ??= constructorParameters.Length > 0 ? new(constructorParameters) : _emptyConstructorParameters;
                return field;
            }
        }
        public override ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> MemberValues
        {
            get
            {
                if (field == null)
                {
                    if (memberValues.Length > 0)
                    {
                        Dictionary<IDSharpMemberInfo, DSharpPresetValue> parsedMemberValues = new(memberValues.Length);

                        foreach (var info in memberValues)
                        {
                            var member = Assembly.GetType(info.Key);
                            parsedMemberValues.Add(member, info.Value);
                        }

                        field = new(parsedMemberValues);
                    }
                    else
                    {
                        field = _emptyMemberValues;
                    }
                }

                return field;
            }
        }

        #region Static

        private static readonly ReadOnlyCollection<DSharpPresetValue> _emptyConstructorParameters = new([]);
        private static readonly ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> _emptyMemberValues = new(new Dictionary<IDSharpMemberInfo, DSharpPresetValue>());

        #endregion
    }
}
