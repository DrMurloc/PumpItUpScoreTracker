namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record Move(double? From, double To)
{
    public double By => To - From ?? 0;
}

public sealed record WayStep(SkylineSession Session, double Before, double After)
{
    private const double AHair = 1e-6;

    public bool HasAdded => After > Before + AHair;
}

public sealed class WayUp(IReadOnlyList<SkylineSession> sessions, IReadOnlyList<Move?> moves)
{
    public Move? In(SkylineSession session) => moves[session.At];

    public IReadOnlyList<WayStep> To(SkylineSession last, SkylineSession? first = null) => sessions.Take(last.At + 1).Skip(first?.At ?? 0)
        .Where(session => moves[session.At] is { To: > 0 }).Select(session => new WayStep(session, moves[session.At]!.From ?? 0, moves[session.At]!.To)).ToArray();

    public static IReadOnlyList<WayStep> Of(IReadOnlyList<Pass> passes, IReadOnlyList<SkylineSession> sessions, SkylineSession last)
    {
        var (added, passed) = (passes.CountBy(pass => pass.Session).ToDictionary(), 0);
        return passes.Count == 0 ? [] : sessions.Take(last.At + 1).Skip(passes[0].Session).Select(session => new WayStep(session, passed, passed += added.GetValueOrDefault(session.At))).ToArray();
    }

    public SkylineSession? Passing(double line, SkylineSession last)
    {
        var there = sessions.Take(last.At + 1).FirstOrDefault(session => moves[session.At]?.To >= line);
        return there != null && !(moves[there.At]!.From >= line) ? there : null;
    }
}
