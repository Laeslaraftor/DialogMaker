using System.Collections;

namespace DialogMaker.Core.Scripting.Runtime
{
    internal class DSharpMemberAllMembersList<T>(IDSharpType type, Func<IDSharpType, IReadOnlyList<T>> selector) : IReadOnlyList<T>
        where T : IDSharpMemberInfo
    {
        public T this[int index] => _enumerable.ElementAt(index);
        public int Count => _enumerable.Count();

        private readonly IEnumerable<T> _enumerable = Enumerate(type, selector);

        #region Enumerable

        public IEnumerator<T> GetEnumerator() => _enumerable.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

        #region Static

        public static IEnumerable<T> Enumerate(IDSharpType type, Func<IDSharpType, IReadOnlyList<T>> selector)
        {
            if (type.ObjectType == DSharpObjectType.Interface)
            {
                static IEnumerable<T> GetMembers(IDSharpType type, Func<IDSharpType, IReadOnlyList<T>> selector)
                {
                    var members = selector(type);

                    for (int i = 0; i < members.Count; i++)
                    {
                        yield return members[i];
                    }

                    if (type != type.Assembly.ObjectType)
                    {
                        for (int i = 0; i < type.BaseTypes.Count; i++)
                        {
                            var baseType = type.BaseTypes[i];

                            if (baseType.ObjectType == DSharpObjectType.Interface)
                            {
                                foreach (var member in GetMembers(baseType, selector))
                                {
                                    yield return member;
                                }
                            }
                        }
                    }
                }

                foreach (var member in GetMembers(type, selector))
                {
                    yield return member;
                }

                var objMembers = selector(type.Assembly.ObjectType);

                for (int i = 0; i < objMembers.Count; i++)
                {
                    yield return objMembers[i];
                }
            }
            else
            {
                var currentType = type;

                while (currentType != null)
                {
                    var members = selector(currentType);

                    for (int i = 0; i < members.Count; i++)
                    {
                        yield return members[i];
                    }

                    if (currentType != type.Assembly.ObjectType)
                    {
                        bool nextTypeWasFound = false;

                        for (int i = 0; i < currentType.BaseTypes.Count; i++)
                        {
                            var baseType = currentType.BaseTypes[i];

                            if (baseType.ObjectType != DSharpObjectType.Interface)
                            {
                                currentType = baseType;
                                nextTypeWasFound = true;
                                break;
                            }
                        }

                        if (nextTypeWasFound)
                        {
                            continue;
                        }

                        currentType = type.Assembly.ObjectType;
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }

        #endregion
    }
}
