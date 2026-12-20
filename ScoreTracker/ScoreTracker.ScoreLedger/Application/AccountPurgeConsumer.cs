using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class AccountPurgeConsumer : IConsumer<AccountPurgeStartedEvent>
{
    private readonly IAccountPurgeRepository _purge;

    public AccountPurgeConsumer(IAccountPurgeRepository purge)
    {
        _purge = purge;
    }

    public Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        return _purge.DeleteAllForUser(context.Message.RetiredUserId, context.CancellationToken);
    }
}
