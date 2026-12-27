using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal static class SecondAccounts
{
    private const int SharedPlaysOfOneCard = 10;

    public static IReadOnlyDictionary<Guid, Guid> Among(IReadOnlyCollection<YearForOthers> everybody,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        var plays = everybody.ToDictionary(person => person.Person, person => person.Plays);
        return new FinishedTogether(everybody, charts).AtTheVerySameMoment()
            .Where(pair => AreTheSame(pair.One.Finish, pair.Other.Finish))
            .CountBy(pair => (One: pair.One.Person, Other: pair.Other.Person))
            .Where(pair => pair.Value >= SharedPlaysOfOneCard)
            .Select(pair => plays[pair.Key.One] <= plays[pair.Key.Other]
                ? (Second: pair.Key.One, First: pair.Key.Other)
                : (Second: pair.Key.Other, First: pair.Key.One))
            .GroupBy(pair => pair.Second, pair => pair.First)
            .ToDictionary(second => second.Key, second => second.MaxBy(first => plays[first]));
    }

    private static bool AreTheSame(Finish one, Finish other)
    {
        return !one.IsAPerfectGame && !other.IsAPerfectGame && one.ChartId == other.ChartId && one.Score == other.Score
               && (one.Perfects == other.Perfects || (one.Score != null && (one.Perfects == null || other.Perfects == null)));
    }
}
