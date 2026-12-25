using System.Collections;
using System.Globalization;
using System.Reflection;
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
        Name = Heading = type.Name;
        IsTag = IsComponent(type);
        Says = type.GetCustomAttribute<SaysAttribute>()?.Words;
        if (!IsTag)
        {
            Parameters = OfRecord(type).ToArray();
            return;
        }

        Keys = type.GetCustomAttributes<AnswersKeyAttribute>().ToArray();
        Variables = type.GetCustomAttributes<ReadsVariableAttribute>().ToArray();

        var untouched = Activator.CreateInstance(type);
        var all = PropertiesOf(type)
            .Select(p => (p.PropertyType, Setting: new Setting(p.Name, TypeName(p), Default(p, untouched), WordsOf(p))))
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

    private static IEnumerable<Setting> OfRecord(Type record)
    {
        var ways = record.GetConstructors();
        var untouched = ways[0].Invoke(ways[0].GetParameters().Select(Unset).ToArray());
        foreach (var property in record.GetProperties().OrderBy(p => p.MetadataToken))
        {
            var given = ways.SelectMany(way => way.GetParameters()).Where(p => p.Name!.Equals(property.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
            yield return new Setting(property.Name, given.Length == 0 ? TypeName(property) : TypeName(given),
                given.Length > 0 && !given.Any(p => p.HasDefaultValue) ? "required" : Default(property, untouched), WordsOf(property));
        }
    }

    private static object? Unset(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue) return parameter.DefaultValue;
        if (parameter.ParameterType == typeof(string)) return "";
        return parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null;
    }

    private static string? WordsOf(MemberInfo property)
    {
        return property.GetCustomAttribute<SaysAttribute>()?.Words;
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

    private static string TypeName(PropertyInfo property)
    {
        return TypeName(new NullabilityInfoContext().Create(property));
    }

    private static string TypeName(IReadOnlyList<ParameterInfo> given)
    {
        var names = given.Select(p => TypeName(new NullabilityInfoContext().Create(p))).ToArray();
        return names is [var one] ? one : string.Join(" or ", names.Select(name => name.TrimEnd('?')).Distinct());
    }

    private static string TypeName(NullabilityInfo info)
    {
        var type = Nullable.GetUnderlyingType(info.Type) ?? info.Type;
        var name = type switch
        {
            _ when type == typeof(string) => "string",
            _ when type == typeof(bool) => "bool",
            _ when type == typeof(int) => "int",
            _ when type == typeof(double) => "double",
            { IsGenericType: true } =>
                $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", info.GenericTypeArguments.Select(TypeName))}>",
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
