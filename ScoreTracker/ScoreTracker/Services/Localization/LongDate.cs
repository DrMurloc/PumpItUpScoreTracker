using System.Globalization;

namespace ScoreTracker.Web.Services.Localization;

public static class LongDate
{
    private const string English = "d MMMM yyyy";
    private const string Weekday = "dddd";

    public static string Of(DateOnly day)
    {
        return day.ToString(WithoutTheWeekday(CultureInfo.CurrentCulture));
    }

    public static string MonthOf(DateOnly day)
    {
        return day.ToString("Y");
    }

    private static string WithoutTheWeekday(CultureInfo culture)
    {
        if (culture.TwoLetterISOLanguageName == "en") return English;

        return culture.DateTimeFormat.GetAllDateTimePatterns('D')
            .FirstOrDefault(pattern => !pattern.Contains(Weekday)) ?? culture.DateTimeFormat.LongDatePattern;
    }
}
