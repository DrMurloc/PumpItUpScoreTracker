using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public sealed record Setting(string Name, string Type, string Default, string? Says);

public sealed class Settings
{
    public Settings(string name, string? tag, string says, params Setting[] parameters)
    {
        Name = name;
        Heading = tag == null ? name : $"{tag} class=\"{name}\"";
        IsTag = tag != null;
        Says = says;
        Parameters = parameters;
    }

    private Settings(Type type)
    {
        Name = NameOf(type);
        Heading = HeadingOf(type);
        IsTag = IsComponent(type);
        Says = type.GetCustomAttribute<SaysAttribute>()?.Words;
        Keys = type.GetCustomAttributes<AnswersKeyAttribute>().ToArray();
        Variables = type.GetCustomAttributes<ReadsVariableAttribute>().ToArray();
        if (!IsTag)
        {
            var acts = ActsOf(type).ToArray();
            Parameters = acts.Length > 0 ? acts : OfRecord(type).ToArray();
            return;
        }

        var made = Made(type);
        var untouched = Activator.CreateInstance(made);
        var all = PropertiesOf(Open(type)).Where(p => p.DeclaringType != typeof(FieldBase) || type == typeof(Field))
            .Select(p => (p.PropertyType, Setting: new Setting(p.Name, TypeName(p, type), Default(made.GetProperty(p.Name)!, untouched), WordsOf(p))))
            .ToArray();
        Content = all.Where(p => IsContent(p.PropertyType)).Select(p => p.Setting).ToArray();
        Events = all.Where(p => IsEvent(p.PropertyType)).Select(p => p.Setting).ToArray();
        Parameters = all.Select(p => p.Setting).Except(Content).Except(Events).ToArray();
    }

    public string Name { get; }

    public string Heading { get; }

    public bool IsTag { get; }

    public string? Says { get; }

    public IReadOnlyList<Setting> Parameters { get; }

    public IReadOnlyList<Setting> Content { get; } = [];

    public IReadOnlyList<Setting> Events { get; } = [];

    public IReadOnlyList<AnswersKeyAttribute> Keys { get; init; } = [];

    public IReadOnlyList<ReadsVariableAttribute> Variables { get; init; } = [];

    public static Settings Of(Type type)
    {
        return new Settings(type);
    }

    public static IReadOnlyList<PropertyInfo> PropertiesOf(Type component)
    {
        return component.GetProperties().Where(p => p.GetCustomAttribute<ParameterAttribute>() is { CaptureUnmatchedValues: false })
            .OrderBy(p => p.MetadataToken).ToArray();
    }

    public static bool IsComponent(Type type)
    {
        return typeof(IComponent).IsAssignableFrom(type);
    }

    public static string NameOf(Type type)
    {
        return type.IsGenericType ? type.Name[..type.Name.IndexOf('`')] : type.Name;
    }

    private static string HeadingOf(Type type)
    {
        return type is { IsGenericType: true } && !type.GetGenericArguments().Any(one => one.IsGenericParameter && LeastOf(one) != null)
            ? $"{NameOf(type)}<{string.Join(", ", type.GetGenericArguments().Select(NameOf))}>"
            : NameOf(type);
    }

    private static Type Made(Type type)
    {
        return type.IsGenericTypeDefinition ? type.MakeGenericType(type.GetGenericArguments().Select(one => LeastOf(one) ?? (IsAValue(one) ? typeof(int) : typeof(object))).ToArray()) : type;
    }

    private static Type Open(Type type)
    {
        return type.IsGenericType ? type.GetGenericTypeDefinition() : type;
    }

    private static Type? LeastOf(Type parameter)
    {
        return parameter.GetGenericParameterConstraints().FirstOrDefault(least => least.IsClass && least != typeof(ValueType));
    }

    private static bool IsAValue(Type parameter)
    {
        return parameter.GenericParameterAttributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint);
    }

    private static IEnumerable<Setting> OfRecord(Type record)
    {
        var open = Open(record);
        var ways = open.GetConstructors();
        var made = Made(record);
        var way = made.GetConstructors()[0];
        var untouched = way.Invoke(way.GetParameters().Select(Unset).ToArray());
        foreach (var property in open.GetProperties().OrderBy(p => p.MetadataToken))
        {
            var given = ways.SelectMany(each => each.GetParameters()).Where(p => p.Name!.Equals(property.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
            yield return new Setting(property.Name, given.Length == 0 ? TypeName(property, record) : TypeName(given, record),
                (given.Length > 0 && !given.Any(p => p.HasDefaultValue)) || property.IsDefined(typeof(RequiredMemberAttribute)) ? "required" : Default(made.GetProperty(property.Name)!, untouched), WordsOf(property));
        }
    }

    private static IEnumerable<Setting> ActsOf(Type service)
    {
        return service.GetMethods().Where(act => WordsOf(act) != null).OrderBy(act => act.MetadataToken)
            .Select(act => new Setting(act.Name, $"({string.Join(", ", act.GetParameters().Select(p => p.Name))})", "", WordsOf(act)));
    }

    private static object? Unset(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue) return parameter.DefaultValue;
        if (parameter.ParameterType == typeof(string)) return "";
        return parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null;
    }

    private static string? WordsOf(MemberInfo member)
    {
        return member.GetCustomAttribute<SaysAttribute>()?.Words;
    }

    private static bool IsContent(Type type)
    {
        return type == typeof(RenderFragment) || Is(type, typeof(RenderFragment<>));
    }

    private static bool IsEvent(Type type)
    {
        return type == typeof(EventCallback) || Is(type, typeof(EventCallback<>));
    }

    private static bool Is(Type type, Type open)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == open;
    }

    private static string TypeName(PropertyInfo property, Type of)
    {
        return TypeName(new NullabilityInfoContext().Create(property), of);
    }

    private static string TypeName(IReadOnlyList<ParameterInfo> given, Type of)
    {
        var names = given.Select(p => TypeName(new NullabilityInfoContext().Create(p), of)).ToArray();
        return names is [var one] ? one : string.Join(" or ", names.Select(name => name.TrimEnd('?')).Distinct());
    }

    private static string TypeName(NullabilityInfo info, Type of)
    {
        var type = Nullable.GetUnderlyingType(info.Type) ?? info.Type;
        if (type.IsGenericParameter && LeastOf(type) == null) return $"{of.GetGenericArguments()[type.GenericParameterPosition].Name}{(type != info.Type ? "?" : "")}";
        var name = type switch
        {
            _ when type == typeof(string) => "string",
            _ when type == typeof(bool) => "bool",
            _ when type == typeof(int) => "int",
            _ when type == typeof(double) => "double",
            _ when type == typeof(object) => "object",
            { IsGenericParameter: true } => (LeastOf(type) ?? type).Name,
            { IsArray: true } => $"{TypeName(info.ElementType!, of)}[]",
            _ when type.IsAssignableTo(typeof(ITuple)) => $"({string.Join(", ", info.GenericTypeArguments.Select(one => TypeName(one, of)))})",
            { IsGenericType: true } => $"{NameOf(type)}<{string.Join(", ", info.GenericTypeArguments.Select(one => TypeName(one, of)))}>",
            _ => type.Name
        };
        return info.ReadState == NullabilityState.Nullable ? $"{name}?" : name;
    }

    private static string Default(PropertyInfo property, object? untouched)
    {
        if (property.GetCustomAttribute<EditorRequiredAttribute>() != null) return "required";
        return property.GetValue(untouched) switch
        {
            null => "null",
            bool on => on ? "true" : "false",
            string words => $"“{words}”",
            IEnumerable list when !list.Cast<object>().Any() => "empty",
            ValueType value when value.GetType() is { IsPrimitive: false, IsEnum: false } type && value.Equals(Activator.CreateInstance(type)) => "default",
            var value => Convert.ToString(value, CultureInfo.InvariantCulture)!
        };
    }
}
