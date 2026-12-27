using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class AccountPurgeConsumer(IAccountPurgeRepository purge, KeptPlayers kept, RecapGate gate, PurgedAccounts purged)
    : IConsumer<AccountPurgeStartedEvent>
{
    public async Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        using var turn = await gate.Enter(context.CancellationToken);
        purged.Add(context.Message.RetiredUserId);
        await purge.DeleteAllForUser(context.Message.RetiredUserId, context.CancellationToken);
        kept.Remove(context.Message.RetiredUserId);
    }
}
