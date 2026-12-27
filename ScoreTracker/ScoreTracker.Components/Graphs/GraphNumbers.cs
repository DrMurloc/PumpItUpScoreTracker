namespace ScoreTracker.Components;

internal sealed record GraphRow(string Name, params IReadOnlyList<string> Numbers);

internal sealed record GraphNumbers
{
    private const int Tall = 12;

    public required string Kind { get; init; }

    public required IReadOnlyList<string> Heads { get; init; }

    public required IReadOnlyList<GraphRow> Rows { get; init; }

    public IReadOnlyList<DrawnKey> Keys { get; init; } = [];

    public bool HasCents { get; init; }

    public bool HasNewestFirst { get; init; }

    public bool Lies { get; init; }

    public string? StartsAt { get; init; }

    public bool IsTall => Lies && Rows.Count > Tall;

    public IReadOnlyList<DrawnKey?> ReadKeys => Keys.Where(key => key.Series != null).ToArray() is { Length: > 0 } keys ? keys : new DrawnKey?[] { null };

    public string Said(int row) => string.Join(", ", ReadKeys.Select(key => (key == null ? "" : $"{key.Words} ") + Rows[row].Numbers[(key?.Series ?? 1) - 1]).Prepend(Rows[row].Name));

    public bool SaysTheSameAs(GraphNumbers? other) => other != null && (Kind, HasCents, HasNewestFirst, Lies, StartsAt) == (other.Kind, other.HasCents, other.HasNewestFirst, other.Lies, other.StartsAt)
        && Heads.SequenceEqual(other.Heads) && Keys.SequenceEqual(other.Keys) && Rows.Count == other.Rows.Count && Rows.Zip(other.Rows).All(rows => rows.First.Name == rows.Second.Name && rows.First.Numbers.SequenceEqual(rows.Second.Numbers));

    public static string Inside(string head, string name) => name.StartsWith($"{head} ", StringComparison.Ordinal) ? name[(head.Length + 1)..] : name;
}
