using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Recaps.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record HasRecapQuery(string Edition, Guid UserId) : IQuery<bool>;
