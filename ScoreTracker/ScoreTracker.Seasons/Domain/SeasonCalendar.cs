using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Seasons.Domain;

internal static class SeasonCalendar
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    public static readonly SeasonId First = SeasonId.From(2026, 3);

    public static SeasonId QuarterAt(DateTimeOffset now)
    {
        var local = now.ToOffset(Offset);
        return SeasonId.From(local.Year, (local.Month - 1) / 3 + 1);
    }

    public static DateTimeOffset StartOf(SeasonId season)
    {
        return new DateTimeOffset(new DateTime(season.Year, (season.Quarter - 1) * 3 + 1, 1, 0, 0, 0), Offset);
    }

    public static DateTimeOffset EndOf(SeasonId season)
    {
        var month = season.Quarter * 3;
        return new DateTimeOffset(
            new DateTime(season.Year, month, DateTime.DaysInMonth(season.Year, month), 23, 59, 59), Offset);
    }

    public static SeasonId Next(SeasonId season)
    {
        return season.Quarter == 4 ? SeasonId.From(season.Year + 1, 1) : SeasonId.From(season.Year, season.Quarter + 1);
    }

    public static string NameOf(SeasonId season)
    {
        return $"{QuarterName(season.Quarter)} {season.Year}";
    }

    public static bool HasEnded(SeasonId season, DateTimeOffset now)
    {
        return now > EndOf(season);
    }

    private static string QuarterName(int quarter)
    {
        return quarter switch
        {
            1 => "Winter",
            2 => "Spring",
            3 => "Summer",
            4 => "Fall",
            _ => throw new ArgumentOutOfRangeException(nameof(quarter), quarter, "Quarters run 1..4")
        };
    }
}
