using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Moq;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.TestHelpers;

public abstract class PeopleTestBase : FilterHandlerTestBase
{
    private static readonly Dictionary<MixEnum, int> Years = new() { [Prex3] = 2003, [NxAbsolute] = 2008, [Fiesta] = 2010, [Prime] = 2014, [Prime2] = 2016, [XX] = 2019, [Phoenix] = 2023, [Phoenix2] = 2026 };

    private readonly List<Chart> _charts = [];

    protected PeopleTestBase()
    {
        Charts.Setup(c => c.GetSongNames(It.IsAny<Name>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Name, Name>());
    }

    private protected Chart A(string song, string by, string? steps, params (MixEnum Mix, int Level)[] on)
    {
        return A(song, by, steps, ChartType.Single, on);
    }

    private protected Chart A(string song, string by, string? steps, ChartType type, params (MixEnum Mix, int Level)[] on)
    {
        var id = Guid.NewGuid();
        foreach (var (mix, level) in on)
        {
            var chart = new ChartBuilder().WithId(id).WithSongName(song).WithArtist(by).WithType(type).WithOriginalMix(on[0].Mix).WithMix(mix).WithLevel(level);
            if (steps != null) chart.WithStepArtist(steps);
            _charts.Add(chart.Build() with { AddedIn = FirstOf(mix), StepArtist = steps });
        }

        SeedCatalog(Catalogs.Of(Years.Keys.Select(FirstOf), [.. _charts]));
        return _charts[^1];
    }

    private protected void CameWithAnUpdate(Chart chart, DateOnly day)
    {
        for (var at = 0; at < _charts.Count; at++)
            if (_charts[at].Id == chart.Id) _charts[at] = _charts[at] with { AddedIn = new VersionStamp(_charts[at].Mix, "1.05.0", day, 15) };
        SeedCatalog(Catalogs.Of(Years.Keys.Select(FirstOf), [.. _charts]));
    }

    private protected void HasSkills(Chart chart, params string[] skills)
    {
        var metrics = (Metrics.Object.GetMetricsByChart(PiuCenterMetrics.Source).Result as Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>)!;
        metrics[chart.Id] = skills.Select(skill => new ChartSkillMetric(chart.Id, $"{PiuCenterMetrics.Top3Prefix}{skill}", 1, null)).ToArray();
    }

    private protected void HavePlayed(MixEnum mix, params (Chart Chart, int Players)[] counts)
    {
        Scores.Setup(s => s.GetChartScoreAggregates(mix, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> charts, CancellationToken _) =>
                counts.Where(count => charts.Contains(count.Chart.Id)).Select(count => new ChartScoreAggregate(count.Chart.Id, count.Players)).ToArray());
    }

    private static VersionStamp FirstOf(MixEnum mix)
    {
        return new VersionStamp(mix, "1.00.0", new DateOnly(Years[mix], 1, 1), 10);
    }
}
