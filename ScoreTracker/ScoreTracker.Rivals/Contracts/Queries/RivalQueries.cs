using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Rivals.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyRivalsQuery(MixEnum Mix) : IQuery<IReadOnlyList<RivalSubject>>;

[ExcludeFromCodeCoverage]
public sealed record GetRivalsOfMeQuery : IQuery<IReadOnlyList<RivalOfMeRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetMyBlockedPlayersQuery : IQuery<IReadOnlyList<BlockedPlayerRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetMyRivalInviteCodeQuery : IQuery<string?>;

[ExcludeFromCodeCoverage]
public sealed record GetRivalInvitePreviewQuery(string Code) : IQuery<RivalInvitePreviewRecord?>;

[ExcludeFromCodeCoverage]
public sealed record SearchRivalCandidatesQuery(string Term, int Take = 20)
    : IQuery<IReadOnlyList<RivalCandidateRecord>>;

[ExcludeFromCodeCoverage]
public sealed record SearchRivalTagsQuery(MixEnum Mix, string Term, int Take = 20)
    : IQuery<IReadOnlyList<string>>;

[ExcludeFromCodeCoverage]
public sealed record GetRivalScoresForChartsQuery(MixEnum Mix, IReadOnlyCollection<Guid> ChartIds)
    : IQuery<RivalChartScores>;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerHeadToHeadQuery(MixEnum Mix, Guid OpponentUserId, ChartType? ChartType = null,
    DifficultyLevel? Level = null) : IQuery<RivalHeadToHeadRecord?>;

[ExcludeFromCodeCoverage]
public sealed record GetMyRivalHighlightsQuery(MixEnum Mix, int Take) : IQuery<IEnumerable<PlayerHighlightRecord>>;
