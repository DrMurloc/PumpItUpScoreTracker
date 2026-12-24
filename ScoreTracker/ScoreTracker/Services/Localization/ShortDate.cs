using System.Globalization;

namespace ScoreTracker.Web.Services.Localization;

public static class ShortDate
{
    private const string DayThenMonth = "d MMM";

    public static string Of(DateOnly day)
    {
        return day.ToString(PatternOf(CultureInfo.CurrentCulture));
    }

    private static string PatternOf(CultureInfo culture)
    {
        return culture.TwoLetterISOLanguageName is "ja" or "ko" ? culture.DateTimeFormat.MonthDayPattern : DayThenMonth;
    }
}
