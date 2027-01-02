using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPeopleListQuery(Listed Of, IReadOnlyCollection<MixEnum> Mixes, Guid? UserId)
    : ListQuestion(Mixes, UserId), IQuery<PeopleListPage>
{
    public PeopleListSort Sort { get; init; }
}
