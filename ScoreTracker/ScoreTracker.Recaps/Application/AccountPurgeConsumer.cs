using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class AccountPurgeConsumer(IAccountPurgeRepository purge, RecapGate gate)
    : IConsumer<AccountPurgeStartedEvent>
{
    public async Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        using var turn = await gate.Enter(context.CancellationToken);
        await purge.DeleteAllForUser(context.Message.RetiredUserId, context.CancellationToken);
    }
}
