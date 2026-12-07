using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw type formatted information
    /// </summary>
    /// <param name="MemberInfo">Raw information about type as member</param>
    /// <param name="IsGeneric"><c>True</c> when type is generic, otherwise - <c>False</c></param>
    /// <param name="ObjectType">D# object type</param>
    /// <param name="Namespace">Namespace that contains type</param>
    /// <param name="VirtualFlags">Virtualizing flags</param>
    /// <param name="GenericAttributes">Attributes for generic type</param>
    /// <param name="AttributeUsageFlags">D# attribute usage flags</param>
    /// <param name="FinalizerToken">Metadata token of method for finalizing instance</param>
    /// <param name="InitializerToken">Metadata token of method for initializing instance before calling constructor</param>
    /// <param name="StaticInitializerToken">Metadata token of method for initializing static fields on type first load</param>
    /// <param name="StaticConstructorToken">Metadata token of static constructor that calls on first type load after initializer</param>
    /// <param name="GenericTemplateToken">Metadata token of generic template that implemented by current type</param>
    /// <param name="GenericTypes">Array of metadata token of generic type that should be replaced by generic parameters in implementation</param>
    /// <param name="GenericParameters">Array of metadata token of types that replaces generic types and implement generic template</param>
    /// <param name="BaseTypes">Array of metadata token of types from which current type inherited</param>
    /// <param name="ChildrenTypes">Array of metadata token of type that contains in current type</param>
    /// <param name="Fields">Array of metadata token of fields</param>
    /// <param name="Constructors">Array of metadata token of constructors</param>
    /// <param name="Methods">Array of metadata token of methods</param>
    /// <param name="Properties">Array of metadata token of properties</param>
    /// <param name="Indexers">Array of metadata token of indexers</param>
    /// <param name="Events">Array of metadata token of events</param>
    /// <param name="CastOperators">Array of metadata token of cast operators</param>
    /// <param name="Operators">Array of metadata token of binary and unary operators</param>
    public record struct DSharpTypeFormattedInfo(DSharpMemberFormattedInfo MemberInfo,
                                                 bool IsGeneric,
                                                 DSharpObjectType ObjectType,
                                                 string? Namespace,
                                                 DSharpVirtualMemberFlags VirtualFlags,
                                                 DSharpGenericTypeAttributes GenericAttributes,
                                                 DSharpAttributeUsageFlags AttributeUsageFlags,
                                                 DSharpMetadataToken? FinalizerToken,
                                                 DSharpMetadataToken? InitializerToken,
                                                 DSharpMetadataToken? StaticInitializerToken,
                                                 DSharpMetadataToken? StaticConstructorToken,
                                                 DSharpMetadataToken? GenericTemplateToken,
                                                 DSharpMetadataToken[] GenericTypes,
                                                 DSharpMetadataToken[] GenericParameters,
                                                 DSharpMetadataToken[] BaseTypes,
                                                 DSharpMetadataToken[] ChildrenTypes,
                                                 DSharpMetadataToken[] Fields,
                                                 DSharpMetadataToken[] Constructors,
                                                 DSharpMetadataToken[] Methods,
                                                 DSharpMetadataToken[] Properties,
                                                 DSharpMetadataToken[] Indexers,
                                                 DSharpMetadataToken[] Events,
                                                 DSharpMetadataToken[] CastOperators,
                                                 DSharpMetadataToken[] Operators);
}
