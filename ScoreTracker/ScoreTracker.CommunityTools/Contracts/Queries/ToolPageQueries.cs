namespace ScoreTracker.CommunityTools.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetToolPageQuery(Guid ToolId) : IQuery<ToolPageRecord?>;

[ExcludeFromCodeCoverage]
public sealed record GetMyToolNamesQuery : IQuery<IReadOnlyList<ToolNameRecord>>;
