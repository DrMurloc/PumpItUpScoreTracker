namespace ScoreTracker.Components;

[Says("One thing the hardest part is made of.")]
public sealed record SkillPart([property: Says("The badge, as in `Name`.")] string Name, [property: Says("Its color.")] SkillKind Category);
