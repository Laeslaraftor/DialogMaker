using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# attributes data that attached to some member
    /// </summary>
    public interface IDSharpAttributeData
    {
        /// <summary>
        /// Type of D# attribute
        /// </summary>
        public IDSharpType AttributeType { get; }
        /// <summary>
        /// Constructor for initializing attribute instance
        /// </summary>
        public IDSharpMethodInfo? Constructor { get; }
        /// <summary>
        /// Parameters for invoking attribute constructor.
        /// Parameters count always equals to constructor parameters amount.
        /// It always empty when constructor not provided
        /// </summary>
        public ReadOnlyCollection<DSharpPresetValue> ConstructorParameters { get; }
        /// <summary>
        /// Attribute member values. It contains only fields and properties
        /// </summary>
        public ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> MemberValues { get; }

        /// <summary>
        /// Create current attribute data copy
        /// </summary>
        /// <returns>Attribute data that contains identical parameters to current</returns>
        public IDSharpAttributeData Clone();
    }
}
