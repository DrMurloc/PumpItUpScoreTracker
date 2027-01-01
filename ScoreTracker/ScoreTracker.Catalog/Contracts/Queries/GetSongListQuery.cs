using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSongListQuery(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId, MixEnum InView)
    : ListQuestion(Mixes, UserId), IQuery<SongListPage>
{
    public SongListSort Sort { get; init; }

    public Listed FoundAs { get; init; } = Listed.Songs;
}
