using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartComments.Domain;

internal interface ICommentArchiveRepository
{
    Task<IReadOnlyList<Guid>> ArchiveCommunity(Guid communityId, Name communityName, DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
