using System.Globalization;

namespace ScoreTracker.Domain.Services;

public static class DailyStepLimboPolicy
{
    private static readonly DayOfWeek[] IsoWeekDays =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static DayOfWeek LimboDayOfWeek(int isoYear, int isoWeek)
    {
        unchecked
        {
            var h = (uint)(isoYear * 53 + isoWeek);
            h ^= h >> 16;
            h *= 0x7feb352d;
            h ^= h >> 15;
            h *= 0x846ca68b;
            h ^= h >> 16;
            return IsoWeekDays[h % 7];
        }
    }

    public static bool IsLimboDay(DateTimeOffset date)
    {
        return IsLimboDay(DateOnly.FromDateTime(date.Date));
    }

    public static bool IsLimboDay(DateOnly day)
    {
        return day.DayOfWeek == LimboDayOfWeek(ISOWeek.GetYear(day), ISOWeek.GetWeekOfYear(day));
    }
}
