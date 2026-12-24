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

    private Settings(Type component)
    {
        Name = Heading = component.Name;
        IsTag = true;
        Says = component.GetCustomAttribute<SaysAttribute>()?.Words;
        Keys = component.GetCustomAttributes<AnswersKeyAttribute>().ToArray();
        Variables = component.GetCustomAttributes<ReadsVariableAttribute>().ToArray();

        var untouched = Activator.CreateInstance(component);
        var all = PropertiesOf(component)
            .Select(p => (p.PropertyType, Setting: new Setting(p.Name, TypeName(p), Default(p, untouched),
                p.GetCustomAttribute<SaysAttribute>()?.Words)))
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

    public static Settings Of(Type component)
    {
        return new Settings(component);
    }

    public static IReadOnlyList<PropertyInfo> PropertiesOf(Type component)
    {
        return component.GetProperties().Where(p => p.GetCustomAttribute<ParameterAttribute>() is { CaptureUnmatchedValues: false })
            .OrderBy(p => p.MetadataToken).ToArray();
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
            var value => Convert.ToString(value, CultureInfo.InvariantCulture)!
        };
    }
}
