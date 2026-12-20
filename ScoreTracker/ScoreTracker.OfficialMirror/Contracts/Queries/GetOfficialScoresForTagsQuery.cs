using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialScoresForTagsQuery(
    MixEnum Mix,
    IReadOnlyCollection<string> Tags,
    IReadOnlyCollection<Guid> ChartIds) : IQuery<OfficialTagScores>;
