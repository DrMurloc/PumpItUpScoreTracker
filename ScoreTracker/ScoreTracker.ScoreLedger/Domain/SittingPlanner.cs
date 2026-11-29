namespace ScoreTracker.ScoreLedger.Domain;

internal sealed record OpenSitting(Guid Id, DateTimeOffset FirstPlayedAt, DateTimeOffset LastPlayedAt);

internal sealed record NewSitting(Guid Id, DateTimeOffset FirstPlayedAt);

internal sealed record SittingPlan(IReadOnlyList<Guid> SittingIds, IReadOnlyList<NewSitting> Opened);

internal static class SittingPlanner
{
    private sealed record Item(DateTimeOffset Start, DateTimeOffset End, OpenSitting? Sitting, int Play);

    public static SittingPlan Plan(IReadOnlyList<OpenSitting> open, IReadOnlyList<DateTimeOffset> playedAt,
        TimeSpan gap)
    {
        var sittingIds = new Guid[playedAt.Count];
        var opened = new List<NewSitting>();
        var timeline = open.Select(s => new Item(s.FirstPlayedAt, s.LastPlayedAt, s, -1))
            .Concat(playedAt.Select((time, index) => new Item(time, time, null, index)))
            .OrderBy(item => item.Start)
            .ThenBy(item => item.Play);

        var chain = new List<Item>();
        var chainEnd = DateTimeOffset.MinValue;
        foreach (var item in timeline)
        {
            if (chain.Count > 0 && item.Start - chainEnd > gap)
            {
                Assign(chain, sittingIds, opened);
                chain.Clear();
            }

            chain.Add(item);
            if (item.End > chainEnd) chainEnd = item.End;
        }

        if (chain.Count > 0) Assign(chain, sittingIds, opened);
        return new SittingPlan(sittingIds, opened);
    }

    private static void Assign(IReadOnlyList<Item> chain, Guid[] sittingIds, List<NewSitting> opened)
    {
        var plays = chain.Where(item => item.Sitting == null).ToArray();
        if (plays.Length == 0) return;
        var sittings = chain.Where(item => item.Sitting != null).Select(item => item.Sitting!).ToArray();

        if (sittings.Length == 0)
        {
            var sitting = new NewSitting(Guid.NewGuid(), plays.Min(play => play.Start));
            opened.Add(sitting);
            foreach (var play in plays) sittingIds[play.Play] = sitting.Id;
            return;
        }

        foreach (var play in plays)
            sittingIds[play.Play] = sittings.MinBy(sitting => Distance(play.Start, sitting))!.Id;
    }

    private static TimeSpan Distance(DateTimeOffset time, OpenSitting sitting)
    {
        if (time < sitting.FirstPlayedAt) return sitting.FirstPlayedAt - time;
        return time > sitting.LastPlayedAt ? time - sitting.LastPlayedAt : TimeSpan.Zero;
    }
}
