namespace ScoreTracker.Components;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SaysAttribute(string words) : Attribute
{
    public string Words { get; } = words;
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class AnswersKeyAttribute(string key, string words) : Attribute
{
    public string Key { get; } = key;

    public string Words { get; } = words;
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class ReadsVariableAttribute(string name, string @default, string words) : Attribute
{
    public string Name { get; } = name;

    public string Default { get; } = @default;

    public string Words { get; } = words;
}
