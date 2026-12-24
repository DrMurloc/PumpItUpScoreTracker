using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record OwnDays(IReadOnlyList<DateOnly> Played, int All)
{
    private static readonly OwnDays None = new(Array.Empty<DateOnly>(), 0);
    private static readonly DateTimeOffset Phoenix2Opened = new(2026, 7, 9, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly PhoenixCountsForAFlagSince = new(2026, 7, 1);
    private static readonly DateTimeOffset TheEnd = RecapEditions.Year2026.Until.AddTicks(-1);

    public static OwnDays Of(RecapPlayer player)
    {
        if (PlaysOnPhoenix2(player).ToArray() is not { Length: > 0 } onPhoenix2) return None;

        var sessions = SessionsOnBothSince(onPhoenix2, player);
        var clock = new OwnClock(sessions, player.Country);
        var last = player.Imports.Select(import => import < TheEnd ? import : TheEnd).Append(sessions[^1][^1].At).Max();
        return new OwnDays(sessions.Select(session => clock.DayOf(session[0].At)).Distinct().ToArray(),
            clock.DayOf(last).DayNumber - clock.DayOf(onPhoenix2[0].At).DayNumber + 1);
    }

    public static RecapPlay? FirstPlayOnPhoenix2(RecapPlayer player)
    {
        return PlaysOnPhoenix2(player).FirstOrDefault();
    }

    public static IReadOnlySet<DateOnly> WithAPlayOnPhoenix2(RecapPlayer player)
    {
        if (PlaysOnPhoenix2(player).ToArray() is not { Length: > 0 } plays) return new HashSet<DateOnly>();

        var clock = new OwnClock(SessionsOnBothSince(plays, player), player.Country);
        return plays.Select(play => clock.DayOf(play.At)).ToHashSet();
    }

    public static IReadOnlySet<DateOnly> WithAPlayForTheFlag(RecapPlayer player)
    {
        var onPhoenix2 = PlaysOnPhoenix2(player).ToArray();
        var onPhoenix = DatedPlaysOf(player, MixEnum.Phoenix);
        var clock = new OwnClock(onPhoenix2.Length > 0
            ? SessionsOnBothSince(onPhoenix2, player)
            : PlayerOnMix.SessionsOf(onPhoenix), player.Country);
        return onPhoenix.Select(play => clock.DayOf(play.At)).Where(day => day >= PhoenixCountsForAFlagSince)
            .Concat(onPhoenix2.Select(play => clock.DayOf(play.At))).ToHashSet();
    }

    private static IEnumerable<RecapPlay> PlaysOnPhoenix2(RecapPlayer player)
    {
        return DatedPlaysOf(player, MixEnum.Phoenix2).Where(play => play.At >= Phoenix2Opened);
    }

    private static IReadOnlyList<RecapPlay> DatedPlaysOf(RecapPlayer player, MixEnum mix)
    {
        return player.Scores.Mixes.GetValueOrDefault(mix)?.DatedPlays ?? Array.Empty<RecapPlay>();
    }

    private static IReadOnlyList<IReadOnlyList<RecapPlay>> SessionsOnBothSince(IReadOnlyList<RecapPlay> onPhoenix2,
        RecapPlayer player)
    {
        return PlayerOnMix.SessionsOf(onPhoenix2
            .Concat(DatedPlaysOf(player, MixEnum.Phoenix).Where(play => play.At >= onPhoenix2[0].At))
            .OrderBy(play => play.At));
    }
}
