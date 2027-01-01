using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSongsAtAddressQuery(string Address, MixEnum Mix, Guid? UserId) : IQuery<SongsAtAnAddress>;
