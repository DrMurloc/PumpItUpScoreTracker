namespace ScoreTracker.Components;

internal sealed record BoxBeside(string Id, string? Kind = null)
{
    public IReadOnlyDictionary<string, object> OpenedBy(IReadOnlyDictionary<string, object>? more)
    {
        var all = new Dictionary<string, object>(more ?? new Dictionary<string, object>()) { ["popovertarget"] = Id, ["aria-expanded"] = "false" };
        if (Kind != null) all["aria-haspopup"] = Kind;
        return all;
    }
}
