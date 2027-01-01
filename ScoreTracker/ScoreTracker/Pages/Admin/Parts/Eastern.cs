using System.Globalization;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class Eastern
{
    private const int DaysWithAName = 7;

    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    public static string Clock(DateTimeOffset at) => Written(at, "h:mm tt");

    public static string Hour(DateTimeOffset at) => Written(at, "h tt");

    public static int HourOfTheDay(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, NewYork).Hour;

    public static string Weekday(DateTimeOffset at) => Written(at, "dddd");

    public static string ShortWeekday(DateTimeOffset at) => Written(at, "ddd");

    public static string ShortDay(DateTimeOffset at) => Written(at, "d MMM");

    public static string Day(DateTimeOffset at) => Written(at, "d MMMM");

    public static string Day(DateOnly day) => day.ToString("d MMMM", English);

    public static string ShortDay(DateOnly day) => day.ToString("d MMM", English);

    public static string Utc(DateTimeOffset at) => $"{at.UtcDateTime.ToString("HH:mm", English)} UTC";

    public static int DaysFrom(DateTimeOffset now, DateTimeOffset at) => DayOf(at).DayNumber - DayOf(now).DayNumber;

    public static string When(DateTimeOffset at, DateTimeOffset now)
    {
        return DaysFrom(now, at) switch
        {
            0 => Clock(at),
            -1 => $"yesterday, {Clock(at)}",
            < 0 and > -DaysWithAName => $"{Weekday(at)}, {Clock(at)}",
            _ => $"{ShortDay(at)}, {Clock(at)}"
        };
    }

    public static string FromHour(DateTimeOffset hour, DateTimeOffset now) => DaysFrom(now, hour) == 0 ? Hour(hour) : $"yesterday, {Hour(hour)}";

    public static string WhenInShort(DateTimeOffset at, DateTimeOffset now)
    {
        return DaysFrom(now, at) switch { 0 => Clock(at), < 0 and > -DaysWithAName => ShortWeekday(at), _ => ShortDay(at) };
    }

    public static string Soon(DateTimeOffset at, DateTimeOffset now)
    {
        var minutes = (int)Math.Round((at - now).TotalMinutes);
        return minutes < 60 ? $"in {Math.Max(1, minutes)} min" : OnItsDay(at, now) is { } day ? $"{day} at {Clock(at)}" : $"on {Day(at)}";
    }

    public static string? OnItsDay(DateTimeOffset at, DateTimeOffset now)
    {
        return DaysFrom(now, at) switch { 0 => "today", 1 => "tomorrow", > 0 and < DaysWithAName => Weekday(at), _ => null };
    }

    public static string AsAStart(this string words) => char.ToUpperInvariant(words[0]) + words[1..];

    public static string InASentence(this string words) => char.ToLowerInvariant(words[0]) + words[1..];

    private static DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, NewYork).DateTime);

    private static string Written(DateTimeOffset at, string format) => TimeZoneInfo.ConvertTime(at, NewYork).ToString(format, English);
}
