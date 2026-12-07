using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpReadOnlyMethodCallingInfo(IDSharpCallableMember callable, IReadOnlyList<IDSharpType> parameters, IReadOnlyDictionary<IDSharpType, IDSharpType> genericParameters)
        : DSharpMethodCallingInfo
    {
        public DSharpReadOnlyMethodCallingInfo(IDSharpCallableMember callable)
            : this(callable, [.. callable.Parameters.Select(p => p.Type)], EmptyGenericParameters)
        {
        }
        public DSharpReadOnlyMethodCallingInfo(IDSharpCallableMember callable, DSharpMethodCallingInfo callingInfo)
            : this(callable, callingInfo.Parameters, callingInfo.GenericParameters)
        {
        }

        public override IDSharpCallableMember Callable { get; } = callable;
        public override IReadOnlyList<IDSharpType> Parameters { get; } = parameters.Count > 0 ? (parameters is IList<IDSharpType> writable ? new ReadOnlyCollection<IDSharpType>(writable) : parameters) : EmptyParameters;
        public override IReadOnlyDictionary<IDSharpType, IDSharpType> GenericParameters { get; } = genericParameters.Count > 0 ? (parameters is IDictionary<IDSharpType, IDSharpType> writable ? new ReadOnlyDictionary<IDSharpType, IDSharpType>(writable) : genericParameters) : EmptyGenericParameters;
    }
}
