using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public class DSharpAssemblyReferencesBuilder(IDSharpAssembly owner)
    {
        public IDSharpAssembly Owner { get; } = owner;

        private readonly Dictionary<IDSharpMemberInfo, ReferenceInfo> _memberReferences = [];

        #region Controls

        public ReferenceInfo GetReference(IDSharpMemberInfo memberInfo)
        {
            if (_memberReferences.TryGetValue(memberInfo, out var referenceInfo))
            {
                return referenceInfo;
            }

            if (memberInfo.Assembly == Owner)
            {
                referenceInfo = CreateLocalReference(memberInfo);
            }
            else
            {
                referenceInfo = CreateDependencyReference(memberInfo);
            }

            _memberReferences.Add(memberInfo, referenceInfo);

            return referenceInfo;
        }

        private ReferenceInfo CreateLocalReference(IDSharpMemberInfo memberInfo)
        {
            if (memberInfo is IDSharpType type)
            {

            }
        }
        private ReferenceInfo CreateDependencyReference(IDSharpMemberInfo memberInfo)
        {
            throw new NotImplementedException();
        }

        #endregion

        #region Structs

        public record struct ReferenceInfo(IDSharpReference Reference, DSharpTypeToken ReferenceToken);

        #endregion
    }
}
