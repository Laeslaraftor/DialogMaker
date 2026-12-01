namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Information about D# <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/>
    /// </summary>
    public class DSharpAttributeUsageType(IDSharpType type, IDSharpPropertyInfo inheritedProperty, IDSharpPropertyInfo allowMultipleProperty)
    {
        /// <summary>
        /// D# attribute usage type
        /// </summary>
        public IDSharpType Type { get; } = type;
        /// <summary>
        /// Property that makes attribute inheritable 
        /// </summary>
        public IDSharpPropertyInfo InheritedProperty { get; } = inheritedProperty;
        /// <summary>
        /// Property that allows multiple same attribute in one type
        /// </summary>
        public IDSharpPropertyInfo AllowMultipleProperty { get; } = allowMultipleProperty;

        #region Controls

        /// <summary>
        /// Get attribute usage flag that sets AttributeUsage attribute
        /// </summary>
        /// <param name="attributeData">Attribute data for AttributeUsage attribute</param>
        /// <returns>Attribute usage flags that sets by provided AttributeUsage</returns>
        /// <exception cref="DSharpException">Required attribute data for <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/></exception>
        public DSharpAttributeUsageFlags GetFlags(IDSharpAttributeData attributeData)
        {
            var type = attributeData.AttributeType;

            if (type.FullName != DSharpBuildInTypes.Extra.AttributeUsage)
            {
                throw new DSharpException($"Required attribute data for \"{DSharpBuildInTypes.Extra.AttributeUsage}\", but got \"{type}\"");
            }

            DSharpAttributeUsageFlags result = DSharpAttributeUsageFlags.Inherited;

            if (attributeData.MemberValues.TryGetValue(InheritedProperty, out var inheritedPropertyValue) &&
                inheritedPropertyValue.LiteralValue != null &&
                !inheritedPropertyValue.LiteralValue.Value.AsBool())
            {
                result &= ~DSharpAttributeUsageFlags.Inherited;
            }
            if (attributeData.MemberValues.TryGetValue(AllowMultipleProperty, out var allowMultiplyProperty) &&
                allowMultiplyProperty.LiteralValue != null &&
                allowMultiplyProperty.LiteralValue.Value.AsBool())
            {
                result |= DSharpAttributeUsageFlags.AllowMultiple;
            }
            if (attributeData.ConstructorParameters.Count == 1)
            {
                var targetParameterValue = attributeData.ConstructorParameters[0];

                if (targetParameterValue.Member is IDSharpFieldInfo targetField &&
                    Enum.TryParse<DSharpAttributeUsageFlags>("Target" + targetField.Name, true, out var targetFieldFlag))
                {
                    result |= targetFieldFlag;
                }
            }

            return result;
        }

        #endregion

        #region Constants

        /// <summary>
        /// Inherited property name
        /// </summary>
        public const string InheritedPropertyName = "Inherited";
        /// <summary>
        /// AllowMultiple property name
        /// </summary>
        public const string AllowMultiplePropertyName = "AllowMultiple";

        #endregion

        #region Static

        /// <summary>
        /// Create information about <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/> type
        /// </summary>
        /// <param name="assembly">Assembly for searching <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/> type</param>
        /// <returns>Create information about <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/></returns>
        public static DSharpAttributeUsageType Create(IDSharpAssembly assembly)
        {
            return Create(assembly.GetType(DSharpBuildInTypes.Extra.AttributeUsage));
        }
        /// <summary>
        /// Create information about <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/> type
        /// </summary>
        /// <param name="assembly"><see cref="DSharpBuildInTypes.Extra.AttributeUsage"/> type</param>
        /// <returns>Create information about <see cref="DSharpBuildInTypes.Extra.AttributeUsage"/></returns>
        public static DSharpAttributeUsageType Create(IDSharpType type)
        {
            var inheritedProperty = type.GetProperty(InheritedPropertyName);
            var allowMultipleProperty = type.GetProperty(AllowMultiplePropertyName);

            return new(type, inheritedProperty, allowMultipleProperty);
        }

        #endregion
    }
}
