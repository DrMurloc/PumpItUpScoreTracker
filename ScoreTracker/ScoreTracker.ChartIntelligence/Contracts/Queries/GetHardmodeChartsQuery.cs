using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetHardmodeChartsQuery(MixEnum Mix) : IQuery<IReadOnlyList<HardmodeChartRecord>>;
