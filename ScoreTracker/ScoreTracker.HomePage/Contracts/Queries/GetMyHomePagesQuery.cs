namespace ScoreTracker.HomePage.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyHomePagesQuery : IQuery<IReadOnlyList<HomePageRecord>>;
