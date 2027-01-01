using System;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChartCatalogTests
{
    private static readonly Guid Slam = Guid.NewGuid();
    private static readonly Chart OnNxa = new ChartBuilder().WithId(Slam).WithMix(MixEnum.NxAbsolute).WithLevel(17);
    private static readonly Chart OnXx = new ChartBuilder().WithId(Slam).WithMix(MixEnum.XX).WithLevel(18);
    private static readonly Chart AnotherOnXx = new ChartBuilder().WithSongName("Another").WithMix(MixEnum.XX).WithLevel(5);

    [Fact]
    public void AChartIsFoundByItsIdWithEveryMixItWasOnAndASongWithItsCharts()
    {
        var (song, other) = (Guid.NewGuid(), Guid.NewGuid());
        var (slam, another) = (new ChartLineage(song, [OnNxa, OnXx]), new ChartLineage(other, [AnotherOnXx]));
        var catalog = new ChartCatalog([slam, another], []);

        Assert.Same(slam, catalog.Find(Slam));
        Assert.Null(catalog.Find(Guid.NewGuid()));
        Assert.Equal([OnXx, AnotherOnXx], catalog.In(MixEnum.XX).Values);
        Assert.Equal([OnNxa], catalog.In(MixEnum.NxAbsolute).Values);
        Assert.Equal([(song, slam), (other, another)], catalog.Songs.Select(each => (each.Id, each.Charts.Single())));
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public void AMixWithoutChartsIsEmptyAndOneNobodyKnowsIsRefused()
    {
        var catalog = Catalogs.Of(OnXx);

        Assert.Empty(catalog.In(MixEnum.Phoenix2));
        Assert.Empty(catalog.VersionsOf(MixEnum.Phoenix2));
        Assert.Throws<ArgumentOutOfRangeException>(() => catalog.In((MixEnum)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => catalog.VersionsOf((MixEnum)999));
    }

    [Fact]
    public void WhatIsLearnedMakesAnotherCatalogAndLeavesTheOneSomebodyHolds()
    {
        var before = Catalogs.Of(OnNxa, OnXx, AnotherOnXx);
        var learned = OnXx with { NoteCount = 712 };

        var after = before.With(learned);

        Assert.Equal([learned, AnotherOnXx], after.In(MixEnum.XX).Values);
        Assert.Equal([OnNxa, learned], after.Find(Slam)!.On);
        Assert.Equal([OnNxa, learned], after.Charts.Single(chart => chart.Id == Slam).On);
        Assert.Equal([OnNxa, learned, AnotherOnXx], after.Songs.SelectMany(song => song.Charts).SelectMany(chart => chart.On));
        Assert.Same(before.In(MixEnum.NxAbsolute), after.In(MixEnum.NxAbsolute));

        Assert.Equal([OnXx, AnotherOnXx], before.In(MixEnum.XX).Values);
        Assert.Equal([OnNxa, OnXx], before.Find(Slam)!.On);
    }
}
