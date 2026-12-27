using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRankingAWeekAgoQuery(MixEnum Mix, Name CommunityName, bool WithGuests)
    : IQuery<IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>>;
