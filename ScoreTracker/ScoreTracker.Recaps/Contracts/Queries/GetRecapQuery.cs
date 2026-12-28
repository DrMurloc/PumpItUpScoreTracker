using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Recaps.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRecapQuery(string Edition, Guid UserId) : IQuery<SeenRecap?>
{
    public bool WithEverybody { get; init; }

    public bool WithTheNamesInFirst { get; init; }
}
