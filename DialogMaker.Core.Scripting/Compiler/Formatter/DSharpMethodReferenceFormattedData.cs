namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal record struct DSharpMethodReferenceFormattedData(DSharpParameterizedMemberReferenceFormattedData ParameterizedData,
                                                              int GenericParametersCount);
}
