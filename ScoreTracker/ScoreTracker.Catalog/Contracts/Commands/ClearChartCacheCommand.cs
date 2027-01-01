using MediatR;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ClearChartCacheCommand : IRequest;
