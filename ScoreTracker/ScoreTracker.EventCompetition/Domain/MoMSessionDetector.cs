using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Domain;

internal sealed record MoMPlay(
    Guid ChartId,
    DateTimeOffset PlayedAt,
    TimeSpan Duration,
    ChartType Type,
    bool IsStageBroken)
{
    public DateTimeOffset EndsAt => PlayedAt + Duration;
}

internal sealed record MoMPlayBlock(int StartIndex, int EndIndex, DateTimeOffset From, DateTimeOffset To, int Plays);

internal sealed record MoMSessionWindow(
    int StartIndex,
    int EndIndex,
    ChartType Type,
    int Charts,
    TimeSpan SongTime,
    TimeSpan Rest);

internal sealed record MoMBreak(TimeSpan Length, Guid BeforeChartId, DateTimeOffset BeforePlayedAt);

internal sealed record MoMRangeChecks(
    int Charts,
    TimeSpan SongTime,
    bool OverWindowBeforeLast,
    TimeSpan Span,
    bool SpanOverWindow,
    MoMBreak? LongestBreak,
    int StageBreaksSkipped,
    int WrongTypeSkipped,
    int RepeatPlays);

internal static class MoMSessionDetector
{
    public static readonly TimeSpan BlockGap = TimeSpan.FromMinutes(15);

    public static IReadOnlyList<MoMPlayBlock> Split(IReadOnlyList<MoMPlay> plays)
    {
        if (plays.Count == 0) return Array.Empty<MoMPlayBlock>();

        var blocks = new List<MoMPlayBlock>();
        var start = 0;
        for (var i = 1; i <= plays.Count; i++)
        {
            if (i < plays.Count && GapBefore(plays, i) <= BlockGap) continue;

            blocks.Add(new MoMPlayBlock(start, i - 1, plays[start].PlayedAt, plays[i - 1].EndsAt, i - start));
            start = i;
        }

        return blocks;
    }

    public static TimeSpan GapBefore(IReadOnlyList<MoMPlay> plays, int index)
    {
        var gap = plays[index].PlayedAt - plays[index - 1].EndsAt;
        return gap < TimeSpan.Zero ? TimeSpan.Zero : gap;
    }

    public static MoMPlayBlock? Suggest(IReadOnlyList<MoMPlay> plays, ChartType type, TimeSpan window)
    {
        MoMPlayBlock? best = null;
        var bestCharts = 0;
        foreach (var block in Split(plays))
        {
            var checks = Check(plays, block.StartIndex, block.EndIndex, type, window);
            if (checks.Charts == 0 || checks.OverWindowBeforeLast) continue;
            if (best != null && checks.Charts < bestCharts) continue;

            best = block;
            bestCharts = checks.Charts;
        }

        return best;
    }

    public static MoMRangeChecks Check(IReadOnlyList<MoMPlay> plays, int startIndex, int endIndex,
        ChartType type, TimeSpan window, TimeSpan alreadyUsed = default,
        IReadOnlySet<Guid>? alreadyHeld = null)
    {
        var (from, to) = Clamp(plays, startIndex, endIndex);
        var selected = Range(plays, from, to);
        var counted = selected.Where(p => Counts(p, type)).ToArray();

        var seen = new HashSet<Guid>();
        var fresh = counted.Where(p => seen.Add(p.ChartId) && alreadyHeld?.Contains(p.ChartId) != true)
            .ToArray();
        var songTime = alreadyUsed + Sum(fresh);
        var beforeLast = fresh.Length == 0 ? alreadyUsed : songTime - fresh[^1].Duration;
        var overBeforeLast = fresh.Length > 0 && beforeLast >= window;

        var span = selected.Count == 0
            ? TimeSpan.Zero
            : selected[^1].EndsAt - selected[0].PlayedAt;
        var spanOver = span > window && !overBeforeLast;

        var distinct = counted.Select(p => p.ChartId).Distinct().Count();
        var repeats = counted.Length - distinct;

        return new MoMRangeChecks(
            distinct,
            songTime,
            overBeforeLast,
            span,
            spanOver,
            spanOver ? LongestBreak(plays, from, to) : null,
            selected.Count(p => p.IsStageBroken),
            selected.Count(p => !p.IsStageBroken && p.Type != type),
            repeats);
    }

    public static MoMSessionWindow? FindSessionWindow(IReadOnlyList<MoMPlay> plays, TimeSpan window,
        TimeSpan maxRest)
    {
        MoMSessionWindow? best = null;
        foreach (var type in new[] { ChartType.Double, ChartType.Single })
        {
            var ofType = Enumerable.Range(0, plays.Count).Where(i => Counts(plays[i], type)).ToArray();
            for (var from = 0; from < ofType.Length; from++)
            {
                var opened = plays[ofType[from]].PlayedAt;
                var song = TimeSpan.Zero;
                for (var to = from; to < ofType.Length; to++)
                {
                    if (plays[ofType[to]].PlayedAt - opened > window) break;

                    song += plays[ofType[to]].Duration;
                    if (best != null && song <= best.SongTime) continue;

                    var rest = window - song;
                    best = new MoMSessionWindow(ofType[from], ofType[to], type, to - from + 1, song,
                        rest < TimeSpan.Zero ? TimeSpan.Zero : rest);
                }
            }
        }

        return best != null && best.Rest < maxRest ? best : null;
    }

    private static MoMBreak? LongestBreak(IReadOnlyList<MoMPlay> plays, int startIndex, int endIndex)
    {
        MoMBreak? longest = null;
        for (var i = startIndex + 1; i <= endIndex; i++)
        {
            var gap = GapBefore(plays, i);
            if (longest != null && gap <= longest.Length) continue;

            longest = new MoMBreak(gap, plays[i].ChartId, plays[i].PlayedAt);
        }

        return longest;
    }

    private static IReadOnlyList<MoMPlay> Range(IReadOnlyList<MoMPlay> plays, int from, int to) =>
        plays.Count == 0 ? Array.Empty<MoMPlay>() : plays.Skip(from).Take(to - from + 1).ToArray();

    private static (int From, int To) Clamp(IReadOnlyList<MoMPlay> plays, int startIndex, int endIndex)
    {
        if (plays.Count == 0) return (0, -1);

        var from = Math.Clamp(startIndex, 0, plays.Count - 1);
        return (from, Math.Clamp(endIndex, from, plays.Count - 1));
    }

    private static bool Counts(MoMPlay play, ChartType type) => !play.IsStageBroken && play.Type == type;

    private static TimeSpan Sum(IReadOnlyList<MoMPlay> plays) =>
        TimeSpan.FromTicks(plays.Sum(p => p.Duration.Ticks));
}
