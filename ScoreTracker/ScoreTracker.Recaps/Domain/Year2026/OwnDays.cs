using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record OwnDays(IReadOnlyList<DateOnly> Played, int All)
{
    private static readonly OwnDays None = new(Array.Empty<DateOnly>(), 0);
    private static readonly DateTimeOffset Phoenix2Opened = new(2026, 7, 9, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset TheEnd = RecapEditions.Year2026.Until.AddTicks(-1);

    public static OwnDays Of(RecapPlayer player)
    {
        if (player.Scores.Mixes.GetValueOrDefault(MixEnum.Phoenix2)?.DatedPlays
                .Where(play => play.At >= Phoenix2Opened).ToArray() is not { Length: > 0 } onPhoenix2)
            return None;

        var first = onPhoenix2[0].At;
        var onPhoenix = player.Scores.Mixes.GetValueOrDefault(MixEnum.Phoenix)?.DatedPlays
            .Where(play => play.At >= first) ?? Array.Empty<RecapPlay>();
        var plays = onPhoenix2.Concat(onPhoenix).OrderBy(play => play.At).ToArray();
        var sessions = PlayerOnMix.SessionsOf(plays);
        var clock = new OwnClock(sessions, player.Country);
        var last = player.Imports.Select(import => import < TheEnd ? import : TheEnd).Append(plays[^1].At).Max();
        return new OwnDays(sessions.Select(session => clock.DayOf(session[0].At)).Distinct().ToArray(),
            clock.DayOf(last).DayNumber - clock.DayOf(first).DayNumber + 1);
    }
}
