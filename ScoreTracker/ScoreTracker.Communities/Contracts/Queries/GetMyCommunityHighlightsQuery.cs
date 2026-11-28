using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyCommunityHighlightsQuery(
    IReadOnlyCollection<Name> Communities,
    MixEnum Mix,
    bool IncludeOwnWins,
    int Take) : IQuery<IEnumerable<PlayerHighlightRecord>>;
