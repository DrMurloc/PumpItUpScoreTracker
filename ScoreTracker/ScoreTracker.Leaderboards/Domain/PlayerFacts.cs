using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Leaderboards.Domain;

internal static class PlayerFacts
{
    public static IEnumerable<PlayerNumber> WorkOut(StoredScores stored, IReadOnlyCollection<RecordedPhoenixScore> onPad,
        MixFacts mix)
    {
        return new[]
        {
            MostPlayedChart(stored.Plays), RarestPass(stored, mix), PadAndKeyboard(stored.Records, onPad),
            ClosestCall(stored.Records, mix), BiggestJump(stored), BiggestDay(stored.Plays)
        }.OfType<PlayerNumber>();
    }

    public static PlayerNumber BestChartPlacement(ChartPlacement best)
    {
        return new PlayerNumber(PlayerNumberKind.BestChartPlacement, best.Place, best.Players, best.ChartId);
    }

    private static PlayerNumber? MostPlayedChart(IEnumerable<ScoreJournalEntry> plays)
    {
        return plays.GroupBy(p => p.ChartId)
            .OrderByDescending(chart => chart.Count())
            .ThenByDescending(chart => chart.Max(p => p.OccurredAt))
            .Select(chart => new PlayerNumber(PlayerNumberKind.MostPlayedChart, chart.Count(), chart.Count(), chart.Key))
            .FirstOrDefault();
    }

    private static PlayerNumber? BiggestDay(IEnumerable<ScoreJournalEntry> plays)
    {
        return plays.GroupBy(p => PlayDay.Of(p.OccurredAt))
            .OrderByDescending(day => day.Count())
            .ThenByDescending(day => day.Key)
            .Select(day => new PlayerNumber(PlayerNumberKind.BiggestDay, day.Key.DayNumber, day.Count()))
            .FirstOrDefault();
    }

    private static PlayerNumber? RarestPass(StoredScores stored, MixFacts mix)
    {
        var themselves = stored.AreRecordsPublic ? 0 : 1;
        return stored.Records.Where(r => !r.IsBroken)
            .OrderBy(r => mix.PublicPassesOn(r.ChartId))
            .ThenByDescending(r => (int)mix.ChartOf(r.ChartId).Level)
            .ThenByDescending(r => r.RecordedDate)
            .Select(r => new PlayerNumber(PlayerNumberKind.RarestPass, mix.PublicPassesOn(r.ChartId) + themselves,
                ChartId: r.ChartId))
            .FirstOrDefault();
    }

    private static PlayerNumber? PadAndKeyboard(IEnumerable<RecordedPhoenixScore> records,
        IEnumerable<RecordedPhoenixScore> onPad)
    {
        return records.Join(onPad, onKeyboard => onKeyboard.ChartId, pad => pad.ChartId,
                (onKeyboard, pad) => (OnKeyboard: onKeyboard, Pad: pad, Points: onKeyboard.Score - pad.Score))
            .Where(both => both.Points > 0 && (both.Pad.IsBroken || !both.OnKeyboard.IsBroken))
            .OrderByDescending(both => both.Points)
            .ThenByDescending(both => both.OnKeyboard.RecordedDate)
            .Select(both => new PlayerNumber(PlayerNumberKind.PadAndKeyboard, both.Points!.Value,
                ChartId: both.OnKeyboard.ChartId))
            .FirstOrDefault();
    }

    private static PlayerNumber? ClosestCall(IEnumerable<RecordedPhoenixScore> records, MixFacts mix)
    {
        return records.Where(r => r is { IsBroken: false, Score: not null })
            .Select(r => (Record: r, Grade: GradeProgress.Of(r.Score!.Value, mix.Mix)))
            .Where(r => r.Grade.NextGrade != null)
            .OrderBy(r => r.Grade.PointsToNext)
            .ThenByDescending(r => r.Record.RecordedDate)
            .Select(r => new PlayerNumber(PlayerNumberKind.ClosestCall, r.Record.Score!.Value, ChartId: r.Record.ChartId))
            .FirstOrDefault();
    }

    private static PlayerNumber? BiggestJump(StoredScores stored)
    {
        var outsidePlays = stored.PassesOutsidePlays.ToLookup(pass => pass.ChartId);
        return stored.Plays.Where(p => p is { IsBroken: false, Score: not null })
            .GroupBy(p => p.ChartId)
            .SelectMany(chart => Jumps(chart, outsidePlays[chart.Key].Where(pass => pass.Score != null).ToArray()))
            .OrderByDescending(jump => jump.Points)
            .ThenByDescending(jump => jump.Play.OccurredAt)
            .Select(jump => new PlayerNumber(PlayerNumberKind.BiggestJump, jump.Points, ChartId: jump.Play.ChartId))
            .FirstOrDefault();
    }

    private static IEnumerable<(ScoreJournalEntry Play, int Points)> Jumps(IEnumerable<ScoreJournalEntry> passes,
        IReadOnlyCollection<PassOutsidePlays> outsidePlays)
    {
        int? bestPlay = null;
        foreach (var play in passes)
        {
            int score = play.Score!.Value;
            var best = outsidePlays.Where(pass => pass.KeptAt == null || pass.KeptAt < play.OccurredAt)
                .Select(pass => (int?)pass.Score!.Value)
                .Append(bestPlay)
                .Max();
            var mayHaveHadABetterOne = !play.IsBest && outsidePlays.Any(pass => pass.Score!.Value > score);
            if (score > best && !mayHaveHadABetterOne) yield return (play, score - best.Value);

            bestPlay = Math.Max(bestPlay ?? 0, score);
        }
    }
}
