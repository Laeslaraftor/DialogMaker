using DialogMaker.Core.Scripting.Compiler.Builders.References;
using DialogMaker.Core.Scripting.Runtime;
using System.Collections;
using static DialogMaker.Core.Scripting.Compiler.Builders.DSharpAssemblyReferencesBuilder;

/*

D# Member references!!

1. DSharpMetadataToken contains reference index, 
   all references stores inside assembly (something like IDSharpMemberReference[]) for excluding duplicating.
   One reference per member!
2. There two types of references: local and external.
   Local references creates only for members inside current assembly and contains only member type and index.
   Local references does not counts because there are representation of local metadata tokens that directly points to members.
   External references creates in any other situation and it describes member 
   which used for searching required member in dependency assemblies.
*/

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// Member references inside assembly builder
    /// </summary>
    /// <param name="owner">Assembly that should owns references</param>
    public sealed class DSharpAssemblyReferencesBuilder(IDSharpAssembly owner) : IDSharpReferencesProvider, IReadOnlyCollection<ReferenceInfo>
    {
        /// <summary>
        /// Assembly that owns references
        /// </summary>
        public IDSharpAssembly Owner { get; } = owner;
        /// <summary>
        /// References count. Local references not counts
        /// </summary>
        public int Count => _memberReferences.Count;

        private readonly Dictionary<IDSharpMemberInfo, ReferenceInfo> _memberReferences = [];
        private readonly Dictionary<IDSharpMemberInfo, ReferenceInfo> _localMemberReferences = [];

        #region Controls

        IDSharpMemberReference IDSharpReferencesProvider.GetReference(IDSharpMemberInfo memberInfo) => GetReference(memberInfo).Reference;

        /// <summary>
        /// Check member availability for creating reference for it.
        /// References can be created only for types that contains in owner assembly or
        /// for types that contains in dependency assemblies
        /// </summary>
        /// <param name="memberInfo">Member for check</param>
        /// <returns><c>True</c> when reference can be created for provided member, otherwise - <c>False</c></returns>
        public bool CanCreateReference(IDSharpMemberInfo memberInfo)
        {
            var memberAssembly = memberInfo.Assembly;

            if (memberAssembly == Owner)
            {
                return true;
            }

            static bool CheckDependencies(IDSharpAssembly assembly, IDSharpAssembly memberAssembly)
            {
                foreach (var dependency in assembly.Dependencies)
                {
                    if (dependency == memberAssembly ||
                        CheckDependencies(dependency.Resolve(), memberAssembly))
                    {
                        return true;
                    }
                }

                return false;
            }

            return CheckDependencies(Owner, memberAssembly);
        }

        /// <summary>
        /// Get reference index. This index used by tokens 
        /// </summary>
        /// <param name="reference">Reference for which need to find index</param>
        /// <returns>Reference index</returns>
        public int IndexOf(IDSharpMemberReference reference)
        {
            int index = 0;

            foreach (var info in _memberReferences.Values)
            {
                if (info.Reference == reference)
                {
                    return index;
                }

                index++;
            }

            return -1;
        }

        /// <summary>
        /// Get reference on specified index
        /// </summary>
        /// <param name="referenceIndex">Index on which need to get reference</param>
        /// <returns>Information about reference</returns>
        /// <exception cref="ArgumentException">Reference at provided index not exists</exception>
        public ReferenceInfo GetReference(int referenceIndex)
        {
            if (referenceIndex >= 0 && referenceIndex < _memberReferences.Count)
            {
                int index = 0;

                foreach (var info in _memberReferences.Values)
                {
                    if (index == referenceIndex)
                    {
                        return info;
                    }

                    index++;
                }
            }

            throw new ArgumentException($"Reference at index \"{referenceIndex}\" not exists", nameof(referenceIndex));
        }
        /// <summary>
        /// Get reference and reference token for specified member
        /// </summary>
        /// <param name="memberInfo">Member for which need to get reference and it's token</param>
        /// <returns>Information about member reference</returns>
        public ReferenceInfo GetReference(IDSharpMemberInfo memberInfo)
        {
            if (memberInfo.Assembly == Owner && _localMemberReferences.TryGetValue(memberInfo, out var referenceInfo))
            {
                return referenceInfo;
            }
            if (_memberReferences.TryGetValue(memberInfo, out referenceInfo))
            {
                return referenceInfo;
            }
            if (!CanCreateReference(memberInfo))
            {
                throw new ArgumentException($"Unable to create reference to \"{memberInfo}\" because it from unknown assembly. Add reference to this assembly first.", nameof(memberInfo));
            }

            referenceInfo = CreateReference(memberInfo);

            if (memberInfo.Assembly == Owner)
            {
                _localMemberReferences.Add(memberInfo, referenceInfo);
            }
            else
            {
                _memberReferences.Add(memberInfo, referenceInfo);
            }

            return referenceInfo;
        }
        /// <summary>
        /// Remove reference to specified member
        /// </summary>
        /// <param name="memberInfo">Member to which need to remove reference</param>
        /// <returns><c>True</c> when reference is successfully removed, otherwise - <c>False</c></returns>
        public bool RemoveReference(IDSharpMemberInfo memberInfo)
        {
            return _memberReferences.Remove(memberInfo);
        }

        private ReferenceInfo CreateReference(IDSharpMemberInfo memberInfo)
        {
            var reference = CreateReference(this, memberInfo);

            if (memberInfo.Assembly == Owner)
            {
                return new(reference, new DSharpLocalTypeToken(memberInfo));
            }

            return new(reference, new DSharpReferenceTypeToken(this, reference));
        }

        #endregion

        #region Enumerable

        public IEnumerator<ReferenceInfo> GetEnumerator() => _memberReferences.Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Static

        internal static IDSharpMemberReference CreateReference(IDSharpReferencesProvider referencesProvider, IDSharpMemberInfo memberInfo)
        {
            if (memberInfo.Assembly == referencesProvider.Owner)
            {
                if (memberInfo is IDSharpType localType)
                {
                    return new DSharpLocalTypeReferenceBuilder(referencesProvider, localType);
                }

                return new DSharpLocalMemberReferenceBuilder(referencesProvider, memberInfo);
            }

            IDSharpMemberReference reference;

            if (memberInfo is IDSharpType type)
            {
                reference = new DSharpTypeReferenceBuilder(referencesProvider, type);
            }
            else if (memberInfo is IDSharpFieldInfo field)
            {
                reference = new DSharpFieldReferenceBuilder(referencesProvider, field);
            }
            else if (memberInfo is IDSharpIndexerInfo indexer)
            {
                reference = new DSharpIndexerReferenceBuilder(referencesProvider, indexer);
            }
            else if (memberInfo is IDSharpPropertyInfo propertyInfo)
            {
                reference = new DSharpPropertyReferenceBuilder(referencesProvider, propertyInfo);
            }
            else if (memberInfo is IDSharpMethodInfo method)
            {
                reference = new DSharpMethodReferenceBuilder(referencesProvider, method);
            }
            else if (memberInfo is IDSharpOperatorInfo @operator)
            {
                reference = new DSharpOperatorReferenceBuilder(referencesProvider, @operator);
            }
            else if (memberInfo is IDSharpEventInfo @event)
            {
                reference = new DSharpEventReferenceBuilder(referencesProvider, @event);
            }
            else
            {
                throw new ArgumentException($"Invalid member type: {memberInfo}", nameof(memberInfo));
            }

            return reference;
        }

        #endregion

        #region Structs

        /// <summary>
        /// Information about member reference
        /// </summary>
        /// <param name="Reference">Reference to some member</param>
        /// <param name="ReferenceToken">Token for finding reference inside current assembly</param>
        public record struct ReferenceInfo(IDSharpMemberReference Reference, DSharpTypeToken ReferenceToken);

        #endregion
    }
}
