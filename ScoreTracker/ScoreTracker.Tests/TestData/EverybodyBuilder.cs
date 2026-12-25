using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Tests.TestData;

internal sealed class EverybodyBuilder
{
    private readonly Dictionary<Guid, decimal> _brackets = new();
    private readonly List<Chart> _charts = new();
    private readonly List<PlayerMadeCommunity> _communities = new();
    private readonly HashSet<Guid> _hardmodeCharts = new();
    private readonly List<RecapPlayer> _players = new();
    private readonly Dictionary<Guid, double> _popularity = new();
    private readonly HashSet<WeeklyBoardChart> _weeklyCharts = new();

    public EverybodyBuilder With(params RecapPlayer[] players) { _players.AddRange(players); return this; }

    public EverybodyBuilder WithCharts(params Chart[] charts) { _charts.AddRange(charts); return this; }

    public EverybodyBuilder WithHardmodeCharts(IEnumerable<Chart> charts)
    {
        _hardmodeCharts.UnionWith(charts.Select(chart => chart.Id));
        return this;
    }

    public EverybodyBuilder WithTheMostPlayedFirst(IEnumerable<Chart> charts)
    {
        foreach (var chart in charts)
        {
            _charts.Add(chart);
            _popularity[chart.Id] = _popularity.Count + 1;
        }

        return this;
    }

    public EverybodyBuilder WithAWeeklyChart(DateOnly week, Chart chart)
    {
        _weeklyCharts.Add(new WeeklyBoardChart(week, chart.Id));
        return this;
    }

    public EverybodyBuilder WithBrackets(Chart chart, decimal share)
    {
        _charts.Add(chart);
        _brackets[chart.Id] = share;
        return this;
    }

    public EverybodyBuilder WithACommunityOf(params RecapPlayer[] members)
    {
        return WithACommunity(Guid.NewGuid(), members);
    }

    public EverybodyBuilder WithACommunity(Guid id, params RecapPlayer[] members)
    {
        _communities.Add(new PlayerMadeCommunity(id, members.Select(member => member.Id).ToArray()));
        return this;
    }

    public Everybody Build()
    {
        var charts = _charts.Concat(_players.SelectMany(player => player.Scores.Mixes.Values)
                .SelectMany(mix => mix.Plays.Select(play => play.Chart)
                    .Concat(mix.PassedCharts.Values.Select(passed => passed.Chart))))
            .DistinctBy(chart => chart.Id).ToDictionary(chart => chart.Id);
        var mixes = RecapEditions.Year2026.Mixes;
        return new Everybody(RecapEditions.Year2026, _players,
            mixes.ToDictionary(mix => mix, _ => (IReadOnlyDictionary<Guid, Chart>)charts),
            mixes.ToDictionary(mix => mix, mix => new BestPasses(_players
                .Where(player => !player.IsSecondAccount && player.Scores.Mixes.ContainsKey(mix))
                .Select(player => (player.Id, player.Scores.Mixes[mix])))),
            _communities, _popularity, _hardmodeCharts, _weeklyCharts, _brackets);
    }
}
