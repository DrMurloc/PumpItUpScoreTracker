using MassTransit;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Messages;

namespace ScoreTracker.Communities.Application;

internal sealed class CommunityHighlightPurgeConsumer : IConsumer<PurgePlayerHighlightsCommand>
{
    private const int RetentionDays = 30;

    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ICommunityHighlightRepository _highlights;

    public CommunityHighlightPurgeConsumer(ICommunityHighlightRepository highlights,
        IDateTimeOffsetAccessor dateTime)
    {
        _highlights = highlights;
        _dateTime = dateTime;
    }

    public async Task Consume(ConsumeContext<PurgePlayerHighlightsCommand> context)
    {
        await _highlights.PurgeBefore(_dateTime.Now.AddDays(-RetentionDays), context.CancellationToken);
    }
}
