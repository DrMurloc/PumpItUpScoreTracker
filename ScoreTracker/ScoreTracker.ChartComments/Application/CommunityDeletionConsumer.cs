using MassTransit;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.Communities.Contracts.Events;
using ScoreTracker.Translations.Contracts.Messages;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.ChartComments.Application;

internal sealed class CommunityDeletionConsumer : IConsumer<CommunityDeletedEvent>
{
    private readonly ICommentArchiveRepository _archive;
    private readonly IDateTimeOffsetAccessor _clock;

    public CommunityDeletionConsumer(ICommentArchiveRepository archive, IDateTimeOffsetAccessor clock)
    {
        _archive = archive;
        _clock = clock;
    }

    public async Task Consume(ConsumeContext<CommunityDeletedEvent> context)
    {
        var archived = await _archive.ArchiveCommunity(context.Message.CommunityId,
            context.Message.CommunityName, _clock.Now, context.CancellationToken);

        if (archived.Count > 0)
            await context.Publish(new DiscardTranslationRequestsCommand(
                archived.Select(CommentSourceKeys.For).ToArray()), context.CancellationToken);
    }
}
