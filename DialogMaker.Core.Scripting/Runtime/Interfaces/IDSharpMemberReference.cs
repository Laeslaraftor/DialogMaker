namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# type or member
    /// </summary>
    public interface IDSharpMemberReference : IDSharpReference
    {
        /// <summary>
        /// Name of referenced type or member
        /// </summary>
        public string Name { get; }
    }
}
