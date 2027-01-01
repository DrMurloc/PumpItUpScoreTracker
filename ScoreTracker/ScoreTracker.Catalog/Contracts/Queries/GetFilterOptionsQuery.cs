using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetFilterOptionsQuery(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId, string Filter)
    : IQuery<FilterAsOptions>
{
    public GetFilterOptionsQuery(MixEnum mix, Guid? userId, string filter) : this([mix], userId, filter)
    {
    }

    public Listed Of { get; init; }

    public string? PlainSearch { get; init; }

    public IReadOnlyCollection<FilterPart> Open { get; init; } = Enum.GetValues<FilterPart>();

    public FilterPress? Press { get; init; }

    public IReadOnlyList<FilterLevel>? Levels { get; init; }

    public string? SongArtist { get; init; }

    public string? StepArtist { get; init; }
}
