using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class BackfillStageBreakCausesConsumer(IScoreJournalRepository journal, IChartRepository charts,
        ILogger<BackfillStageBreakCausesConsumer> logger)
    : IConsumer<BackfillStageBreakCausesCommand>
{
    private static readonly MixEnum[] Mixes =
        Enum.GetValues<MixEnum>().Where(m => MixProfiles.For(m).HasLifebarModel).ToArray();

    public async Task Consume(ConsumeContext<BackfillStageBreakCausesCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        foreach (var mix in Mixes)
        {
            var users = await journal.GetUsersWithJudgedEntries(mix, cancellationToken);
            var rows = 0;
            var named = 0;
            foreach (var userId in users)
            {
                var (solved, withTarget) = await BackfillUser(mix, userId, cancellationToken);
                rows += solved;
                named += withTarget;
            }

            logger.LogInformation(
                "Stage break cause backfill on {Mix}: {Users} players, {Rows} stage breaks re-solved, {Named} naming a command",
                mix, users.Count, rows, named);
        }
    }

    private async Task<(int Rows, int Named)> BackfillUser(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var stageBreaks = await journal.GetJudgedStageBreaks(userId, mix, cancellationToken);
        if (stageBreaks.Count == 0) return (0, 0);

        var facts = new Dictionary<Guid, ChartFacts>();
        foreach (var chartId in stageBreaks.Select(e => e.ChartId).Distinct())
            facts[chartId] = await NoteCountWatch.FactsFor(charts, mix, chartId, cancellationToken);

        var causes = stageBreaks
            .GroupBy(e => (e.ChartId, e.SessionId, Day: e.SessionId == null ? e.OccurredAt.Date : (DateTime?)null))
            .SelectMany(streak =>
            {
                var runs = streak.OrderBy(e => e.OccurredAt).ToArray();
                var solved = NoteCountWatch.CausesFor(runs.Select(e => e.Judgements!).ToArray(),
                    facts[streak.Key.ChartId], mix);
                return runs.Select((e, i) => (e.ChartId, e.OccurredAt, solved[i]));
            })
            .ToArray();
        await journal.SetStageBreakCauses(userId, mix, causes, cancellationToken);

        return (causes.Length, causes.Count(c => c.Item3.IsNamed));
    }
}
