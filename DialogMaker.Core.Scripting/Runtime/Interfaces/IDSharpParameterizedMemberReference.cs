namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# member with parameters
    /// </summary>
    public interface IDSharpParameterizedMemberReference : IDSharpTypeContainedMemberReference
    {
        /// <summary>
        /// Parameters that have referenced member
        /// </summary>
        public IReadOnlyList<IDSharpParameterReference> Parameters { get; }
    }
}
