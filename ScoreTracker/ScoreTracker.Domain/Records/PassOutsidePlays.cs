using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record PassOutsidePlays(Guid ChartId, PhoenixScore? Score, DateTimeOffset? KeptAt = null);
