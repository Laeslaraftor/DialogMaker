namespace DialogMaker.Core.Scripting.Runtime
{
    internal static class DSharpMembersStringFormatter
    {
        public static string AssemblyToString(DSharpAssemblyHeader header)
        {
            return $"Name: {header.Name}, Version: {header.Version}";
        }

        public static string ParameterToString(IDSharpParameterInfo parameter)
        {
            var result = $"{TypeToString(parameter.Type)} {parameter.Name}";

            if (parameter.Mode != DSharpMethodParameterMode.Default)
            {
                return parameter.Mode.ToString().ToLower() + " " + result;
            }

            return result;
        }
        public static string MemberToString(IDSharpMemberInfo memberInfo)
        {
            if (memberInfo.DeclaringType != null)
            {
                return $"{TypeToString(memberInfo.DeclaringType)}.{memberInfo.Name}";
            }

            return memberInfo.Name;
        }
        public static string TypeToString(IDSharpType type)
        {
            var result = MemberToString(type);

            if (type.DeclaringType == null && type.Namespace != null)
            {
                result = $"{type.Namespace}.{result}";
            }
            if (type.GenericParameters.Count > 0)
            {
                result += GenericsToString(type.GenericParameters);
            }
            else if (type.GenericTypes.Count > 0)
            {
                result += $"`{type.GenericTypes.Count}";
            }

            return result;
        }
        public static string MethodToString(IDSharpMethodInfo methodInfo)
        {
            var result = MemberToString(methodInfo);

            if (methodInfo.ReturnType != null)
            {
                result = $"{TypeToString(methodInfo.ReturnType)} " + result;
            }
            if (methodInfo.GenericParameters.Count > 0)
            {
                result += GenericsToString(methodInfo.GenericParameters);
            }

            result += $"({ParametersToString(methodInfo.Parameters)})";

            return result;
        }
        public static string IndexerToString(IDSharpIndexerInfo indexer)
        {
            return PropertyToString(indexer) + $"[{ParametersToString(indexer.Parameters)}]";
        }
        public static string EventToString(IDSharpEventInfo eventInfo)
        {
            return $"event {TypeToString(eventInfo.EventType)} {MemberToString(eventInfo)}";
        }
        public static string FieldToString(IDSharpFieldInfo fieldInfo)
        {
            return $"{TypeToString(fieldInfo.FieldType)} {MemberToString(fieldInfo)}";
        }
        public static string PropertyToString(IDSharpPropertyInfo propertyInfo)
        {
            return $"{TypeToString(propertyInfo.PropertyType)} {MemberToString(propertyInfo)}";
        }
        public static string OperatorToString(IDSharpOperatorInfo @operator) => MethodToString(@operator.Method);

        public static string ParametersToString(IEnumerable<IDSharpParameterInfo> parameters)
        {
            return string.Join(", ", parameters.Select(static t => ParameterToString(t)));
        }
        public static string GenericsToString(IEnumerable<IDSharpType> generics)
        {
            return $"<{string.Join(", ", generics.Select(static t => TypeToString(t)))}>";
        }
    }
}
