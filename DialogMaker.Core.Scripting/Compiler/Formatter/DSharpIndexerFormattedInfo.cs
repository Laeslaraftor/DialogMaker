namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    /// <summary>
    /// Raw indexer formatted information
    /// </summary>
    /// <param name="PropertyInfo">Information about indexer as property</param>
    /// <param name="CallableInfo">Callable indexer information</param>
    public record struct DSharpIndexerFormattedInfo(DSharpPropertyFormattedInfo PropertyInfo, 
                                                    DSharpCallableMemberFormattedInfo CallableInfo);
}
