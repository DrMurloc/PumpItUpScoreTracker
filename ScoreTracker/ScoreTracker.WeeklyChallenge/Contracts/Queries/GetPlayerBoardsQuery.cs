using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerBoardsQuery(Guid UserId, MixEnum Mix) : IQuery<PlayerBoards>;
