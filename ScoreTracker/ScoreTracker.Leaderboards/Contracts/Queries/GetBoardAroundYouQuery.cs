using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetBoardAroundYouQuery(MixEnum Mix, BorrowedEyes Eyes, bool IsPublic) : IQuery<BoardAroundYou>;
