using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetWeeklyChartBoardQuery(Guid ChartId, MixEnum Mix = MixEnum.Phoenix)
    : IQuery<IReadOnlyList<WeeklyBoardRow>>;
