using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetNumberCardsQuery(MixEnum Mix) : IQuery<NumberCards>;
