namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# member that contains in referenced D# type
    /// </summary>
    public interface IDSharpTypeContainedMemberReference : IDSharpMemberReference
    {
        /// <summary>
        /// Reference to D# type that contains referenced member
        /// </summary>
        public IDSharpTypeReference? DeclaringTypeReference { get; }
    }
}
