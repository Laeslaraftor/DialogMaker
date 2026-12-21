using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// Base class of member builder
    /// </summary>
    public abstract class DSharpMemberInfoBuilder : IDSharpMemberInfo
    {
        /// <param name="assembly">Assembly that contains this member</param>
        /// <param name="name">Name of member</param>
        /// <param name="metadataToken">Metadata token for identifying member in bytecode</param>
        public DSharpMemberInfoBuilder(DSharpAssemblyBuilder assembly, string name)
        {
            Assembly = assembly;
            Name = name;
        }

        /// <summary>
        /// Assembly that contains this member
        /// </summary>
        public DSharpAssemblyBuilder Assembly { get; }
        public DSharpMetadataToken MetadataToken => GetReference().ReferenceToken;
        public abstract DSharpMetadataTokenType MemberType { get; }
        /// <summary>
        /// Name of this member
        /// </summary>
        public virtual string Name
        {
            get;
            set
            {
                if (field != value)
                {
                    field = value;
                    OnNameChanged(value);
                }
            }
        }
        /// <summary>
        /// Type that declared this member
        /// </summary>
        public abstract IDSharpType? DeclaringType { get; }
        /// <summary>
        /// List of member attributes
        /// </summary>
        public List<IDSharpAttributeData> Attributes { get; } = [];
        /// <summary>
        /// Static flag. This flag means that member can be accessed without object instance
        /// </summary>
        public virtual bool IsStatic { get; set; }
        /// <summary>
        /// Access modifier of this member
        /// </summary>
        public virtual DSharpAccessModifier Access { get; set; } = DSharpAccessModifier.Private;
        public abstract bool IsDeclaration { get; }
        public virtual bool IsUnsafe { get; set; }

        protected abstract IDSharpMemberInfo? MemberGenericTemplate { get; }

        IDSharpAssembly IDSharpMemberInfo.Assembly => Assembly;
        IReadOnlyList<IDSharpAttributeData> IDSharpMemberInfo.Attributes => Attributes;
        IDSharpMemberInfo? IDSharpMemberInfo.GenericTemplate => MemberGenericTemplate;


        #region Controls

        internal virtual void Update()
        {
            foreach (var attribute in Attributes)
            {
                if (attribute is DSharpAttributeDataBuilder attributeBuilder)
                {
                    attributeBuilder.Update();
                }
            }
        }

        /// <summary>
        /// Get reference for current type or member
        /// </summary>
        /// <returns>Information about reference to current type or member</returns>
        public DSharpAssemblyReferencesBuilder.ReferenceInfo GetReference()
        {
            return Assembly.ReferencesBuilder.GetReference(this);
        }

        #endregion

        #region Extra

        protected T CreateMember<T>(Func<T> fabric)
            where T : IDSharpMemberInfo
        {
            return Assembly.CreateMember(fabric);
        }
        protected T CreateMember<T>(IList<T> members, Func<T> fabric)
            where T : IDSharpMemberInfo
        {
            var member = CreateMember(fabric);
            members.Add(member);

            return member;
        }
        protected bool RemoveMember<T>(T member)
            where T : DSharpMemberInfoBuilder
        {
            return Assembly.RemoveMember(member);
        }
        protected bool RemoveMember<T>(IList<T> members, T member)
            where T : DSharpMemberInfoBuilder
        {
            if (members.Remove(member))
            {
                return RemoveMember(member);
            }

            return false;
        }

        protected DSharpTypeToken GetReplacedType(IDSharpType originalType)
        {
            if (DeclaringType == null)
            {
                throw new InvalidOperationException($"Unable to get replaced type for member without declaring type: \"{this}\"");
            }

            var replacedTypes = DeclaringType.GetReplacedTypes();
            return Assembly.GetTypeToken(Assembly.ReplaceGenericParameters(originalType, replacedTypes));
        }

        #endregion

        #region Events

        protected virtual void OnNameChanged(string name)
        {
        }

        #endregion
    }
}
