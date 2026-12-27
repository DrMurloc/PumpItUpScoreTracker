namespace ScoreTracker.Recaps.Domain;

internal sealed record PlayersRead(WhatThereWas There, IReadOnlyDictionary<Guid, PlayerScores> Scores, IReadOnlyList<RecapPlayer> Players);
