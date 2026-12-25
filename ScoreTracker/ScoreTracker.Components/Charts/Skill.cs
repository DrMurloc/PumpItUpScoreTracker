namespace ScoreTracker.Components;

[Says("One badge, as a `SkillTag` draws it.")]
public sealed record Skill([property: Says("`Brackets`, `Twists`, `Very Fast`.")] string Name, [property: Says("Its color. `None` for a speed, a Difficulty Spike and the hardest part.")] SkillKind Category)
{
    [Says("What the hardest part is made of.")]
    public IReadOnlyList<SkillPart> Parts { get; init; } = [];

    [Says("How much of the chart it is, or how long: `38%`, `27s`.")]
    public string? Amount { get; init; }

    [Says("One of the badges the chart is known for.")]
    public bool Core { get; init; }

    [Says("Few charts of its folder have it.")]
    public bool Rare { get; init; }
}
