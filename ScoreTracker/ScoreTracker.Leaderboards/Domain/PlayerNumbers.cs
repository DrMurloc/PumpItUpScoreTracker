using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Domain;

internal static class PlayerNumbers
{
    private const int PlaysTheOfficialSiteLists = 50;

    public static IReadOnlyList<PlayerNumber> WorkOut(StoredScores stored, ChallengeEntries entries,
        IReadOnlyCollection<RecordedPhoenixScore> onPad, MixFacts mix)
    {
        if (stored is { Records.Count: 0, Plays.Count: 0, EarlierJudgedPlays.Count: 0 }
            && entries is { Weekly.Count: 0, Daily.Count: 0 })
            return Array.Empty<PlayerNumber>();

        return FromJudgments(stored, mix)
            .Concat(FromPlays(stored.Plays, mix))
            .Append(FullImports(stored))
            .Append(MostTries(stored))
            .Concat(LongestStreak(stored.Plays, mix))
            .Concat(FromRecords(stored.Records, mix))
            .Concat(FromEntries(entries, mix))
            .Concat(PlayerFacts.WorkOut(stored, onPad, mix))
            .Where(number => number.Kind.IsOn(mix.Mix))
            .ToArray();
    }

    public static IReadOnlyList<(Guid UserId, PlayerNumber Number)> OfEveryone(IEnumerable<ChartFirsts> players,
        IEnumerable<ChartPlacement> bestPlacements)
    {
        return players.SelectMany(player => new[]
            {
                (player.UserId, new PlayerNumber(PlayerNumberKind.ChartFirsts, player.Firsts)),
                (player.UserId, new PlayerNumber(PlayerNumberKind.ChartsPlayed, player.ChartsPlayed)),
                (player.UserId, new PlayerNumber(PlayerNumberKind.ChartsThatCount, player.ChartsThatCount))
            })
            .Concat(bestPlacements.Select(best => (best.UserId, PlayerFacts.BestChartPlacement(best))))
            .ToArray();
    }

    private static IEnumerable<PlayerNumber> FromJudgments(StoredScores stored, MixFacts mix)
    {
        var judged = stored.EarlierJudgedPlays.Concat(stored.Plays)
            .Where(p => p.Judgements != null)
            .Select(p => (p.ChartId, Judgements: p.Judgements!))
            .ToArray();

        yield return new PlayerNumber(PlayerNumberKind.ArrowsPressed,
            judged.Sum(p => (double)Arrows(p.Judgements)), judged.Length);
        yield return new PlayerNumber(PlayerNumberKind.Steps,
            judged.Sum(p => Arrows(p.Judgements) * (1 - mix.HoldTickShareOf(p.ChartId))), judged.Length);
        yield return new PlayerNumber(PlayerNumberKind.Perfects,
            judged.Sum(p => (double)p.Judgements.Perfects), judged.Length);
        yield return new PlayerNumber(PlayerNumberKind.Bads,
            judged.Sum(p => (double)p.Judgements.Bads), judged.Length);
        yield return new PlayerNumber(PlayerNumberKind.Misses,
            judged.Sum(p => (double)p.Judgements.Misses), judged.Length);
    }

    private static int Arrows(JudgementCounts judgements)
    {
        return judgements.Perfects + judgements.Greats + judgements.Goods + judgements.Bads;
    }

    private static IEnumerable<PlayerNumber> FromPlays(IReadOnlyList<ScoreJournalEntry> plays, MixFacts mix)
    {
        var seconds = plays.Select(p => SecondsPlayed(p, mix.ChartOf(p.ChartId))).Where(s => s > 0).ToArray();

        yield return new PlayerNumber(PlayerNumberKind.TimePlayed, seconds.Sum(), seconds.Length);
        yield return new PlayerNumber(PlayerNumberKind.DaysPlayed,
            plays.Select(p => PlayDay.Of(p.OccurredAt)).Distinct().Count(), plays.Count);
        yield return HowMany(PlayerNumberKind.Plays, plays.Count);
        yield return HowMany(PlayerNumberKind.JudgedPlays, plays.Count(p => p.Judgements != null));
        yield return HowMany(PlayerNumberKind.StageBreaks, plays.Count(p => p.IsStageBroken));
        yield return HowMany(PlayerNumberKind.RoughGames,
            plays.Count(p => p is { IsBroken: false, Plate: PhoenixPlate.RoughGame }));
    }

    private static PlayerNumber FullImports(StoredScores stored)
    {
        return new PlayerNumber(PlayerNumberKind.FullImports, stored.EarlierJudgedPlays.Concat(stored.Plays)
            .Where(p => p is
            {
                Source: ScoreJournalEntry.OfficialImportSource, SessionId: not null, Judgements: not null
            })
            .GroupBy(p => p.SessionId)
            .Count(import => import.Count() >= PlaysTheOfficialSiteLists));
    }

    private static PlayerNumber HowMany(PlayerNumberKind kind, int plays)
    {
        return new PlayerNumber(kind, plays, plays);
    }

    private static double SecondsPlayed(ScoreJournalEntry play, Chart chart)
    {
        var wholeSong = chart.Song.Duration.TotalSeconds;
        if (!play.IsStageBroken) return wholeSong;

        return play.Judgements != null && chart.NoteCount > 0
            ? wholeSong * Math.Min(1, (double)play.Judgements.NoteCount / chart.NoteCount.Value)
            : 0;
    }

    private static PlayerNumber MostTries(StoredScores stored)
    {
        var (tries, firstPass) = stored.Plays
            .Where(p => !stored.ChartsPassedOutsidePlays.Contains(p.ChartId))
            .GroupBy(p => p.ChartId)
            .Select(chart => (Tries: chart.TakeWhile(p => p.IsBroken).Count() + 1,
                FirstPass: chart.FirstOrDefault(p => !p.IsBroken)))
            .Where(chart => chart.FirstPass != null)
            .OrderByDescending(chart => chart.Tries)
            .ThenByDescending(chart => chart.FirstPass!.OccurredAt)
            .FirstOrDefault();
        return HowMany(PlayerNumberKind.MostTries, tries) with { ChartId = firstPass?.ChartId };
    }

    private static IEnumerable<PlayerNumber> LongestStreak(IEnumerable<ScoreJournalEntry> plays, MixFacts mix)
    {
        var streak = TopGradeStreak.Longest(plays, mix);
        yield return HowMany(PlayerNumberKind.LongestStreak, streak.Count);
        if (streak.Count == 0) yield break;

        var levels = streak.Select(p => (int)mix.ChartOf(p.ChartId).Level).ToArray();
        yield return new PlayerNumber(PlayerNumberKind.StreakLowestLevel, levels.Min(), streak.Count);
        yield return new PlayerNumber(PlayerNumberKind.StreakHighestLevel, levels.Max(), streak.Count);
    }

    private static IEnumerable<PlayerNumber> FromRecords(IReadOnlyList<RecordedPhoenixScore> records, MixFacts mix)
    {
        yield return new PlayerNumber(PlayerNumberKind.PerfectGames,
            records.Count(r => !r.IsBroken && r.Score == PhoenixScore.Max));
        yield return new PlayerNumber(PlayerNumberKind.FullCombos,
            records.Count(r => r.Plate is PhoenixPlate.UltimateGame or PhoenixPlate.PerfectGame));
        yield return new PlayerNumber(PlayerNumberKind.CoOpPasses,
            records.Count(r => !r.IsBroken && mix.ChartOf(r.ChartId).Type == ChartType.CoOp));
    }

    private static IEnumerable<PlayerNumber> FromEntries(ChallengeEntries entries, MixFacts mix)
    {
        if (!mix.Mix.HasWeeklyBoard()) yield break;

        var weeks = CountedBoards.Weeks(mix.Mix, entries.Weekly, mix.Charts);
        var days = CountedBoards.Days(mix.Mix, entries.Daily, mix.Charts);
        yield return new PlayerNumber(PlayerNumberKind.WeeklyCharts, weeks.Sum(w => w.Sum), weeks.Count);
        yield return new PlayerNumber(PlayerNumberKind.BestWeek, weeks.Select(w => w.Sum).DefaultIfEmpty().Max());
        yield return new PlayerNumber(PlayerNumberKind.DailyStep, days.Sum(d => d.Entry.Value), days.Count);
    }
}
