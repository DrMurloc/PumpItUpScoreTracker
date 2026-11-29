using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialHardmodeBoardQuery(MixEnum Mix, ChartType? Pool = null)
    : IQuery<IReadOnlyList<OfficialHardmodeRow>>;
