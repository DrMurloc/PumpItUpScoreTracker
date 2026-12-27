namespace ScoreTracker.Components;

[Says("A community at the foot of a `LightMap`, and World, the first of them.")]
public sealed record LightCommunity(string Key, string Name) : LightGroup(Key, Name)
{
    [Says("How many of its members live in each place, by the place’s `Key`: a country, a state, or a place with nothing inside. The lines run there. World needs none: its lines go wherever somebody is lit.")]
    public IReadOnlyDictionary<string, int> Homes { get; init; } = new Dictionary<string, int>();

    [Says("What’s read of a place while this one is picked. `{0}` is the number: “{0} from Step Society”.")]
    public string From { get; init; } = "{0}";
}
