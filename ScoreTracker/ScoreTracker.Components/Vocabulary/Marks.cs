namespace ScoreTracker.Components;

internal static class Marks
{
    public static IReadOnlyDictionary<string, object> With(this IReadOnlyDictionary<string, object>? more, params (string Name, object? Value)[] marks)
    {
        var all = new Dictionary<string, object>(more ?? new Dictionary<string, object>());
        foreach (var (name, value) in marks)
            if (value != null) all[name] = value;
        return all;
    }
}
