using System.Diagnostics.CodeAnalysis;

namespace DialogMaker.Core.Scripting.Runtime
{
    /// <summary>
    /// D# references comparer with members
    /// </summary>
    public static class DSharpReferenceEqualityComparer
    {
        /// <summary>
        /// Try to find member which equals to provided reference
        /// </summary>
        /// <param name="assembly">Assembly for searching member by reference</param>
        /// <param name="reference">Reference for searching equals member</param>
        /// <param name="result">Member that was found by reference</param>
        /// <returns><c>True</c> when member was successfully found, otherwise - <c>False</c></returns>
        public static bool TryFindEquals(IDSharpAssembly assembly, IDSharpMemberReference reference, [NotNullWhen(true)] out IDSharpMemberInfo? result) 
        {
            if (reference.MemberType == DSharpMetadataTokenType.Invalid)
            {
                result = null;
                return false;
            }

            static bool TryFind(IDSharpAssembly assembly, IDSharpMemberReference reference, [NotNullWhen(true)] out IDSharpMemberInfo? result, bool searchInDependencies)
            {
                var assemblyDescription = reference.Assembly;

                if (assembly.Name == assemblyDescription.Name &&
                    assembly.Version >= assemblyDescription.Version &&
                    assembly.MembersInfoProvider.Members.TryGetValue(reference.MemberType, out var members))
                {
                    for (int i = 0; i < members.Count; i++)
                    {
                        var member = members[i];

                        if (Equals(reference, member))
                        {
                            result = member;
                            return true;
                        }
                    }
                }

                if (searchInDependencies)
                {
                    var secondaryDependencies = assembly.Dependencies.Secondary;

                    foreach (var secondaryDependency in assembly.Dependencies.Secondary)
                    {
                        if (TryFind(secondaryDependency.Resolve(), reference, out result, false))
                        {
                            return true;
                        }
                    }
                }

                result = null;
                return false;
            }

            return TryFind(assembly, reference, out result, true);
        }

        /// <summary>
        /// Compare member with member that describes provided reference
        /// </summary>
        /// <param name="reference">Reference that describes some member</param>
        /// <param name="memberInfo">Member for comparison</param>
        /// <returns>Is provided member equals to reference described</returns>
        public static bool Equals(IDSharpMemberReference reference, IDSharpMemberInfo memberInfo)
        {
            var assemblyDescription = reference.Assembly;

            if (memberInfo.Assembly.Name != assemblyDescription.Name ||
                memberInfo.Assembly.Version > assemblyDescription.Version ||
                reference.Name != memberInfo.Name)
            {
                return false;
            }
            if (reference is not IDSharpTypeContainedMemberReference typeContainedReference ||
                typeContainedReference.DeclaringTypeReference == null && memberInfo.DeclaringType != null ||
                typeContainedReference.DeclaringTypeReference != null && memberInfo.DeclaringType == null)
            {
                return false;
            }
            if (typeContainedReference.DeclaringTypeReference != null &&
                !Equals(typeContainedReference.DeclaringTypeReference, memberInfo.DeclaringType!))
            {
                return false;
            }
            if (reference.MemberType == DSharpMetadataTokenType.Field && memberInfo is IDSharpFieldInfo ||
                reference.MemberType == DSharpMetadataTokenType.Property && memberInfo is IDSharpPropertyInfo ||
                reference.MemberType == DSharpMetadataTokenType.Event && memberInfo is IDSharpEventInfo)
            {
                return true;
            }
            if (reference is IDSharpTypeReference typeReference && memberInfo is IDSharpType typeMember)
            {
                if (typeMember.Namespace != typeReference.Namespace ||
                    typeMember.GenericTypes.Count != typeReference.GenericTypesCount)
                {
                    return false;
                }
                if (typeReference.GenericParameters != null)
                {
                    return Equals(typeReference.GenericParameters, typeMember.GenericParameters);
                }

                return true;
            }
            else if (reference is IDSharpParameterizedMemberReference indexerReference &&
                     memberInfo is IDSharpIndexerInfo indexerMember)
            {
                return Equals(indexerReference.Parameters, indexerMember.Parameters);
            }
            else if (reference is IDSharpMethodReference methodReference &&
                     memberInfo is IDSharpMethodInfo methodMember)
            {
                return methodReference.GenericParametersCount == methodMember.GenericParameters.Count &&
                       Equals(methodReference.Parameters, methodMember.Parameters);
            }
            else if (reference is IDSharpOperatorReference operatorReference &&
                     memberInfo is IDSharpOperatorInfo operatorMember)
            {
                return operatorReference.OperatorType == operatorMember.Type &&
                       operatorReference.BinaryOperator == operatorMember.BinaryOperator &&
                       operatorReference.UnaryOperator == operatorMember.UnaryOperator;
            }

            return false;
        }
        /// <summary>
        /// Compare parameter with parameter that describes provided reference
        /// </summary>
        /// <param name="reference">Reference that describes some parameter</param>
        /// <param name="parameter">Parameter for comparison</param>
        /// <returns>Is provided parameter equals to reference described</returns>
        public static bool Equals(IDSharpParameterReference reference, IDSharpParameterInfo parameter)
        {
            return reference.Mode == parameter.Mode &&
                   Equals(reference.TypeReference, parameter.Type);
        }

        private static bool Equals(IReadOnlyList<IDSharpTypeReference>? references, IReadOnlyList<IDSharpType> types)
        {
            if (references == null ||
                references.Count != types.Count)
            {
                return false;
            }

            for (int i = 0; i < references.Count; i++)
            {
                if (!Equals(references[i], types[i]))
                {
                    return false;
                }
            }

            return true;
        }
        private static bool Equals(IReadOnlyList<IDSharpParameterReference> references, IReadOnlyList<IDSharpParameterInfo> parameters)
        {
            if (references.Count != parameters.Count)
            {
                return false;
            }

            for (int i = 0; i < references.Count; i++)
            {
                if (!Equals(references[i], parameters[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
