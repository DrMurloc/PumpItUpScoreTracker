using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartPumbilityPresenceQuery(Guid ChartId, MixEnum Mix, Guid? ViewerId)
    : IQuery<ChartPumbilityPresenceRecord?>;
