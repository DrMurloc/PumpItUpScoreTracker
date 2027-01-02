using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMixPageQuery(MixEnum Mix, Guid? UserId) : IQuery<MixPage>
{
    public MixEnum? ComparedWith { get; init; }

    public MixChange? Show { get; init; }
}
