using System.Globalization;

namespace ScoreTracker.Components;

internal static class Days
{
    private const string LongMonth = "MMMM";
    private const string Month = "MMM";
    private const string Weekday = "dddd";
    private const string InEnglish = "d MMM yyyy";
    private const string ShortInEnglish = "d MMM";

    private static CultureInfo Reader => CultureInfo.CurrentUICulture;

    private static bool IsEnglish => Reader.TwoLetterISOLanguageName == "en";

    public static string InWords(DateTime day)
    {
        if (IsEnglish) return day.ToString(InEnglish, CultureInfo.InvariantCulture);
        var pattern = Reader.DateTimeFormat.GetAllDateTimePatterns('d').FirstOrDefault(each => each.Contains(Month))
            ?? Reader.DateTimeFormat.GetAllDateTimePatterns('D').FirstOrDefault(each => !each.Contains(Weekday)) ?? InEnglish;
        return day.ToString(pattern, Reader);
    }

    public static string InWords(DateOnly day) => InWords(day.ToDateTime(TimeOnly.MinValue));

    public static string Short(DateOnly day) => IsEnglish ? day.ToString(ShortInEnglish, CultureInfo.InvariantCulture) : day.ToString(Reader.DateTimeFormat.MonthDayPattern.Replace(LongMonth, Month), Reader);

    public static string WithItsWeekday(DateOnly day) => IsEnglish ? day.ToString($"{Weekday}, {InEnglish}", CultureInfo.InvariantCulture)
        : day.ToString(Reader.DateTimeFormat.GetAllDateTimePatterns('D').FirstOrDefault(each => each.Contains(Weekday)) ?? $"{Weekday}, {InEnglish}", Reader);
}
