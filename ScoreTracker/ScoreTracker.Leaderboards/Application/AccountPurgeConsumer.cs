using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.Leaderboards.Domain;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class AccountPurgeConsumer(IAccountPurgeRepository purge) : IConsumer<AccountPurgeStartedEvent>
{
    public Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        return purge.DeleteAllForUser(context.Message.RetiredUserId, context.CancellationToken);
    }
}
