using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public sealed class Knob(string name, params string[] options)
{
    public string Name { get; } = name;

    public string Label { get; init; } = name;

    public IReadOnlyList<string> Options { get; } = options;

    public string Start { get; init; } = options.FirstOrDefault() ?? "";

    public int From { get; init; }

    public int To { get; init; }
}

public sealed record Named(string Code, object? Value = null)
{
    public static readonly Named ReadersMix = new("Mix") { In = mix => mix };

    public Func<MixEnum, object?>? In { get; init; }

    public bool IsBound { get; init; }

    public object? For(MixEnum mix) => In == null ? Value : In(mix);
}

public sealed class Turned(IEnumerable<Knob> knobs)
{
    private readonly Dictionary<string, string> _to = knobs.ToDictionary(knob => knob.Name, knob => knob.Start);

    public string this[string knob]
    {
        get => _to[knob];
        set => _to[knob] = value;
    }

    public bool Is(string knob) => _to[knob] == "true";
}

public sealed class Playground
{
    private const int MostSegments = 5;
    private const int MostLettersInSegments = 33;

    private readonly IReadOnlyList<PropertyInfo> _settings;
    private readonly object _untouched;

    public Playground(Type component, params Knob[] knobs)
    {
        Component = component;
        Knobs = knobs;
        _settings = Settings.PropertiesOf(component);
        _untouched = Activator.CreateInstance(component)!;
    }

    public Type Component { get; }

    public IReadOnlyList<Knob> Knobs { get; }

    public bool Wide { get; init; }

    public Func<Turned, IEnumerable<(string Setting, object? Value)>> Sets { get; init; } = _ => [];

    public Func<RenderFragment, Turned, RenderFragment> Around { get; init; } = (part, _) => part;

    public Func<Turned, string?> Code { get; init; } = _ => null;

    public KnobLook LookOf(Knob knob)
    {
        if (knob.To > knob.From) return KnobLook.Slider;
        if (knob.Options.Count > 0)
            return knob.Options.Count <= MostSegments && knob.Options.Sum(option => option.Length) <= MostLettersInSegments ? KnobLook.Segments : KnobLook.List;
        return knob.Start is "true" or "false" || Setting(knob.Name)?.PropertyType == typeof(bool) ? KnobLook.Switch : KnobLook.Box;
    }

    public bool FollowsTheMix(Turned turned) => Shown(turned).Values.Any(value => value is Named { In: not null });

    public RenderFragment Draw(Turned turned, MixEnum mix = MixEnum.Phoenix2)
    {
        var parameters = Shown(turned).Select(set => (set.Key, Value: set.Value is Named named ? named.For(mix) : set.Value, IsNamed: set.Value is Named)).Where(set => !set.IsNamed || set.Value != null)
            .ToDictionary(set => set.Key, set => IsContent(set.Key) ? ContentOf(set.Value) : set.Value);
        return Around(builder =>
        {
            builder.OpenComponent<DynamicComponent>(0);
            builder.AddComponentParameter(1, nameof(DynamicComponent.Type), Component);
            builder.AddComponentParameter(2, nameof(DynamicComponent.Parameters), parameters!);
            builder.CloseComponent();
        }, turned);
    }

    public string Write(Turned turned) => Code(turned) is { } code ? $"{Tag(turned)}\n\n@code {{{Indented(code)}\n}}" : Tag(turned);

    private string Tag(Turned turned)
    {
        var shown = Shown(turned);
        var tag = new StringBuilder($"<{Settings.NameOf(Component)}{TypeOfItsValue}");
        foreach (var setting in _settings.Where(s => !IsContent(s.Name) && shown.ContainsKey(s.Name))) tag.Append(Attribute(setting, shown[setting.Name]));
        var slots = _settings.Where(s => IsContent(s.Name) && shown.GetValueOrDefault(s.Name) != null).ToArray();
        if (slots.Length == 0) return tag.Append(" />").ToString();
        tag.Append('>');
        if (slots is [{ Name: "ChildContent" }] && shown["ChildContent"] is string words) return tag.Append($"{words}</{Settings.NameOf(Component)}>").ToString();
        foreach (var slot in slots)
        {
            var text = shown[slot.Name] is Type file ? ExampleFile.TextOf(file) : (string)shown[slot.Name]!;
            tag.Append(slots.Length == 1 && slot.Name == "ChildContent" ? Indented(text) : Indented($"<{slot.Name}>{Indented(text)}\n</{slot.Name}>"));
        }

        return tag.Append($"\n</{Settings.NameOf(Component)}>").ToString();
    }

    public IReadOnlyDictionary<string, object?> Shown(Turned turned)
    {
        var shown = Knobs.Where(knob => Setting(knob.Name) != null).ToDictionary(knob => knob.Name, knob => ValueOf(knob, turned[knob.Name]));
        foreach (var (setting, value) in Sets(turned)) shown[setting] = value;
        return shown;
    }

    private static string Indented(string text) => string.Concat(text.Split('\n').Select(line => line.Length == 0 ? "\n" : $"\n    {line}"));

    private string? TypeOfItsValue => Component.IsGenericType && Component.GetGenericArguments()[0] == typeof(int) ? " T=\"int\"" : null;

    private object? ValueOf(Knob knob, string word)
    {
        var setting = Setting(knob.Name)!;
        var type = Nullable.GetUnderlyingType(setting.PropertyType) ?? setting.PropertyType;
        if (type == typeof(bool)) return word == "true";
        if (word.Length == 0 || (word == "none" && knob.Options.Count > 0)) return setting.GetValue(_untouched);
        if (type.IsEnum) return Enum.Parse(type, word.Replace("-", ""), true);
        if (type == typeof(int)) return int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : setting.GetValue(_untouched);
        if (type == typeof(double)) return double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) ? amount : setting.GetValue(_untouched);
        return word;
    }

    private string? Attribute(PropertyInfo setting, object? value)
    {
        if (value is not Named && !setting.IsDefined(typeof(EditorRequiredAttribute)) && Equals(value, setting.GetValue(_untouched))) return null;
        return value switch
        {
            true => $" {setting.Name}",
            false => $" {setting.Name}=\"false\"",
            Named named => $" {(named.IsBound ? "@bind-" : null)}{setting.Name}=\"{named.Code}\"",
            Enum word => $" {setting.Name}=\"{word.GetType().Name}.{word}\"",
            _ => FormattableString.Invariant($" {setting.Name}=\"{value}\"")
        };
    }

    private PropertyInfo? Setting(string name) => _settings.FirstOrDefault(setting => setting.Name == name);

    private bool IsContent(string setting) => Setting(setting)?.PropertyType == typeof(RenderFragment);

    private static RenderFragment? ContentOf(object? value) => value switch
    {
        null => null,
        Type example => builder =>
        {
            builder.OpenComponent(0, example);
            builder.CloseComponent();
        },
        _ => builder => builder.AddContent(0, value)
    };
}

public enum KnobLook
{
    Box,
    Switch,
    Segments,
    List,
    Slider
}
