using DialogMaker.Core.Scripting.Runtime;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    /// <summary>
    /// D# bytecode builder write context
    /// </summary>
    /// <param name="builder">Bytecode builder which provide current context</param>
    /// <param name="stream">Stream for bytecode writing</param>
    /// <param name="memberTokens">List of referenced members</param>
    public readonly struct DSharpBytecodeBuilderWriteContext(DSharpBytecodeBuilder builder, Stream stream, List<KeyValuePair<IDSharpMemberInfo, DSharpMetadataToken>> memberTokens)
    {
        /// <summary>
        /// Stream for bytecode writing
        /// </summary>
        public Stream BytecodeStream { get; } = stream;
        /// <summary>
        /// List of referenced members and it's tokens
        /// </summary>
        public List<KeyValuePair<IDSharpMemberInfo, DSharpMetadataToken>> MemberTokens { get; } = memberTokens;

        #region Controls

        /// <summary>
        /// Add reference to member and write it's index to bytecode stream.
        /// If such member already references then it just returns index without appending
        /// </summary>
        /// <param name="member">Referenced member</param>
        public void AddMemberReferenceAndWrite(IDSharpMemberInfo member)
        {
            var index = AddMemberReference(member);
            BytecodeStream.Write(index);
        }
        /// <summary>
        /// Add reference to member and get it's index.
        /// If such member already references then it just returns index without appending
        /// </summary>
        /// <param name="member">Referenced member</param>
        /// <returns>Metadata token index</returns>
        public int AddMemberReference(IDSharpMemberInfo member)
        {
            return AddMemberReference(member, out _);
        }
        /// <summary>
        /// Add reference to member and get it's index.
        /// If such member already references then it just returns index without appending
        /// </summary>
        /// <param name="member">Referenced member</param>
        /// <param name="token">Provided member token</param>
        /// <returns>Metadata token index</returns>
        public int AddMemberReference(IDSharpMemberInfo member, out DSharpMetadataToken token)
        {
            for (int i = 0; i < MemberTokens.Count; i++)
            {
                var pair = MemberTokens[i];

                if (pair.Key == member)
                {
                    token = pair.Value;
                    return i;
                }
            }

            var result = MemberTokens.Count;
            token = builder.Method.Assembly.CreateToken(member);
            MemberTokens.Add(new(member, token));

            return result;
        }

        #endregion

        #region Constants

        /// <summary>
        /// Size of metadata token index in bytes
        /// </summary>
        public const int TokenIndexSize = sizeof(int);

        #endregion
    }
}
