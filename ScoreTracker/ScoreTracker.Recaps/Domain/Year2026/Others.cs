using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Others
{
    private readonly Dictionary<MixEnum, BestPassesOfOthers> _bestPasses = new();
    private readonly IReadOnlyList<YearForOthers> _people;
    private readonly Lazy<IReadOnlyDictionary<Name, int>> _titles;
    private readonly PlayersYear _year;

    public Others(Everybody everybody, PlayersYear year)
    {
        (Everybody, _year) = (everybody, year);
        _people = everybody.Crowd.People.Where(person => person.Person != year.Person).ToArray();
        _titles = new(() => _people.Where(person => person.IsOnPhoenix2).SelectMany(person => person.Titles)
            .CountBy(title => title).ToDictionary());
    }

    public Everybody Everybody { get; }

    public IReadOnlyList<YearForOthers> UnderTheirFlag()
    {
        return _year.Player.Country is { } country ? _people.Where(person => person.Country == country).ToArray() : [];
    }

    public IEnumerable<(Guid Id, IReadOnlyList<YearForOthers> Others)> InTheirCommunities()
    {
        return Everybody.There.Communities.Where(community => community.Members.Contains(_year.Player.Id))
            .Select(community => (community.Id, Members: community.Members.ToHashSet()))
            .Select(community => (community.Id,
                (IReadOnlyList<YearForOthers>)_people.Where(person => community.Members.Contains(person.Person)).ToArray()));
    }

    public IEnumerable<(Guid Id, IReadOnlyList<YearForOthers> Others)> OnPhoenix2InTheirCommunities()
    {
        return InTheirCommunities().Select(community =>
            (community.Id, (IReadOnlyList<YearForOthers>)community.Others.Where(person => person.IsOnPhoenix2).ToArray()));
    }

    public BestPassesOfOthers BestPassesOn(PlayerOnMix player)
    {
        if (!_bestPasses.TryGetValue(player.Mix, out var bestPasses))
            _bestPasses[player.Mix] = bestPasses = new BestPassesOfOthers(player, Everybody.BestPassesOn(player.Mix, _year.Person));
        return bestPasses;
    }

    public (int Passed, int People) FirstTriesOn(Guid chartId)
    {
        var firstTries = _people.Select(person => person.On(chartId)?.IsPassedAtTheFirstTry).OfType<bool>().ToArray();
        return (firstTries.Count(isPass => isPass), firstTries.Length);
    }

    public bool HadPassed(Guid chartId, DateTimeOffset before)
    {
        return _people.Any(person => person.On(chartId)?.PassedAt < before);
    }

    public int HadFailed(Guid chartId, DateTimeOffset before)
    {
        return _people.Count(person => person.On(chartId)?.FailedAt < before);
    }

    public int? PassesAmongTheNearest(int count, RecapPlay run)
    {
        return Everybody.Crowd.FinishedRuns.PassesAmongTheNearest(count, FinishedRun.Of(run), _year.Person);
    }

    public bool HoldBoth(Badge2026 one, Badge2026 other)
    {
        return Everybody.Crowd.Ranks.IsAnybodyElseHolding(one, other, _year.Person);
    }

    public int Holding(Name title)
    {
        return _titles.Value.GetValueOrDefault(title);
    }

    public int WithATitle()
    {
        return _people.Count(person => person is { IsOnPhoenix2: true, Titles.Length: > 0 });
    }

    public IReadOnlyList<Guid> InFirstToo(Guid chartId)
    {
        return _year.Player.PlacesInTheWorld.FirstOrDefault(place => place.ChartId == chartId)?.WeeksInFirst is [.., var lastWeek]
            ? _people.Where(person => person.WeeksInFirst.Contains((chartId, lastWeek))).Select(person => person.Person).ToArray()
            : [];
    }
}
