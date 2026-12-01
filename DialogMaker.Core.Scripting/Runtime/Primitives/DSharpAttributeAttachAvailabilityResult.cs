namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Result of attribute attach availability test
    /// </summary>
    public enum DSharpAttributeAttachAvailabilityResult
    {
        /// <summary>
        /// Attribute can be attached
        /// </summary>
        CanAttach,
        /// <summary>
        /// Provided type is not represents attribute
        /// </summary>
        TypeIsNotAttribute,
        /// <summary>
        /// Attribute with such type already attached
        /// </summary>
        SuchAttributeAlreadyAttachedToMember,
        /// <summary>
        /// Attribute is not targets to specified type of member
        /// </summary>
        AttributeIsNotTargetsToMember
    }
}
