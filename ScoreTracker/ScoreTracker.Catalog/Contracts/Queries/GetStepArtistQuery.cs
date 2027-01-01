using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetStepArtistQuery(string Address, MixEnum InView, Guid? UserId)
    : ArtistQuestion(Address, InView, UserId), IQuery<ArtistAtAnAddress<StepArtistPage>>;
