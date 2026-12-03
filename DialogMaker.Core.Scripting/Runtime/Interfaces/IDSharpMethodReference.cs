namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of reference to D# method
    /// </summary>
    public interface IDSharpMethodReference : IDSharpParameterizedMemberReference
    {
        /// <summary>
        /// Amount of generic parameter on referenced method
        /// </summary>
        public int GenericParametersCount { get; }
    }
}
