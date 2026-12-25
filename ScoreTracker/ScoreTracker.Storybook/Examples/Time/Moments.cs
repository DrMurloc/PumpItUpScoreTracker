namespace ScoreTracker.Storybook.Examples.Time;

public static class Moments
{
    private const int NewStep = 5;

    private static readonly TimeSpan OfTheSeason = TimeSpan.FromHours(-5);
    private static readonly string[] Quarters = ["Winter", "Spring", "Summer", "Fall"];

    public static readonly DateTimeOffset Played = new(2026, 8, 14, 21, 40, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset SeasonStarts = Day(7, 1);

    public static DateTimeOffset Now => DateTimeOffset.UtcNow;

    public static DateTimeOffset SeasonEnds
    {
        get
        {
            var today = Now.ToOffset(OfTheSeason);
            return new DateTimeOffset(today.Year, today.Month - (today.Month - 1) % 3, 1, 0, 0, 0, OfTheSeason).AddMonths(3).AddSeconds(-1);
        }
    }

    public static string Season
    {
        get
        {
            var today = Now.ToOffset(OfTheSeason);
            return $"{Quarters[(today.Month - 1) / 3]} {today.Year}";
        }
    }

    public static DateTimeOffset NextStep
    {
        get
        {
            var today = new DateTimeOffset(Now.Date, TimeSpan.Zero).AddHours(NewStep);
            return today > Now ? today : today.AddDays(1);
        }
    }

    public static DateTimeOffset Day(int month, int day, int year = 2026) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset In(double minutes) => Now.AddMinutes(minutes);
}
