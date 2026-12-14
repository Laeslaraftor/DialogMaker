using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Formatter
{
    internal static class DSharpOperatorFormatter
    {
        public static void Write(IDSharpAssembly assembly, IDSharpOperatorInfo operatorInfo, Stream stream)
        {
            DSharpMethodFormatter.WriteCallable(assembly, operatorInfo, stream);
            stream.Write(operatorInfo.Type);
            stream.WriteNullable(operatorInfo.BinaryOperator);
            stream.WriteNullable(operatorInfo.UnaryOperator);
            assembly.CreateToken(operatorInfo.Method).Write(stream);
        }
        public static DSharpLazyOperatorInfo Read(IDSharpAssembly assembly, Stream stream)
        {
            var callableInfo = DSharpMethodFormatter.ReadCallable(assembly, stream);
            var operatorType = stream.Read<DSharpOperatorType>();
            var binaryOperator = stream.ReadNullable<DSharpBinaryOperator>();
            var unaryOperator = stream.ReadNullable<DSharpUnaryOperator>();
            var methodToken = DSharpMetadataToken.Read(stream);

            DSharpOperatorFormattedInfo info = new(callableInfo,
                                                   operatorType,
                                                   binaryOperator, 
                                                   unaryOperator,
                                                   methodToken);

            return new(assembly, info);
        }
    }
}
