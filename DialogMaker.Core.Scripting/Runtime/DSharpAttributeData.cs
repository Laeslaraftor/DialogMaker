using DialogMaker.Core.Scripting.Compiler.Formatter;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Base class of runtime D# attribute data
    /// </summary>
    /// <param name="assembly">Assembly that contains current attribute data</param>
    public abstract class DSharpAttributeData(IDSharpAssembly assembly) : IDSharpAttributeData
    {
        /// <summary>
        /// Assembly that contains current attribute data
        /// </summary>
        public IDSharpAssembly Assembly { get; } = assembly;
        public abstract IDSharpType AttributeType { get; }
        public abstract IDSharpMethodInfo? Constructor { get; }
        public abstract ReadOnlyCollection<DSharpPresetValue> ConstructorParameters { get; }
        public abstract ReadOnlyDictionary<IDSharpMemberInfo, DSharpPresetValue> MemberValues { get; }

        #region Controls

        public IDSharpAttributeData Clone()
        {
            return new DSharpAttributeDataReference(this);
        }

        #endregion

        #region Static

        /// <summary>
        /// Read D# attribute data from stream
        /// </summary>
        /// <param name="assembly">Assembly for resolving types</param>
        /// <param name="stream">Stream with attribute data</param>
        /// <returns>D# attribute data</returns>
        public static DSharpAttributeData Read(IDSharpAssembly assembly, Stream stream)
        {
            return DSharpAttributeDataFormatter.Read(assembly, stream);
        }
        /// <summary>
        /// Read D# attribute data from stream
        /// </summary>
        /// <param name="assembly">Assembly for resolving types</param>
        /// <param name="type">Attribute type</param>
        /// <param name="memberValues">Values that should be assigned to attribute members</param>
        /// <returns>D# attribute data</returns>
        public static DSharpAttributeData Create(IDSharpAssembly assembly, IDSharpType type, IDictionary<IDSharpMemberInfo, DSharpPresetValue>? memberValues = null)
        {
            return new DSharpReadOnlyAttributeData(assembly, type, null, null, memberValues);
        }
        /// <summary>
        /// Read D# attribute data from stream
        /// </summary>
        /// <param name="assembly">Assembly for resolving types</param>
        /// <param name="type">Attribute type</param>
        /// <param name="constructor">Attribute type constructor that will be used for initializing attribute instance</param>
        /// <param name="constructorParameters">Parameters for invoking provided constructor</param>
        /// <param name="memberValues">Values that should be assigned to attribute members</param>
        /// <returns>D# attribute data</returns>
        public static DSharpAttributeData Create(IDSharpAssembly assembly, IDSharpType type, IDSharpMethodInfo constructor, IList<DSharpPresetValue> constructorParameters, IDictionary<IDSharpMemberInfo, DSharpPresetValue>? memberValues = null)
        {
            if (constructor.Parameters.Count != constructorParameters.Count)
            {
                throw new ArgumentException("Constructor parameters should be equals to parameters amount that provided constructor have");
            }

            return new DSharpReadOnlyAttributeData(assembly, type, constructor, constructorParameters, memberValues);
        }

        #endregion
    }
}
