using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.WeeklyChallenge.Domain;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class AccountPurgeConsumer : IConsumer<AccountPurgeStartedEvent>
{
    private readonly FinishedWeeks _finishedWeeks;
    private readonly IAccountPurgeRepository _purge;

    public AccountPurgeConsumer(IAccountPurgeRepository purge, FinishedWeeks finishedWeeks)
    {
        _purge = purge;
        _finishedWeeks = finishedWeeks;
    }

    public async Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        await _purge.DeleteAllForUser(context.Message.RetiredUserId, context.CancellationToken);
        _finishedWeeks.LetGo();
    }
}
