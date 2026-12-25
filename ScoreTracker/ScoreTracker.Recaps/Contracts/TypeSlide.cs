namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TypeSlide(PlayerType2026 Type, IReadOnlyList<Habit> Habits,
    IReadOnlyDictionary<PlayerType2026, int> Players, IReadOnlyList<Guid> Known)
{
    public WhatTheyPlayed? WithoutAHabit { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record Habit(BadgeProof Proof, double AheadOf);

[ExcludeFromCodeCoverage]
public sealed record WhatTheyPlayed(int Songs, int Artists, int LowestLevel, int HighestLevel);
