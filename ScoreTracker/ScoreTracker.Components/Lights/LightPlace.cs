namespace ScoreTracker.Components;

[Says("A place on a `LightMap`. One with others inside comes closer when it’s pressed, and its lights are the sum of theirs.")]
public sealed record LightPlace(
    string Key,
    string Name,
    [property: Says("What’s left of its name where there’s no room: “ES”, “WA”.")] string Letters,
    [property: Says("Where it lies, from 0 in the west to 1 in the east. Inside a place, only how they lie to each other counts.")] double Across,
    [property: Says("The same from 0 in the north to 1 in the south.")] double Down) : LightGroup(Key, Name)
{
    [Says("The countries of a big region, or the states of a country.")]
    public IReadOnlyList<LightPlace> Inside { get; init; } = [];

    [Says("What’s inside are states. From above they’re one heap of lights, where a big region is a heap for each country. A state without players is two faint letters.")]
    public bool HasStates { get; init; }

    [Says("Whoever hasn’t picked a state: in rows on a mat in the corner, so nobody takes it for one.")]
    public bool IsNotSet { get; init; }
}
