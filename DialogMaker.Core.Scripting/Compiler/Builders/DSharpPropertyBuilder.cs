using DialogMaker.Core.Scripting.Runtime;
using System.Collections.ObjectModel;

namespace DialogMaker.Core.Scripting.Compiler.Builders
{
    public class DSharpPropertyBuilder(DSharpAssemblyBuilder assembly, DSharpTypeBuilder declaringType, string name)
        : DSharpVirtualizedMemberInfoBuilder(assembly, name), IDSharpPropertyInfo
    {
        public override DSharpMetadataTokenType MemberType => DSharpMetadataTokenType.Property;
        public override IDSharpType DeclaringType { get; } = declaringType;
        public DSharpTypeToken? PropertyType
        {
            get
            {
                if (field == null && PropertyTypeResolver != null)
                {
                    field = PropertyTypeResolver();
                    PropertyTypeResolver = null;
                }
                if (field == null && OriginalProperty != null)
                {
                    field = GetReplacedType(OriginalProperty.PropertyType);
                }

                return field;
            }
            set;
        }
        public DSharpMethodBuilder? Getter
        {
            get
            {
                if (field == null && !_triedToFindGetter && DeclaringType is DSharpTypeBuilder declaringTypeBuilder)
                {
                    _triedToFindGetter = true;
                    field = declaringTypeBuilder.Methods.FirstOrDefault(m => m.Name == GetterMethodName);
                }

                return field;
            }
            private set;
        }
        public DSharpMethodBuilder? Setter
        {
            get
            {
                if (field == null && !_triedToFindSetter && DeclaringType is DSharpTypeBuilder declaringTypeBuilder)
                {
                    _triedToFindSetter = true;
                    field = declaringTypeBuilder.Methods.FirstOrDefault(m => m.Name == SetterMethodName);
                }

                return field;
            }
            private set;
        }
        public IDSharpPropertyInfo? OverrideProperty
        {
            get;
            set
            {
                if (field != value)
                {
                    if (value != null)
                    {
                        if (value.IsSealed)
                        {
                            throw new ArgumentException($"Unable to override sealed property \"{value}\" by \"{this}\"", nameof(value));
                        }
                        if (!value.IsVirtual && !value.IsAbstract)
                        {
                            throw new ArgumentException($"Unable to override property that not virtual or abstract \"{value}\" by \"{this}\"", nameof(value));
                        }

                        var valuePropertyType = value.PropertyType;

                        if (valuePropertyType != PropertyType &&
                            valuePropertyType != Assembly.GetTypeOrDefault(PropertyType))
                        {
                            throw new ArgumentException($"Unable to override property with different type \"{value}\" by \"{this}\"");
                        }
                    }

                    field = value;
                }
            }
        }
        public DSharpAccessModifier? GetterAccess
        {
            get
            {
                if (IsDeclaration && CanRead || Getter != null)
                {
                    return field;
                }

                return null;
            }
            set;
        }
        public DSharpAccessModifier? SetterAccess
        {
            get
            {
                if (IsDeclaration && CanWrite || Setter != null)
                {
                    return field;
                }

                return null;
            }
            set;
        }
        public string GetterMethodName { get; private set; } = string.Empty;
        public string SetterMethodName { get; private set; } = string.Empty;
        public bool CanRead
        {
            get
            {
                if (DeclaringType.ObjectType != DSharpObjectType.Interface)
                {
                    return Getter != null;
                }

                return field;
            }
            set;
        }
        public bool CanWrite
        {
            get
            {
                if (DeclaringType.ObjectType != DSharpObjectType.Interface)
                {
                    return Setter != null;
                }

                return field;
            }
            set;
        }
        public override bool IsVirtual
        {
            get => base.IsVirtual || OriginalProperty != null;
            set => base.IsVirtual = value;
        }
        public override bool IsDeclaration
        {
            get
            {
                var getter = Getter;
                var setter = Setter;

                return getter == null && setter == null;
            }
        }
        public ReadOnlyCollection<IDSharpPropertyInfo> ImplementedProperties
        {
            get
            {
                field ??= new(_implementedProperties);
                return field;
            }
        }
        internal IDSharpPropertyInfo? OriginalProperty { get; set; }
        internal Func<DSharpTypeToken>? PropertyTypeResolver { get; set; }

        protected override IDSharpMemberInfo? MemberGenericTemplate => OriginalProperty;

        IDSharpType IDSharpPropertyInfo.PropertyType
        {
            get
            {
                if (PropertyType == null)
                {
                    throw new InvalidOperationException($"Can not get property type because it was not specified: {this}");
                }

                return (IDSharpType)Assembly.GetType(PropertyType);
            }
        }
        IDSharpMethodInfo? IDSharpPropertyInfo.Getter => Getter;
        IDSharpMethodInfo? IDSharpPropertyInfo.Setter => Setter;
        IDSharpOverridableMember? IDSharpOverridableMember.OverridenMember => OverrideProperty;
        IReadOnlyList<IDSharpPropertyInfo> IDSharpPropertyInfo.ImplementedProperties => ImplementedProperties;

        private readonly List<IDSharpPropertyInfo> _implementedProperties = [];
        private bool _triedToFindGetter;
        private bool _triedToFindSetter;

        #region Controls

        internal override void Update()
        {
            base.Update();
            _ = PropertyType;
        }

        public void AddImplementedProperty(IDSharpPropertyInfo property)
        {
            if (property.DeclaringType == null)
            {
                throw new ArgumentException($"Property cannot exists without declaring type: {property}", nameof(property));
            }
            if (property.DeclaringType.ObjectType != DSharpObjectType.Interface)
            {
                throw new ArgumentException($"Property should be declared in interface: {property}", nameof(property));
            }
            if (property == this)
            {
                throw new ArgumentException($"Property can not implement itself", nameof(property));
            }
            if (!_implementedProperties.Contains(property))
            {
                _implementedProperties.Add(property);
            }
        }
        public bool RemoveImplementedProperty(IDSharpPropertyInfo property) => _implementedProperties.Remove(property);

        public DSharpMethodBuilder CreateGetter()
        {
            if (Getter != null)
            {
                return Getter;
            }
            if (DeclaringType is not DSharpTypeBuilder declaringTypeBuilder)
            {
                throw new InvalidOperationException("Unable to create getter for property when in declared not in builder");
            }

            var getter = declaringTypeBuilder.CreateMethod(() => DSharpMethodBuilder.CreateGetter(this, GetterMethodName));
            OnGetterCreated(getter);

            return getter;
        }
        public DSharpMethodBuilder CreateSetter()
        {
            if (Setter != null)
            {
                return Setter;
            }
            if (DeclaringType is not DSharpTypeBuilder declaringTypeBuilder)
            {
                throw new InvalidOperationException("Unable to create setter for property when in declared not in builder");
            }

            var setter = declaringTypeBuilder.CreateMethod(() => DSharpMethodBuilder.CreateSetter(this, SetterMethodName));
            OnSetterCreated(setter);

            return setter;
        }

        public bool RemoveGetter()
        {
            if (DeclaringType is not DSharpTypeBuilder builder)
            {
                return false;
            }
            if (Getter != null && builder.RemoveMethod(Getter))
            {
                Getter = null;
                return true;
            }

            return false;
        }
        public bool RemoveSetter()
        {
            if (DeclaringType is not DSharpTypeBuilder builder)
            {
                return false;
            }
            if (Setter != null && builder.RemoveMethod(Setter))
            {
                Setter = null;
                return true;
            }

            return false;
        }

        public override string ToString()
        {
            return $"{Assembly.GetTypeOrDefault(PropertyType)} {DeclaringType.FullName}.{Name}";
        }

        #endregion

        #region Events

        protected override void OnNameChanged(string name)
        {
            base.OnNameChanged(name);
            GetterMethodName = $"get_{name}";
            SetterMethodName = $"set_{name}";
        }

        protected virtual void OnGetterCreated(DSharpMethodBuilder method)
        {
            Getter = method;
        }
        protected virtual void OnSetterCreated(DSharpMethodBuilder method)
        {
            method.Parameters.Add(new(Assembly)
            {
                TypeGetter = () => PropertyType,
                Name = "value"
            });

            Setter = method;
        }

        #endregion
    }
}
