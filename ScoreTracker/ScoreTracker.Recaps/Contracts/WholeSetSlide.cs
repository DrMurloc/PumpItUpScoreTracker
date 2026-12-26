namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record WholeSetSlide(int Yours)
{
    public IReadOnlyList<Proof> WhatYouDid { get; init; } = Array.Empty<Proof>();

    public Holders? HoldersWithYou { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record Holders(int PlayersOnPhoenix2, int PlayersOnRise, IReadOnlyDictionary<Badge2026, int> OfBadges,
    IReadOnlyDictionary<Achievement2026, int> OfAchievements);
