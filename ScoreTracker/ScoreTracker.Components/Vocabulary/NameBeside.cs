namespace ScoreTracker.Components;

internal sealed record NameBeside(string Id, string ControlId)
{
    public Action<object, string?>? Judge { get; init; }
}
