using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSongOfAChartQuery(Guid ChartId) : IQuery<SongOfAChart?>;
