using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialChartBoardQuery(MixEnum Mix, Guid ChartId, bool Supplemented = false)
    : IQuery<OfficialChartBoardRecord?>;
