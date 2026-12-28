using System.Globalization;

namespace ScoreTracker.Web.Components.SessionsPage;

internal static class SessionDays
{
    private static CultureInfo Reader => CultureInfo.CurrentUICulture;

    private static bool IsEnglish => Reader.TwoLetterISOLanguageName == "en";

    public static DateOnly DayOf(DateTimeOffset moment) => DateOnly.FromDateTime(moment.ToLocalTime().DateTime);

    public static string TimeOf(DateTimeOffset moment) => IsEnglish
        ? moment.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant()
        : moment.ToLocalTime().ToString("t", Reader);

    public static string Long(DateOnly day) => IsEnglish ? day.ToString("d MMMM", CultureInfo.InvariantCulture) : day.ToString("M", Reader);

    public static string Short(DateOnly day) => IsEnglish
        ? day.ToString("d MMM", CultureInfo.InvariantCulture)
        : day.ToString(Reader.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM").Replace("d 'de' MMM", Reader.TwoLetterISOLanguageName == "es" ? "d MMM" : "d 'de' MMM"), Reader);

    public static string WithItsWeekday(DateOnly day)
    {
        var weekday = day.ToString("ddd", IsEnglish ? CultureInfo.InvariantCulture : Reader);
        return Reader.TwoLetterISOLanguageName switch
        {
            "ja" => $"{Short(day)}({weekday})",
            "ko" => $"{Short(day)} ({weekday})",
            "es" or "pt" => $"{weekday}, {Short(day)}",
            _ => $"{weekday} {Short(day)}"
        };
    }

    public static bool SharesItsMonth(DateOnly first, DateOnly last) => IsEnglish && (first.Year, first.Month) == (last.Year, last.Month);
}
