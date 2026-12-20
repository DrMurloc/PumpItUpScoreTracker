using ScoreTracker.SharedKernel.Messaging;

using ScoreTracker.Identity.Contracts;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyAvatarQuery : IQuery<MyAvatarRecord>;
