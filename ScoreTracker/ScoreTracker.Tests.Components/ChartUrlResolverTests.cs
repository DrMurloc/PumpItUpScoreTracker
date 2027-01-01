using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartUrlResolverTests
{
    private readonly Mock<IMediator> _mediator = new();

    private ChartUrlResolver BuildResolver()
    {
        return new ChartUrlResolver(_mediator.Object, new MemoryCache(new MemoryCacheOptions()));
    }

    private void SetupMix(MixEnum mix, params Chart[] charts)
    {
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
    }

    private void SetupEmptyCatalogs()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
    }

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    [Trait("Verifies", "CPAGE-003")]
    public async Task HistoricalTripleResolvesAgainstThatMixAndRedirectsToTheCurrentCanonical()
    {
        var chartId = Guid.NewGuid();
        SetupEmptyCatalogs();
        SetupMix(MixEnum.XX, ChartSlugsTests.BuildChart(chartId, mix: MixEnum.XX, level: 19));
        SetupMix(MixEnum.Phoenix, ChartSlugsTests.BuildChart(chartId, level: 20));

        var resolution = await BuildResolver().ResolveHistorical("xx", "baroque-virus-full-song", "d19",
            MixEnum.Phoenix, CancellationToken.None);

        Assert.NotNull(resolution);
        Assert.Equal(chartId, resolution!.ChartId);
        Assert.Equal("/Charts/phoenix/baroque-virus-full-song/d20", resolution.CanonicalPath);
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public async Task AGhostChartHasAnAddressLikeAnyOther()
    {
        var ghost = ChartSlugsTests.BuildChart(song: "Midnight Sonata", mix: MixEnum.Rise, level: 23,
            type: ChartType.Single) with { IsGhost = true };
        SetupEmptyCatalogs();
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Rise && q.IncludeGhosts),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { ghost });

        var resolution = await BuildResolver().ResolveHistorical(ChartSlugs.MixSlug(MixEnum.Rise),
            "midnight-sonata", "s23", MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(ghost.Id, resolution!.ChartId);
        Assert.Equal(MixEnum.Rise, resolution.Mix);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-003")]
    public async Task SlottedTriplesResolveTheirOwnChartAndDuplicateRowsResolveDeterministically()
    {
        var hard = ChartSlugsTests.BuildChart(mix: MixEnum.Nx, type: ChartType.Single, level: 6,
            slot: LegacySlot.Hard);
        var crazy = ChartSlugsTests.BuildChart(mix: MixEnum.Nx, type: ChartType.Single, level: 6,
            slot: LegacySlot.Crazy);
        var twinA = ChartSlugsTests.BuildChart(Guid.Parse("00000000-0000-0000-0000-000000000001"),
            song: "Twin", mix: MixEnum.Nx, type: ChartType.Single, level: 20);
        var twinB = ChartSlugsTests.BuildChart(Guid.Parse("00000000-0000-0000-0000-000000000002"),
            song: "Twin", mix: MixEnum.Nx, type: ChartType.Single, level: 20);
        SetupCatalogs(crazy, twinB with { OriginalMix = MixEnum.Nx }, hard, twinA, ChartSlugsTests.BuildChart(hard.Id, level: 8),
            ChartSlugsTests.BuildChart(crazy.Id, level: 12), ChartSlugsTests.BuildChart(twinA.Id, song: "Twin", level: 21));
        var resolver = BuildResolver();

        var nxSlug = ChartSlugs.MixSlug(MixEnum.Nx);
        var crazyHit = await resolver.ResolveHistorical(nxSlug, "baroque-virus-full-song", "crazy-6",
            MixEnum.Phoenix, CancellationToken.None);
        var twinHit = await resolver.ResolveHistorical(nxSlug, "twin", "s20",
            MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(crazy.Id, crazyHit!.ChartId);
        Assert.Equal(twinB.Id, twinHit!.ChartId);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    [Trait("Verifies", "CPAGE-003")]
    public async Task EveryLinkOfTheOddOnesIsAnAddressItsPageAnswersWithoutARedirect()
    {
        Chart[] charts =
        [
            On(MixEnum.Phoenix, 1, "Allegro Più Mosso", 19), On(MixEnum.Phoenix2, 1, "Allegro Più Mosso", 20), On(MixEnum.XX, 1, "Allegro Più Mosso", 18),
            On(MixEnum.Phoenix2, 2, "NEMONEMO", 21, MixEnum.Phoenix2),
            On(MixEnum.Prex3, 3, "Csikos Post", 9, MixEnum.Prex3, LegacySlot.Crazy), On(MixEnum.Infinity, 3, "Csikos Post", 9, MixEnum.Prex3),
            On(MixEnum.NxAbsolute, 4, "Adios", 6, MixEnum.NxAbsolute), On(MixEnum.Fiesta, 4, "Adios", 6, MixEnum.NxAbsolute), On(MixEnum.Fiesta, 5, "Adios", 6, MixEnum.Fiesta),
            On(MixEnum.Phoenix, 6, "Ladybug", 3), On(MixEnum.Infinity, 6, "Ladybug", 3), On(MixEnum.Infinity, 7, "Ladybug", 3, MixEnum.Infinity),
            On(MixEnum.Phoenix, 8, "Witch Doctor", 22), On(MixEnum.Nx, 8, "Witch Doctor", 22), On(MixEnum.Phoenix, 9, "Witch Doctor", 23), On(MixEnum.Nx, 9, "Witch Doctor", 22)
        ];
        charts = SetupCatalogs(charts);
        var resolver = BuildResolver();

        foreach (var chart in charts)
            Assert.Equal((chart.Id, chart.CanonicalPath()), await AnswerOf(resolver, chart.CanonicalPath()));
    }

    [Theory]
    [Trait("Verifies", "CPAGE-003")]
    [InlineData(MixEnum.Prime2, "PICK ME", 16)]
    [InlineData(MixEnum.Nx, "Witch Doctor", 22)]
    public async Task WhereAnAddressIsBothChartsOrNeithersTheLowerIdAnswers(MixEnum mix, string song, int level)
    {
        Chart[] twins = [On(mix, 2, song, level, MixEnum.Prime2), On(mix, 1, song, level, MixEnum.Prime2)];
        SetupCatalogs(mix == MixEnum.Prime2 ? twins : [.. twins, On(MixEnum.Phoenix, 1, song, 23), On(MixEnum.Phoenix, 2, song, 24)]);

        Assert.Equal(twins[1].Id, (await AnswerOf(BuildResolver(), twins[0].PathOnItsMix())).ChartId);
    }

    private Chart[] SetupCatalogs(params Chart[] charts)
    {
        var homed = ChartSlugsTests.WithTheirHomes(charts);
        SetupEmptyCatalogs();
        foreach (var onAMix in homed.GroupBy(chart => chart.Mix)) SetupMix(onAMix.Key, onAMix.ToArray());
        return homed;
    }

    private static Chart On(MixEnum mix, int id, string song, int level, MixEnum debut = MixEnum.XX, LegacySlot? slot = null)
    {
        return ChartSlugsTests.BuildChart(new Guid(id, 0, 0, new byte[8]), song, mix, level, ChartType.Single, slot) with { OriginalMix = debut };
    }

    private static async Task<(Guid ChartId, string Path)> AnswerOf(ChartUrlResolver resolver, string address)
    {
        var parts = address.Split('/');
        var answer = await resolver.ResolveHistorical(parts[2], parts[3], parts[4], MixEnum.Phoenix, CancellationToken.None);
        return (answer!.ChartId, answer.CanonicalPath);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-003")]
    public async Task UnknownMixSongOrDifficultyResolvesToNothing()
    {
        SetupEmptyCatalogs();
        SetupMix(MixEnum.Phoenix, ChartSlugsTests.BuildChart(level: 20));
        var resolver = BuildResolver();

        Assert.Null(await resolver.ResolveHistorical("not-a-mix", "baroque-virus-full-song", "d20",
            MixEnum.Phoenix, CancellationToken.None));
        Assert.Null(await resolver.ResolveHistorical("phoenix", "no-such-song", "d20",
            MixEnum.Phoenix, CancellationToken.None));
        Assert.Null(await resolver.ResolveHistorical("phoenix", "baroque-virus-full-song", "d15",
            MixEnum.Phoenix, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    public async Task ChartsAbsentFromTheDefaultMixFallBackToTheNewestMixCarryingThem()
    {
        var chartId = Guid.NewGuid();
        SetupEmptyCatalogs();
        SetupMix(MixEnum.XX, ChartSlugsTests.BuildChart(chartId, mix: MixEnum.XX, level: 19));

        var canonical = await BuildResolver()
            .CanonicalPathFor(chartId, MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal("/Charts/xx/baroque-virus-full-song/d19", canonical);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-003")]
    public async Task CatalogReadsAreCachedPerMix()
    {
        var chartId = Guid.NewGuid();
        SetupEmptyCatalogs();
        SetupMix(MixEnum.Phoenix, ChartSlugsTests.BuildChart(chartId, level: 20));
        var resolver = BuildResolver();

        await resolver.CanonicalPathFor(chartId, MixEnum.Phoenix, CancellationToken.None);
        await resolver.CanonicalPathFor(chartId, MixEnum.Phoenix, CancellationToken.None);

        _mediator.Verify(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
