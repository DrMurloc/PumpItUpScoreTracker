using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class RecordObservedPlaysHandler(IScoreJournalRepository journal, IMemoryCache cache,
        IChartRepository charts, SeasonalBestWriter seasonalBests, IBus bus,
        ILogger<RecordObservedPlaysHandler> logger)
    : IRequestHandler<RecordObservedPlaysCommand>
{
    public async Task Handle(RecordObservedPlaysCommand request, CancellationToken cancellationToken)
    {
        var plays = request.Plays
            .Where(p => !BestAttemptPolicy.IsWalkOff(p.IsBroken, p.Score, p.Judgements))
            .ToArray();
        if (plays.Length == 0) return;

        var facts = new Dictionary<Guid, ChartFacts>();
        foreach (var chartId in plays.Where(p => p.Judgements != null).Select(p => p.ChartId).Distinct())
            facts[chartId] = await NoteCountWatch.FactsFor(charts, request.Mix, chartId, cancellationToken);

        var warned = new HashSet<Guid>();
        var entries = plays.Select(p =>
            {
                var chart = facts.GetValueOrDefault(p.ChartId);
                if (warned.Add(p.ChartId))
                    NoteCountWatch.WarnOnDisagreement(logger, request.Mix, p.ChartId, p.Judgements, chart.NoteCount,
                        p.IsBroken, p.IsStageBroken);
                var isBroken = p.IsBroken || p.IsStageBroken;
                var score = p.IsStageBroken ? null : p.Score;
                return new ScoreJournalEntry(p.PlayedAt, request.Source, request.UserId, p.ChartId,
                    score, BestAttemptPolicy.PlateFor(isBroken, p.Plate), isBroken, request.Mix,
                    request.SessionId,
                    PhoenixComboSolver.WithMaxCombo(p.Judgements, score, chart.NoteCount, isBroken), false,
                    IsStageBroken: p.IsStageBroken,
                    Cause: NoteCountWatch.CauseFor(p.IsStageBroken, p.Judgements, chart, request.Mix));
            })
            .ToArray();

        await journal.AppendObservations(entries, cancellationToken);
        await bus.Publish(new StoredScoresChangedEvent(request.UserId, request.Mix), cancellationToken);

        await seasonalBests.Write(request.Mix, request.UserId, request.Source,
            entries.Where(e => request.IncludeBroken || !e.IsBroken)
                .Select(e => new SeasonalBestWriter.Candidate(
                new RecordedPhoenixScore(e.ChartId, e.Score, e.Plate, e.IsBroken, e.OccurredAt, e.Source,
                    e.Judgements),
                    RaisedExistingRecord: false, e.IsStageBroken)).ToArray(),
            cancellationToken);

        if (request.SessionId is { } sessionId)
        {
            var replayed = entries.Where(e => e.IsStageBroken && e.Judgements != null)
                .Select(e => e.ChartId)
                .Distinct()
                .ToDictionary(chartId => chartId, chartId => facts[chartId]);
            if (replayed.Count > 0)
                await SessionStageBreaks.Resolve(journal, request.UserId, request.Mix, sessionId, replayed,
                    cancellationToken);
        }

        foreach (var chartId in entries.Select(e => e.ChartId).Distinct())
            cache.Remove(LedgerCacheKeys.LimboBoard(request.Mix, chartId));
    }
}
