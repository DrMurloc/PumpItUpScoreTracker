namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRunDaysQuery(DateOnly Since, string? Name = null) : IQuery<RunDaysRecord>;
