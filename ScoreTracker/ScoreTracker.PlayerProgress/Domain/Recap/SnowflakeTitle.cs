using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Domain.Recap;

[ExcludeFromCodeCoverage]
internal sealed record SnowflakeTitle(Name Title, double HolderShare);
