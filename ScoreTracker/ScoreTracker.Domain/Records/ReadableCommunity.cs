using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record ReadableCommunity(Guid Id, Name Name, bool IsPrivate);
