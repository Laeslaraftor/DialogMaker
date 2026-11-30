namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Result of attribute attach availability test
    /// </summary>
    public enum DSharpAttributeAttachAvailabilityResult
    {
        /// <summary>
        /// Attribute can 
        /// </summary>
        CanAttach,
        TypeIsNotAttribute,
        SuchAttributeAlreadyAttachedToMember,
        AttributeIsNotTargetsToMember
    }
}
