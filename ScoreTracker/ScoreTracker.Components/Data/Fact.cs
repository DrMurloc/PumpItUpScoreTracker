using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One name and its value.")]
public sealed record Fact
{
    public Fact(string label, string? value = null)
    {
        Label = label;
        Value = value;
    }

    public Fact(string label, RenderFragment value)
    {
        Label = label;
        Value = value;
    }

    [Says("What it is")]
    public string Label { get; }

    [Says("Null is written as Unknown, in a quiet ink")]
    public object? Value { get; }

    [Says("Makes the value a link")]
    public string? Href { get; init; }

    [Says("A question mark after the label, with a sentence or two")]
    public HelpText? Help { get; init; }

    [Says("What its copy button copies. The value is in the code font")]
    public string? Copy { get; init; }
}
