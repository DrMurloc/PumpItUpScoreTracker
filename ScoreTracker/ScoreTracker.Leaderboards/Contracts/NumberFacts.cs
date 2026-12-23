using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartFact(Guid ChartId, int Figure);

[ExcludeFromCodeCoverage]
public sealed record PlacementFact(Guid ChartId, int Place, int Players);

[ExcludeFromCodeCoverage]
public sealed record GradeFact(Guid ChartId, int PointsShort, PhoenixLetterGrade Grade);

[ExcludeFromCodeCoverage]
public sealed record DayFact(DateOnly Day, int Plays);
