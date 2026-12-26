using ScoreTracker.Domain.Records;

namespace ScoreTracker.Application.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRecapShareCardQuery(RecapShareCard Card) : IQuery<byte[]>;
