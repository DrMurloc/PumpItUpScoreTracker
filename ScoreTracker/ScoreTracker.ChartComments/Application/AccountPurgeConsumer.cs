using MassTransit;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.Domain.Events;
using ScoreTracker.Translations.Contracts.Messages;

namespace ScoreTracker.ChartComments.Application;

internal sealed class AccountPurgeConsumer : IConsumer<AccountPurgeStartedEvent>
{
    private readonly IAccountPurgeRepository _purge;

    public AccountPurgeConsumer(IAccountPurgeRepository purge)
    {
        _purge = purge;
    }

    public async Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        var touched = await _purge.DeleteAllForUser(context.Message.RetiredUserId, context.CancellationToken);

        if (touched.Count > 0)
            await context.Publish(new DiscardTranslationRequestsCommand(
                touched.Select(CommentSourceKeys.For).ToArray()), context.CancellationToken);
    }
}
