namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record RungTaken(Rung Highest, int Below, SkylineSession Session, int Days)
{
    private const int MostRungs = 8;

    public bool IsStillWorkedOn { get; private init; }

    public static IReadOnlyList<RungTaken> UpTo(SkylineSession shown, Ladder ladder, Rung? workedOn = null)
    {
        var reached = ladder.Rungs.Select(rung => (Rung: rung, Session: ladder.Reaching(rung, shown))).Where(each => each.Session != null).Reverse().ToArray();
        if (reached.Length == 0) return [];

        var together = new List<(Rung Highest, int Below, SkylineSession Session)>();
        foreach (var (rung, session) in reached)
            if (together.Count > 0 && together[^1].Session == session) together[^1] = together[^1] with { Below = together[^1].Below + 1 };
            else together.Add((rung, 0, session!));

        var taken = together.Select((each, at) => new RungTaken(each.Highest, each.Below, each.Session, at + 1 < together.Count ? DaysBetween(together[at + 1].Session, each.Session) : 0)).ToList();
        if (workedOn != null) taken.Insert(0, new RungTaken(workedOn, 0, shown, DaysBetween(together[0].Session, shown)) { IsStillWorkedOn = true });
        return taken.Count > 1 ? taken.Take(MostRungs).ToArray() : [];
    }

    private static int DaysBetween(SkylineSession before, SkylineSession after) => Math.Max(0, after.DaysAfter(before));
}
