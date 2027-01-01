using DialogMaker.Core.Scripting.Compiler;
using DialogMaker.Core.Scripting.Compiler.Ast.Nodes;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// Interface of D# type
    /// </summary>
    public interface IDSharpType : IDSharpMemberInfo, IDSharpTypeProvider
    {
        /// <summary>
        /// Is type generic. 
        /// Generic types is template for normal types
        /// </summary>
        public bool IsGeneric { get; }
        /// <summary>
        /// Namespace of this type
        /// </summary>
        public string? Namespace { get; }
        /// <summary>
        /// Type of object
        /// </summary>
        public DSharpObjectType ObjectType { get; }
        /// <summary>
        /// Is type abstract. 
        /// Abstract types can not be instantiated, but it's can contains abstract members
        /// </summary>
        public bool IsAbstract { get; }
        /// <summary>
        /// Is type sealed. Sealed types can not be inherited
        /// </summary>
        public bool IsSealed { get; }
        /// <summary>
        /// Finalizer/destructor of this object.
        /// This property provides finalizer only for current type,
        /// if is this property empty it's not indicates that finalizer 
        /// will not called at all. 
        /// Finalizer always virtual and it may be contained by base type.
        /// Anyway this method always have same signature: <c>protected virtual void Finalize()</c>
        /// </summary>
        public IDSharpMethodInfo? Finalizer { get; }
        /// <summary>
        /// Instance fields initializer. 
        /// This method calls before any constructors and it purposed for 
        /// setting values to fields
        /// </summary>
        public IDSharpMethodInfo? Initializer { get; }
        /// <summary>
        /// Static fields initializer. 
        /// This method calls when type loaded it purposed for 
        /// setting values to fields
        /// </summary>
        public IDSharpMethodInfo? StaticInitializer { get; }
        /// <summary>
        /// Static constructor. It calls when type loaded
        /// </summary>
        public IDSharpMethodInfo? StaticConstructor { get; }
        /// <summary>
        /// Type that used as template to create current type
        /// </summary>
        public new IDSharpType? GenericTemplate { get; }
        /// <summary>
        /// Extra generic type attributes 
        /// </summary>
        public DSharpGenericTypeAttributes GenericAttributes { get; }
        /// <summary>
        /// Attribute usage
        /// </summary>
        public DSharpAttributeUsageFlags AttributeUsageFlags { get; }
        /// <summary>
        /// Generic types that created by this type
        /// </summary>
        public IReadOnlyList<IDSharpType> GenericTypes { get; }
        /// <summary>
        /// List of types that must fill generic types. 
        /// Size of this list must be equals to generic types collection or empty
        /// </summary>
        public IReadOnlyList<IDSharpType> GenericParameters { get; }
        /// <summary>
        /// List of all types from which current type is inherited
        /// </summary>
        public IReadOnlyList<IDSharpType> BaseTypes { get; }
        /// <summary>
        /// List of all types that contains in current type
        /// </summary>
        public IReadOnlyList<IDSharpType> ChildrenTypes { get; }
        /// <summary>
        /// List of type instance constructors
        /// </summary>
        public IReadOnlyList<IDSharpMethodInfo> Constructors { get; }
        /// <summary>
        /// List of all methods
        /// </summary>
        public IReadOnlyList<IDSharpMethodInfo> Methods { get; }
        /// <summary>
        /// List of all properties
        /// </summary>
        public IReadOnlyList<IDSharpPropertyInfo> Properties { get; }
        /// <summary>
        /// List of all fields
        /// </summary>
        public IReadOnlyList<IDSharpFieldInfo> Fields { get; }
        /// <summary>
        /// List of all events
        /// </summary>
        public IReadOnlyList<IDSharpEventInfo> Events { get; }
        /// <summary>
        /// List of all indexers
        /// </summary>
        public IReadOnlyList<IDSharpIndexerInfo> Indexers { get; }
        /// <summary>
        /// List of all cast operators
        /// </summary>
        public IReadOnlyList<IDSharpOperatorInfo> CastOperators { get; }
        /// <summary>
        /// List of all binary and unary operators
        /// </summary>
        public IReadOnlyList<IDSharpOperatorInfo> Operators { get; }

        /// <summary>
        /// Get list of members with specified type
        /// </summary>
        /// <param name="memberType">Type of member which need to get</param>
        /// <returns>Read only list of types with specified type</returns>
        public IReadOnlyList<IDSharpMemberInfo> this[DSharpMetadataTokenType memberType] { get; }
    }
}
