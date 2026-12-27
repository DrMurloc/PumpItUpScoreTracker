using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Domain;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class ContributionsDeletionConsumer : IConsumer<ContributionsDeletionRequestedEvent>
{
    private readonly IBus _bus;
    private readonly IContributionDeletionRepository _deletions;
    private readonly FinishedWeeks _finishedWeeks;

    public ContributionsDeletionConsumer(IContributionDeletionRepository deletions, IBus bus, FinishedWeeks finishedWeeks)
    {
        _deletions = deletions;
        _bus = bus;
        _finishedWeeks = finishedWeeks;
    }

    public async Task Consume(ConsumeContext<ContributionsDeletionRequestedEvent> context)
    {
        var (userId, items) = context.Message;
        await _deletions.Delete(userId, items, context.CancellationToken);
        if (!items.HasFlag(ContributionDeletionItems.WeeklyAndDailyStep)) return;

        _finishedWeeks.LetGo();
        foreach (var mix in Enum.GetValues<MixEnum>().Where(m => m.HasWeeklyBoard()))
            await _bus.Publish(new ChallengeEntriesChangedEvent(userId, mix), context.CancellationToken);
    }
}
