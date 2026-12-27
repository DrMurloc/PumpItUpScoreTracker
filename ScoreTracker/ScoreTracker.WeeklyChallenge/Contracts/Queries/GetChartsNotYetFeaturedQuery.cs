using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartsNotYetFeaturedQuery(MixEnum Mix) : IQuery<IReadOnlyList<Chart>>;
