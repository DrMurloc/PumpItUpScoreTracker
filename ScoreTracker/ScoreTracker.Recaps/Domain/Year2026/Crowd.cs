using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Crowd
{
    private const int PeopleNearby = 60;

    private readonly IReadOnlyDictionary<Name, double> _artistShares;
    private readonly IReadOnlyList<(Guid Person, double Level, double Points)> _onHardFirstPasses;

    public Crowd(Everybody everybody)
    {
        Charts = new ChartsOfTheYear(everybody);
        var people = everybody.Players
            .Where(player => !player.IsSecondAccount && player.Scores.Mixes.ContainsKey(MixEnum.Phoenix2))
            .Select(player => (player.Id, Phoenix2: player.Scores.Mixes[MixEnum.Phoenix2], Ratings: player.Ratings))
            .ToArray();

        HardFirstPasses = new OtherPeoplesRuns(people.SelectMany(person =>
            JudgedRuns.HardFirstPassesOf(person.Phoenix2).Select(run => (person.Id, run))), HowTheyHit.MarksOf);
        LostRuns = new OtherPeoplesRuns(people.SelectMany(person =>
            JudgedRuns.LostRunsOf(person.Phoenix2).Select(run => (person.Id, run))), HowTheyHit.FightOf);
        Together = new FinishedTogether(people.SelectMany(person =>
            person.Phoenix2.DatedPlays.Select(play => (person.Id, play))));
        _onHardFirstPasses = people.Select(person => (person.Id, Level: person.Ratings?.CompetitiveLevel ?? 0,
                Points: HowTheyHit.PointsAboveOthers(person.Phoenix2, person.Id, HardFirstPasses)))
            .Where(person => person.Points != null)
            .Select(person => (person.Id, person.Level, person.Points!.Value)).ToArray();

        var charts = people.Where(person => person.Phoenix2.Plays.Count >= PlayersYear.EnoughPlays)
            .SelectMany(person => WhatTheyPick.ChartsOfEachSession(person.Phoenix2)).ToArray();
        _artistShares = charts.SelectMany(chart => Charts.ArtistsOf(chart.Chart.Song))
            .GroupBy(artist => artist)
            .ToDictionary(artist => artist.Key, artist => artist.Count() / (double)charts.Length);
    }

    public ChartsOfTheYear Charts { get; }

    public OtherPeoplesRuns HardFirstPasses { get; }

    public OtherPeoplesRuns LostRuns { get; }

    public FinishedTogether Together { get; }

    public double ShareOf(Name artist)
    {
        return _artistShares.GetValueOrDefault(artist);
    }

    public int? PeopleNearbyBelow(Guid person, double level, double points)
    {
        var nearby = _onHardFirstPasses.Where(other => other.Person != person)
            .OrderBy(other => Math.Abs(other.Level - level)).ThenBy(other => other.Person)
            .Take(PeopleNearby).ToArray();
        return nearby.Length < PeopleNearby ? null : nearby.Count(other => other.Points < points);
    }
}
