namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class FirstTries(IEnumerable<(Guid Person, PlayerOnMix Player)> people)
{
    private readonly ILookup<Guid, (Guid Person, bool IsAPass)> _onAChart = people
        .SelectMany(person => Of(person.Player).Select(first => (person.Person, First: first)))
        .ToLookup(first => first.First.Chart.Id, first => (first.Person, !first.First.IsBroken));

    public static IEnumerable<RecapPlay> Of(PlayerOnMix player)
    {
        return player.Plays.DistinctBy(play => play.Chart.Id)
            .Where(first => first.HasJudgments && first.Chart.IsASingleOrDouble());
    }

    public (int Passed, int People) On(Guid chartId, Guid leavingOut)
    {
        var (passed, people) = (0, 0);
        foreach (var first in _onAChart[chartId].Where(first => first.Person != leavingOut))
        {
            people++;
            if (first.IsAPass) passed++;
        }

        return (passed, people);
    }
}
