using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Crowd
{
    private const int PeopleNearby = 60;

    private readonly Lazy<IReadOnlyDictionary<Guid, OneOfTheCrowd>> _everybody;
    private readonly Lazy<SimilarRuns> _finishedRuns;
    private readonly Lazy<PumbilityHabit> _habit;
    private readonly Lazy<OtherPeoplesRuns> _hardFirstPasses;
    private readonly Lazy<KindsOfYear> _kinds;
    private readonly Lazy<OtherPeoplesRuns> _lostRuns;
    private readonly Lazy<MostPeople> _mostPeople;
    private readonly Lazy<IReadOnlyList<(OneOfTheCrowd Who, double Points)>> _onHardFirstPasses;
    private readonly Lazy<IReadOnlyDictionary<Guid, int>> _sessionsOnEachChart;
    private readonly Lazy<IReadOnlyDictionary<Name, double>> _songArtistShares;
    private readonly Lazy<IReadOnlyDictionary<Name, double>> _stepArtistShares;
    private readonly Lazy<FinishedTogether> _together;

    public Crowd(ChartsOfTheYear charts, IEnumerable<YearForOthers> people)
    {
        Charts = charts;
        People = people.OrderBy(person => person.Person).ToArray();
        Ranks = new BadgeRanks(MeasuredFor);
        _everybody = new(() => People.ToDictionary(person => person.Person, person => new OneOfTheCrowd(person, person.Person, this)));
        _hardFirstPasses = new(() => RunsOf(person => person.HardFirstPasses, HowTheyHit.MarksOf));
        _lostRuns = new(() => RunsOf(person => person.LostRuns, HowTheyHit.FightOf));
        _finishedRuns = new(() => new SimilarRuns(People.SelectMany(person => person.FinishedRuns.Select(run => (person.Person, run)))));
        _together = new(() => new FinishedTogether(People, charts.All));
        _onHardFirstPasses = new(() => _everybody.Value.Values.Select(who => (Who: who, Points: HowTheyHit.PointsAboveOthers(who)))
            .Where(person => person.Points != null).Select(person => (person.Who, person.Points!.Value)).ToArray());
        _sessionsOnEachChart = new(() => People.Where(person => person.HasFiftyPlays).SelectMany(person => person.Charts)
            .Where(chart => chart.Sessions > 0 && charts.All.ContainsKey(chart.ChartId))
            .AggregateBy(chart => chart.ChartId, 0, (sessions, chart) => sessions + chart.Sessions).ToDictionary());
        _songArtistShares = new(() => SharesOf(chart => charts.ArtistsOf(chart.Song)));
        _stepArtistShares = new(() => SharesOf(charts.StepArtistsOf));
        _mostPeople = new(() => new MostPeople(People.Where(person => person.IsOnPhoenix2).Select(person => person.Shares).ToArray()));
        _habit = new(() => new PumbilityHabit(People.Select(person => person.Pool)));
        _kinds = new(() => new KindsOfYear(People));
    }

    public ChartsOfTheYear Charts { get; }

    public IReadOnlyList<YearForOthers> People { get; }

    public BadgeRanks Ranks { get; init; }

    public OtherPeoplesRuns HardFirstPasses => _hardFirstPasses.Value;

    public OtherPeoplesRuns LostRuns => _lostRuns.Value;

    public SimilarRuns FinishedRuns => _finishedRuns.Value;

    public FinishedTogether Together => _together.Value;

    public MostPeople MostPeople => _mostPeople.Value;

    public PumbilityHabit PumbilityHabit => _habit.Value;

    public KindsOfYear Kinds => _kinds.Value;

    public void PutTogether()
    {
        foreach (var badge in Badges.All.Keys) Ranks.MeasuredFor(badge);
        _ = (FinishedRuns, MostPeople, PumbilityHabit, Kinds, _stepArtistShares.Value);
    }

    public double ShareOfSongsBy(Name artist)
    {
        return _songArtistShares.Value.GetValueOrDefault(artist);
    }

    public double ShareOfStepsBy(Name artist)
    {
        return _stepArtistShares.Value.GetValueOrDefault(artist);
    }

    public int? PeopleNearbyBelow(OneOfTheCrowd who)
    {
        if (HowTheyHit.PointsAboveOthers(who) is not { } points) return null;

        var nearby = _onHardFirstPasses.Value.Where(other => other.Who.Person != who.Person)
            .OrderBy(other => Math.Abs(other.Who.Year.Level - who.Year.Level)).ThenBy(other => other.Who.Person)
            .Take(PeopleNearby).ToArray();
        return nearby.Length < PeopleNearby ? null : nearby.Count(other => other.Points < points);
    }

    public MeasuredBadge? Measured(YearForOthers person, Badge2026 badge)
    {
        return Badges.All[badge].IsAmongOthers
            ? Badges.All[badge].Of(_everybody.Value[person.Person])
            : person.Badges.TryGetValue(badge, out var measured) ? measured : null;
    }

    private IEnumerable<(Guid Person, MeasuredBadge Measured)> MeasuredFor(Badge2026 badge)
    {
        return People.Where(person => person.IsOnPhoenix2).Select(person => (person.Person, Measured: Measured(person, badge)))
            .Where(person => person.Measured != null).Select(person => (person.Person, person.Measured!.Value));
    }

    private OtherPeoplesRuns RunsOf(Func<YearForOthers, JudgedRun[]> runsOf, Func<JudgedRun, double[]> numbersOf)
    {
        return new OtherPeoplesRuns(People.ToDictionary(person => person.Person, runsOf), numbersOf);
    }

    private IReadOnlyDictionary<Name, double> SharesOf(Func<Chart, IReadOnlyList<Name>> artistsOf)
    {
        var all = (double)_sessionsOnEachChart.Value.Values.Sum();
        return _sessionsOnEachChart.Value
            .SelectMany(chart => artistsOf(Charts.All[chart.Key]).Select(artist => (Artist: artist, Sessions: chart.Value)))
            .AggregateBy(chart => chart.Artist, 0, (sessions, chart) => sessions + chart.Sessions)
            .ToDictionary(artist => artist.Key, artist => artist.Value / all);
    }
}
