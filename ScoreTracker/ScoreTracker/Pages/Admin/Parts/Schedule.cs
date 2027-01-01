namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed record Schedule
{
    private const string Any = "*";
    private const string Every = "*/";

    private readonly string _minute;
    private readonly string _hour;
    private readonly string _day;
    private readonly string _weekday;

    private Schedule(string minute, string hour, string day, string weekday) => (_minute, _hour, _day, _weekday) = (minute, hour, day, weekday);

    public bool KeepsOneLineADay => _minute.StartsWith(Every, StringComparison.Ordinal);

    public bool HasItsHour => !KeepsOneLineADay && _hour.All(char.IsDigit);

    public static Schedule Of(string cron)
    {
        return cron.Split(' ') is [var minute, var hour, var day, Any, var weekday]
            ? new Schedule(minute, hour, day, weekday)
            : throw new ArgumentException($"{cron} names a month, which no job does.", nameof(cron));
    }

    public DateTimeOffset NextAfter(DateTimeOffset moment)
    {
        var at = moment.ToUniversalTime();
        at = new DateTimeOffset(at.Year, at.Month, at.Day, at.Hour, at.Minute, 0, TimeSpan.Zero).AddMinutes(1);
        while (!Is(_day, at.Day) || !Is(_weekday, (int)at.DayOfWeek) || !Is(_hour, at.Hour) || !Is(_minute, at.Minute)) at = at.AddMinutes(1);
        return at;
    }

    public string InWords(DateTimeOffset now)
    {
        if (KeepsOneLineADay) return $"Every {_minute[Every.Length..]} minutes";
        if (_hour == Any) return "Every hour";
        if (_hour.StartsWith(Every, StringComparison.Ordinal)) return $"Every {_hour[Every.Length..]} hours";
        var next = NextAfter(now);
        return _day != Any ? "Once a month" : _weekday != Any ? $"{Eastern.Weekday(next)}s at {Eastern.Clock(next)}" : $"Every day at {Eastern.Clock(next)}";
    }

    private static bool Is(string field, int value)
    {
        return field == Any || (field.StartsWith(Every, StringComparison.Ordinal) ? value % int.Parse(field[Every.Length..]) == 0 : int.Parse(field) == value);
    }
}
