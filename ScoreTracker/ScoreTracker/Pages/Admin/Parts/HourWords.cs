using ScoreTracker.Components;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class HourWords
{
    private const int ACalmTop = 8;
    private const int ADay = 24;
    private const int HoursToATick = 4;

    private static readonly TimeSpan LongForAPage = TimeSpan.FromSeconds(1.5);

    public static TrackHour InWords(DateTimeOffset hour, int at, int count, IEnumerable<string?> held) =>
        new($"{Eastern.ShortDay(hour)}, {Eastern.Hour(hour)} to {Eastern.Hour(hour.AddHours(1))}", [.. held.OfType<string>(), Eastern.Utc(hour)]) { Tick = TickOf(hour, at, count) };

    public static double TopOf(IEnumerable<SiteHourRecord> hours) => Math.Max(ACalmTop, hours.Select(hour => hour.Timeouts).DefaultIfEmpty().Max());

    public static AmountBar TimeoutsIn(SiteHourRecord hour, bool hasRoomForFigures)
    {
        var tone = hour.Timeouts >= TroubleRules.TooManyTimeouts ? Tone.Danger : hour.Timeouts >= TroubleRules.ManyTimeouts ? Tone.Caution : Tone.Plain;
        return new AmountBar(hour.Timeouts) { Tone = tone, Figure = tone != Tone.Plain && hasRoomForFigures ? $"{hour.Timeouts}" : null };
    }

    public static AmountBar? PagesIn(SiteHourRecord hour, bool hasRoomForFigures)
    {
        if (hour.Slowest is not { } slowest) return null;
        var tone = slowest >= TroubleRules.SlowForAPage ? Tone.Danger : slowest >= LongForAPage ? Tone.Caution : Tone.Plain;
        return new AmountBar(slowest.TotalSeconds) { Tone = tone, Figure = tone != Tone.Plain && hasRoomForFigures ? Length.OfAnAnswer(slowest) : null };
    }

    private static string? TickOf(DateTimeOffset hour, int at, int count)
    {
        var ofTheDay = Eastern.HourOfTheDay(hour);
        if (count > ADay) return ofTheDay == 0 && at / ADay % 2 == 0 ? Eastern.ShortDay(hour) : null;
        return ofTheDay % HoursToATick != 0 ? null : ofTheDay == 0 ? Eastern.ShortDay(hour) : Eastern.Hour(hour);
    }
}
