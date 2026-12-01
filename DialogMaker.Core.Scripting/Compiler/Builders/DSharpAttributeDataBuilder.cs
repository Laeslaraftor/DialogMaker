using DialogMaker.Core.Scripting.Runtime;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// Builder for D# attribute data
    /// </summary>
    public class DSharpAttributeDataBuilder : IDSharpAttributeData
    {
        public DSharpAttributeDataBuilder(DSharpAssemblyBuilder assembly, IDSharpType attributeType)
        {
            Assembly = assembly;
            AttributeType = attributeType;
            ConstructorParameters = [];
            _memberValues = [];
        }
        public DSharpAttributeDataBuilder(DSharpAssemblyBuilder assembly, Func<IDSharpType> attributeTypeGetter)
        {
            Assembly = assembly;
            AttributeTypeGetter = attributeTypeGetter;
            ConstructorParameters = [];
            _memberValues = [];
        }
        private DSharpAttributeDataBuilder(DSharpAttributeDataBuilder original)
        {
            Assembly = original.Assembly;
            _originalBuilder = original;
            ConstructorParameters = original.ConstructorParameters;
            _memberValues = original._memberValues;
        }

        /// <summary>
        /// Assembly builder that contains current builder
        /// </summary>
        public DSharpAssemblyBuilder Assembly { get; }
        public IDSharpType AttributeType
        {
            get
            {
                if (_originalBuilder != null)
                {
                    return _originalBuilder.AttributeType;
                }
                if (field == null && AttributeTypeGetter != null)
                {
                    field = AttributeTypeGetter();
                    AttributeTypeGetter = null;
                }
                if (field == null)
                {
                    throw new InvalidOperationException("Attribute type not setted");
                }

                return field;
            }
        }
        public IDSharpMethodInfo? Constructor
        {
            get => _originalBuilder?.Constructor ?? field;
            set
            {
                if (field != value)
                {
                    if (value != null &&
                        AttributeType != value.DeclaringType)
                    {
                        throw new DSharpException($"Unable to set constructor \"{value}\" for attribute \"{AttributeType}\" that not declares it");
                    }

                    field = value;
                }
            }
        }
        /// <summary>
        /// <inheritdoc cref="IDSharpAttributeData.ConstructorParameters"/>
        /// </summary>
        public List<DSharpPresetValue> ConstructorParameters { get; }
        public ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> MemberValues
        {
            get
            {
                field ??= new(_memberValues);
                return field;
            }
        }
        public Func<IDSharpType>? AttributeTypeGetter { get; set; }
        internal Action? CompileRequest { get; set; }

        ReadOnlyCollection<DSharpPresetValue> IDSharpAttributeData.ConstructorParameters
        {
            get
            {
                field ??= new(ConstructorParameters);
                return field;
            }
        }

        private readonly Dictionary<IDSharpMemberInfo, DSharpPresetValue> _memberValues;
        private readonly DSharpAttributeDataBuilder? _originalBuilder;

        #region Controls

        internal void Update()
        {
            if (_originalBuilder != null)
            {
                _originalBuilder.Update();
                return;
            }

            _ = AttributeType;
            ValidateParameters();
        }

        /// <summary>
        /// Add value for attribute property or field
        /// </summary>
        /// <param name="memberInfo">Property or attribute for value assignment</param>
        /// <param name="value">Value that need to assign to specified member</param>
        /// <param name="orReplace">Replace value if it already assigned to specified member</param>
        /// <exception cref="DSharpException">Member not contains in current attribute</exception>
        /// <exception cref="DSharpException">Value cannot be assigned to readonly field</exception>
        /// <exception cref="DSharpException">Value cannot be assigned to property without setter</exception>
        /// <exception cref="DSharpException">Values can be assigned only to fields and properties</exception>
        /// <exception cref="DSharpException">Value already assigned</exception>
        public void AddMemberValue(IDSharpMemberInfo memberInfo, DSharpPresetValue value, bool orReplace = false)
        {
            if (_originalBuilder != null)
            {
                _originalBuilder.AddMemberValue(memberInfo, value, orReplace);
                return;
            }
            if (!AttributeType.ContainsMember(memberInfo))
            {
                throw new DSharpException($"Member \"{memberInfo}\" not contains in \"{AttributeType}\"");
            }

            IDSharpType memberReturnType;

            if (memberInfo is IDSharpFieldInfo field)
            {
                if (field.IsReadOnly)
                {
                    throw new DSharpException($"Value cannot be assigned to readonly field \"{field}\"");
                }

                memberReturnType = field.FieldType;
            }
            else if (memberInfo is IDSharpPropertyInfo property)
            {
                if (!property.CanWrite)
                {
                    throw new DSharpException($"Value cannot be assigned to property without setter \"{property}\"");
                }

                memberReturnType = property.PropertyType;
            }
            else
            {
                throw new DSharpException($"Values can be assigned only to fields and properties, got {memberInfo}");
            }

            var valueType = value.GetReturnType(Assembly);

            if (memberReturnType != valueType)
            {
                throw new DSharpException($"Provided value cannot be assigned to \"{memberInfo}\"");
            }
            if (!_memberValues.TryAdd(memberInfo, value))
            {
                if (orReplace)
                {
                    _memberValues[memberInfo] = value;
                    return;
                }

                throw new DSharpException($"Value already assigned for \"{memberInfo}\"");
            }
        }
        /// <summary>
        /// Remove assigned value for specified member
        /// </summary>
        /// <param name="memberInfo">Member for which need to remove assigned value</param>
        /// <returns>Is assigned value successfully removed</returns>
        public bool RemoveMemberValue(IDSharpMemberInfo memberInfo)
        {
            if (_originalBuilder != null)
            {
                return _originalBuilder.RemoveMemberValue(memberInfo);
            }

            return _memberValues.Remove(memberInfo);
        }
        /// <summary>
        /// Clear all assigned values to attribute members
        /// </summary>
        public void ClearMemberValues()
        {
            if (_originalBuilder != null)
            {
                _originalBuilder.ClearMemberValues();
                return;
            }

            _memberValues.Clear();
        }

        /// <summary>
        /// Value provided parameter values for constructor
        /// </summary>
        /// <exception cref="DSharpException">Constructor parameters list should be empty when constructor not provided</exception>
        /// <exception cref="DSharpException">Amount of provided constructor parameters should be equals to constructors parameters count</exception>
        /// <exception cref="DSharpException">"Value that provided for parameter attribute cannot be assigned</exception>
        public void ValidateParameters()
        {
            if (_originalBuilder != null)
            {
                _originalBuilder.ValidateParameters();
                return;
            }
            if (Constructor == null)
            {
                if (ConstructorParameters.Count > 0)
                {
                    throw new DSharpException("Constructor parameters list should be empty when constructor not provided");
                }

                return;
            }
            if (Constructor.ParametersCount != ConstructorParameters.Count)
            {
                throw new DSharpException("Amount of provided constructor parameters should be equals to constructors parameters count");
            }

            var parameters = Constructor.GetParameters();

            for (int i = 0; i < parameters.Length; i++)
            {
                var providedParameterValue = ConstructorParameters[i];
                var providedParameterValueType = providedParameterValue.GetReturnType(Assembly);
                var parameter = parameters[i];

                if (parameter.Type != providedParameterValueType)
                {
                    throw new DSharpException($"Value with type \"{providedParameterValueType}\" that provided for parameter attribute \"{parameter}\" cannot be assigned");
                }
            }
        }

        public IDSharpAttributeData Clone()
        {
            return new DSharpAttributeDataBuilder(this);
        }

        #endregion
    }
}
