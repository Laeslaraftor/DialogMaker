using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpEventFormatter
    {
        public static void Write(IDSharpAssembly assembly, IDSharpEventInfo eventInfo, Stream stream)
        {
            DSharpMemberFormatter.Write(assembly, eventInfo, stream);
            assembly.CreateToken(eventInfo.EventType).Write(stream);
            assembly.CreateToken(eventInfo.AddMethod).Write(stream);
            assembly.CreateToken(eventInfo.RemoveMethod).Write(stream);
            DSharpMemberFormatter.WriteNullableToken(assembly, eventInfo.HandlersField, stream);
            DSharpMemberFormatter.WriteAllTokens(assembly, eventInfo.ImplementedEvents, stream);
        }
        public static DSharpLazyEventInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            var memberInfo = DSharpMemberFormatter.Read(assembly, stream);
            var eventTypeToken = DSharpMetadataToken.Read(stream);
            var addMethodToken = DSharpMetadataToken.Read(stream);
            var removeMethodToken = DSharpMetadataToken.Read(stream);
            var handlersFieldToken = DSharpMemberFormatter.ReadNullableToken(stream);
            var implementedEvents = DSharpMemberFormatter.ReadAllTokens(stream);

            DSharpEventFormattedInfo info = new(memberInfo, 
                                                eventTypeToken, 
                                                addMethodToken, 
                                                removeMethodToken, 
                                                handlersFieldToken, 
                                                implementedEvents);

            return new(assembly, info);
        }
    }
}
