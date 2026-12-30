using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSongLineQuery(Guid ChartId, MixEnum Mix) : IQuery<SongLineRecord?>;
