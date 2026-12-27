using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Domain;

internal sealed class PlaySums
{
    private readonly IReadOnlyDictionary<Guid, Chart> _charts;
    private readonly HashSet<DateOnly> _daysSoFar = new();
    private readonly ILookup<Guid?, JudgementCounts> _judgements;
    private readonly ILookup<Guid?, ScoreJournalEntry> _perfectGames;
    private readonly ILookup<Guid?, ScoreJournalEntry> _plays;

    public PlaySums(IReadOnlyCollection<KeptRow> rows, IReadOnlyDictionary<Guid, Chart> charts)
    {
        var stored = PlayPolicy.Classify(Array.Empty<RecordedPhoenixScore>(), rows, charts);
        _charts = charts;
        _plays = stored.Plays.ToLookup(play => play.SessionId);
        _judgements = stored.EarlierJudgedPlays.Concat(stored.Plays).Where(play => play.Judgements != null)
            .ToLookup(play => play.SessionId, play => play.Judgements!);
        _perfectGames = rows.Select(row => row.Entry).Where(play => charts.ContainsKey(play.ChartId))
            .GroupBy(play => play.ChartId)
            .Select(SessionUndoReplay.BestOf)
            .OfType<ScoreJournalEntry>()
            .Where(best => !best.IsBroken && best.Score == PhoenixScore.Max)
            .ToLookup(best => best.SessionId);
        PlaysCountSince = stored.Plays.Select(play => (DateTimeOffset?)play.OccurredAt).FirstOrDefault();
    }

    public DateTimeOffset? PlaysCountSince { get; }

    public SessionHistory.SessionSums OfTheNext(IReadOnlyCollection<Guid?> storedSessions)
    {
        var plays = storedSessions.SelectMany(id => _plays[id]).ToArray();
        var judgements = storedSessions.SelectMany(id => _judgements[id]).ToArray();
        return new SessionHistory.SessionSums(
            judgements.Sum(PlayMeasure.Arrows),
            judgements.Sum(judged => judged.Perfects),
            TimeSpan.FromSeconds(plays.Sum(play => PlayMeasure.SecondsPlayed(play, _charts[play.ChartId]))),
            plays.Length,
            plays.Count(play => _daysSoFar.Add(PlayDay.Of(play.OccurredAt))),
            storedSessions.Sum(id => _perfectGames[id].Count()));
    }
}
