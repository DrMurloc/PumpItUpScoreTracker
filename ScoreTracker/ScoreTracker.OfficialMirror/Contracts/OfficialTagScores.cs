namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialTagScores(
    DateTimeOffset? AsOf,
    IReadOnlyList<OfficialTagScore> Scores);

[ExcludeFromCodeCoverage]
public sealed record OfficialTagScore(string Tag, Guid ChartId, int Place, int Score, Uri? Avatar = null);
