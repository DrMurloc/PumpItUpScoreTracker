namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record YearSlide(WhatHappened What, IReadOnlyDictionary<KindOfYear2026, int> Players,
    IReadOnlyList<Guid> Known);
