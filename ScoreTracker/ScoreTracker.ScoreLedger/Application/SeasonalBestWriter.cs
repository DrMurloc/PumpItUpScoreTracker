using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class SeasonalBestWriter(IPhoenixRecordRepository records, ISeasonReader seasons,
    IDateTimeOffsetAccessor dateTime)
{
    public readonly record struct Candidate(RecordedPhoenixScore Score, bool RaisedExistingRecord,
        bool IsStageBroken = false);

    public async Task Write(MixEnum mix, Guid userId, string source, IReadOnlyList<Candidate> candidates,
        CancellationToken cancellationToken)
    {
        if (candidates.Count == 0) return;
        if (!mix.HasSeasons()) return;
        var calendar = await seasons.GetSeasons(cancellationToken);
        if (calendar.Count == 0) return;

        var now = dateTime.Now;
        await Persist(mix, userId, candidates,
            c => SeasonCountingPolicy.SeasonFor(source, c.Score.RecordedDate, c.RaisedExistingRecord, calendar, now),
            cancellationToken);
    }

    public async Task WriteInto(MixEnum mix, Guid userId, SeasonId season, IReadOnlyList<Candidate> candidates,
        CancellationToken cancellationToken)
    {
        if (candidates.Count == 0 || !mix.HasSeasons()) return;
        await Persist(mix, userId, candidates, _ => season, cancellationToken);
    }

    private async Task Persist(MixEnum mix, Guid userId, IReadOnlyList<Candidate> candidates,
        Func<Candidate, SeasonId?> route, CancellationToken cancellationToken)
    {
        var best = new Dictionary<(short Season, Guid Chart), RecordedPhoenixScore>();
        foreach (var candidate in candidates)
        {
            var score = candidate.Score;
            if (!BestAttemptPolicy.CanBeRecord(candidate.IsStageBroken) || score.Score == null) continue;
            var season = route(candidate);
            if (season == null) continue;

            var key = (season.Value.Value, score.ChartId);
            if (!best.TryGetValue(key, out var standing) ||
                BestAttemptPolicy.Beats(standing, score.Score, score.Plate, score.IsBroken))
                best[key] = score;
        }

        foreach (var ((season, chartId), score) in best)
        {
            var seasonId = SeasonId.From(season);
            var stored = await records.GetRecordedScore(mix, userId, chartId, seasonId, cancellationToken);
            if (!BestAttemptPolicy.Beats(stored, score.Score, score.Plate, score.IsBroken)) continue;
            await records.UpdateBestAttempt(mix, userId, score, seasonId, cancellationToken);
        }
    }
}
