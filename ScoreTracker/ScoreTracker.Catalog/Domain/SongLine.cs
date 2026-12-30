using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain;

internal static class SongLine
{
    private const int MostBars = 90;
    private const decimal SecondsABar = 1.75m;
    private const decimal LongSong = 180m;
    private const decimal SecondsABarOfALongSong = 3m;
    private const double LowestBar = .05;
    private const decimal NotableWindow = 1.5m;
    private const decimal NearlyHardWindow = 3m;

    public static SongLineRecord? Of(StepChartPayload steps, StepChartVerdict verdict)
    {
        var end = steps.Rows.Select(row => row.T).Concat(steps.Holds.Select(hold => hold.E)).DefaultIfEmpty().Max();
        if (end <= 0) return null;

        var bars = Math.Clamp((int)Math.Round(end / (end > LongSong ? SecondsABarOfALongSong : SecondsABar)), 1, MostBars);
        var seconds = end / bars;
        var stepsIn = new int[bars];
        foreach (var row in steps.Rows) stepsIn[Math.Clamp((int)(row.T / seconds), 0, bars - 1)]++;
        var most = Math.Max(1, stepsIn.Max());

        var peak = steps.Segments.Max(section => section.L);
        var spike = steps.Segments.FirstOrDefault(section => section.L != null && section.L == peak);
        var hardFrom = Math.Min(peak ?? 0, steps.Meter ?? peak ?? 0) - NotableWindow;

        return new SongLineRecord(
            stepsIn.Select((count, bar) => new SongLineBar(Math.Max(LowestBar, count / (double)most),
                DifficultyOf(steps.Segments.LastOrDefault(section => section.S <= (bar + .5m) * seconds)))).ToArray(),
            spike == null ? null : new HardestPart(spike.S, spike.E, spike.B is [var skill, ..] ? BadgeLabels.DisplayName(skill) : null),
            end, verdict.Visibility.HasMarkers(verdict.NoteCount));

        SectionDifficulty DifficultyOf(PayloadSegment? section)
        {
            if (section?.L is not { } level) return SectionDifficulty.None;
            if (section == spike) return SectionDifficulty.Hardest;
            if (level >= hardFrom) return SectionDifficulty.Hard;
            return level >= hardFrom - NearlyHardWindow ? SectionDifficulty.NearlyHard : SectionDifficulty.None;
        }
    }
}
