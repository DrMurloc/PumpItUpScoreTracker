using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;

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

    public IReadOnlyList<RecapPlayer> Players => _players;

    public WhatThereWas WhatThereWas()
    {
        var charts = _charts.Concat(_players.SelectMany(player => player.Scores.Mixes.Values)
                .SelectMany(mix => mix.Plays.Select(play => play.Chart)
                    .Concat(mix.PassedCharts.Values.Select(passed => passed.Chart))))
            .DistinctBy(chart => chart.Id).ToDictionary(chart => chart.Id);
        return new WhatThereWas(RecapEditions.Year2026,
            RecapEditions.Year2026.Mixes.ToDictionary(mix => mix, _ => (IReadOnlyDictionary<Guid, Chart>)charts),
            _communities, _popularity, _hardmodeCharts, _weeklyCharts, _brackets);
    }

    public Everybody Build(IReadOnlyDictionary<Guid, RecapSummary>? recaps = null, DateTimeOffset? now = null)
    {
        var there = WhatThereWas();
        var charts = new ChartsOfTheYear(there);
        var maker = new RecapMaker(NullLogger<RecapMaker>.Instance);
        return new Everybody(there, charts, _players.Select(player => (player.Id, Part: maker.PartOf(player, charts)))
                .Where(player => player.Part != null).ToDictionary(player => player.Id, player => player.Part!),
            _players.Where(player => player.IsSecondAccount).ToDictionary(player => player.Id, player => player.SecondAccountOf!.Value),
            now ?? AMadeUpYear.InDecember) { Recaps = recaps ?? new Dictionary<Guid, RecapSummary>() };
    }
}
