namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Walls
{
    private readonly IReadOnlyDictionary<Guid, (Guid Person, DateTimeOffset At)[]> _firstFails;
    private readonly IReadOnlyDictionary<Guid, (Guid Person, DateTimeOffset At)[]> _firstPasses;

    public Walls(IReadOnlyCollection<(Guid Person, PlayerOnMix Player)> people)
    {
        _firstFails = InOrder(people, play => play.IsAFail);
        _firstPasses = InOrder(people, play => !play.IsBroken);
    }

    public bool HadPassed(Guid chartId, DateTimeOffset before, Guid leavingOut)
    {
        return Before(_firstPasses, chartId, before, leavingOut).Any();
    }

    public int HadFailed(Guid chartId, DateTimeOffset before, Guid leavingOut)
    {
        return Before(_firstFails, chartId, before, leavingOut).Count();
    }

    private static IEnumerable<Guid> Before(IReadOnlyDictionary<Guid, (Guid Person, DateTimeOffset At)[]> firsts,
        Guid chartId, DateTimeOffset moment, Guid leavingOut)
    {
        return (firsts.GetValueOrDefault(chartId) ?? Array.Empty<(Guid Person, DateTimeOffset At)>())
            .TakeWhile(first => first.At < moment).Select(first => first.Person).Where(person => person != leavingOut);
    }

    private static IReadOnlyDictionary<Guid, (Guid Person, DateTimeOffset At)[]> InOrder(
        IEnumerable<(Guid Person, PlayerOnMix Player)> people, Func<RecapPlay, bool> counts)
    {
        return people
            .SelectMany(person => person.Player.Plays.Where(counts).DistinctBy(play => play.Chart.Id)
                .Select(play => (person.Person, Play: play)))
            .GroupBy(first => first.Play.Chart.Id, first => (first.Person, first.Play.At))
            .ToDictionary(chart => chart.Key, chart => chart.OrderBy(first => first.At).ToArray());
    }
}
