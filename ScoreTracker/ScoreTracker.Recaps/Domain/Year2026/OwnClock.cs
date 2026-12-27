using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class OwnClock
{
    private const double MinutesInADay = 24 * 60;
    private const double PlaysInQuietHours = .02 + 1e-9;
    private const double FurthestAheadWithoutACountry = 13.5;

    private static readonly TimeSpan ADayStarts = TimeSpan.FromHours(6);

    private readonly TimeSpan _aheadOfUtc;

    public OwnClock(IReadOnlyList<IReadOnlyList<RecapPlay>> sessions, Name? country)
    {
        var ahead = (ADayStarts.TotalHours - MiddleOfTheQuietHours(sessions) / 60 + 24) % 24;
        if (country is { } name && CountryClocks.HoursAheadOfUtc.TryGetValue(name, out var there))
            ahead += 24 * Math.Round((there - ahead) / 24);
        else if (ahead > FurthestAheadWithoutACountry)
            ahead -= 24;
        _aheadOfUtc = TimeSpan.FromHours(ahead);
    }

    public DateOnly DayOf(DateTimeOffset at)
    {
        return DateOnly.FromDateTime(at.UtcDateTime + _aheadOfUtc - ADayStarts);
    }

    public IReadOnlyList<DateOnly> DaysOf(IEnumerable<RecapPlay> plays)
    {
        return plays.Select(play => DayOf(play.At)).Distinct().Order().ToArray();
    }

    private static double MiddleOfTheQuietHours(IReadOnlyList<IReadOnlyList<RecapPlay>> sessions)
    {
        var plays = sessions.SelectMany(session => session.Select(play =>
                (Minute: (double)(play.At.UtcDateTime.Hour * 60 + play.At.UtcDateTime.Minute),
                    Weight: 1.0 / session.Count / sessions.Count)))
            .OrderBy(play => play.Minute).ToArray();
        var twice = plays.Concat(plays.Select(play => (Minute: play.Minute + MinutesInADay, play.Weight))).ToArray();
        var before = new double[twice.Length + 1];
        for (var i = 0; i < twice.Length; i++) before[i + 1] = before[i] + twice[i].Weight;

        var longest = -1.0;
        var middle = 0.0;
        var until = 0;
        for (var from = 0; from < plays.Length; from++)
        {
            until = Math.Max(until, from + 1);
            while (until + 1 < from + plays.Length && before[until + 1] - before[from + 1] <= PlaysInQuietHours) until++;

            var length = twice[until].Minute - twice[from].Minute;
            if (length <= longest) continue;
            longest = length;
            middle = (twice[from].Minute + length / 2) % MinutesInADay;
        }

        return middle;
    }
}
