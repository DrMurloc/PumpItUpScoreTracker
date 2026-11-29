using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class BackfillMaxCombosConsumer(IPhoenixRecordRepository records, IScoreJournalRepository journal,
        IChartRepository charts, ILogger<BackfillMaxCombosConsumer> logger)
    : IConsumer<BackfillMaxCombosCommand>
{
    private static readonly MixEnum[] Mixes = Enum.GetValues<MixEnum>().Where(m => !m.UsesLegacyScoring()).ToArray();

    public async Task Consume(ConsumeContext<BackfillMaxCombosCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        foreach (var mix in Mixes)
        {
            var users = (await records.GetUsersWithJudgedRecords(mix, cancellationToken))
                .Concat(await journal.GetUsersWithJudgedEntries(mix, cancellationToken))
                .Distinct()
                .ToArray();
            var recordRows = 0;
            var journalRows = 0;
            foreach (var userId in users)
            {
                var (r, j) = await BackfillUser(mix, userId, cancellationToken);
                recordRows += r;
                journalRows += j;
            }

            logger.LogInformation(
                "Max combo backfill on {Mix}: {Users} players, {RecordRows} records and {JournalRows} journal rows re-solved",
                mix, users.Length, recordRows, journalRows);
        }
    }

    private async Task<(int Records, int JournalRows)> BackfillUser(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var judgedRecords = (await records.GetRecordedScores(mix, userId, cancellationToken))
            .Where(r => r.Judgements != null)
            .ToArray();
        var judgedEntries = await journal.GetJudgedEntries(userId, mix, cancellationToken);

        var noteCounts = new Dictionary<Guid, int?>();
        foreach (var chartId in judgedRecords.Select(r => r.ChartId).Concat(judgedEntries.Select(e => e.ChartId))
                     .Distinct())
            noteCounts[chartId] = await NoteCountWatch.NoteCountFor(charts, mix, chartId, cancellationToken);

        await records.SetMaxCombos(mix, userId, judgedRecords
            .Select(r => (r.ChartId,
                PhoenixComboSolver.MaxComboFor(r.Judgements, r.Score, noteCounts[r.ChartId], r.IsBroken)))
            .ToArray(), cancellationToken);
        await journal.SetMaxCombos(userId, mix, judgedEntries
            .Select(e => (e.ChartId, e.OccurredAt,
                PhoenixComboSolver.MaxComboFor(e.Judgements, e.Score, noteCounts[e.ChartId], e.IsBroken)))
            .ToArray(), cancellationToken);

        return (judgedRecords.Length, judgedEntries.Count);
    }
}
