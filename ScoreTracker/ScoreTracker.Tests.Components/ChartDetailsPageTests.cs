using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartComments;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChartDetailsPageTests : ComponentTestBase
{
    public ChartDetailsPageTests()
    {
        Services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        Services.AddScoped<ChartUrlResolver>();
        ComponentFactories.AddStub<ChartVideoPlayer>();
        ComponentFactories.AddStub<ChartRecordPanel>();
        ComponentFactories.AddStub<ChartEvidenceSection>();
        ComponentFactories.AddStub<StepChartCommentPanelOfToday>();
        ComponentFactories.AddStub<ChartLeaderboardScopes>();
        ComponentFactories.AddStub<SimilarChartsStaticGrid>();
        ComponentFactories.AddStub<SimilarChartsShelf>();
        SetRendererInfo(new RendererInfo("Static", false));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
    }

    private IRenderedComponent<ChartDetails> Open(MixEnum mix, ChartType type, int level, LegacySlot? slot = null, MixEnum? inView = null)
    {
        var chart = new Chart(Guid.NewGuid(), mix,
            new Song("Pop The Track", SongType.Arcade, new Uri("https://example.invalid/x.png"),
                TimeSpan.FromMinutes(2), "J-Mi & Midi-D Ft. Hanna Stockzell", Bpm.From(160)),
            type, level, mix, null, 924, slot);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(inView ?? mix);
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        Mediator.Setup(m => m.Send(new GetChartsBySongQuery(mix, chart.Song.Name), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        Mediator.Setup(m => m.Send(new GetChartVerdictQuery(chart.Id, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartVerdictFacet[]
            {
                new HistoryVerdict(MixEnum.XX, new[] { new MixLevelRecord(MixEnum.XX, level), new MixLevelRecord(mix, level) }),
                new PopulationVerdict(147, 0.94)
            });
        Mediator.Setup(m => m.Send(new GetChartStepChartQuery(chart.Id, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStepChartRecord("test", DateTimeOffset.UnixEpoch, 10, true, default, 924, 924,
                Array.Empty<StepChartRowRecord>(), Array.Empty<StepChartHoldRecord>(), Array.Empty<decimal>(),
                Array.Empty<StepChartSegmentRecord>(), Array.Empty<StepChartRangeRecord>()));

        return RenderComponent<ChartDetails>(p => p
            .Add(c => c.MixSlug, ChartSlugs.MixSlug(mix))
            .Add(c => c.SongSlug, ChartSlugs.SlugifySong(chart.Song.Name))
            .Add(c => c.DifficultySlug, ChartSlugs.DifficultySlug(chart)));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, ChartType.Double, 20, null, "Pop The Track D20")]
    [InlineData(MixEnum.Phoenix, ChartType.CoOp, 3, null, "Pop The Track CoOp3")]
    [InlineData(MixEnum.Premiere2, ChartType.Single, 6, LegacySlot.Crazy, "Pop The Track Crazy 6")]
    [Trait("Verifies", "CPAGE-009")]
    public void TheHeadingNamesTheSongAndTheChartsDifficulty(MixEnum mix, ChartType type, int level, LegacySlot? slot,
        string heading)
    {
        var cut = Open(mix, type, level, slot);

        var title = Assert.Single(cut.FindAll("h1"));
        Assert.Equal(heading, title.TextContent);
        Assert.Equal("chart-hero-title", title.ClassName);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-007")]
    public void EverySectionHasASecondLevelHeadingInTheLookOfAFifthOne()
    {
        var cut = Open(MixEnum.Phoenix, ChartType.Double, 20);

        var headings = cut.FindAll(".chart-section-head :is(h1, h2, h3, h4, h5, h6)");
        Assert.Equal(new[]
            {
                ("H2", "Chart Stats"), ("H2", "Step chart"), ("H2", "History"), ("H2", "Leaderboard"), ("H2", "Charts like this")
            },
            headings.Select(h => (h.TagName, h.TextContent)));
        Assert.All(headings, h => Assert.Contains("mud-typography-h5", h.ClassList));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-006")]
    public void AChartTheMixInViewDoesNotHoldIsReadOnItsOwnMixInEverySection()
    {
        var cut = Open(MixEnum.XX, ChartType.Double, 20, inView: MixEnum.Phoenix2);

        Assert.Equal(new[] { "Chart Stats", "Step chart", "History", "Leaderboard", "Charts like this" },
            cut.FindAll(".chart-section-head h2").Select(h => h.TextContent));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<ChartRecordPanel>>().Instance.Parameters.Get(p => p.Mix));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<ChartEvidenceSection>>().Instance.Parameters.Get(p => p.Mix));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<ChartLeaderboardScopes>>().Instance.Parameters.Get(p => p.Mix));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<SimilarChartsShelf>>().Instance.Parameters.Get(p => p.Mix));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-010")]
    public void TheBpmTileReadsTheSongsBpm()
    {
        var cut = Open(MixEnum.Phoenix, ChartType.Double, 20);

        Assert.Equal("160", cut.Find(".chart-fact-value").TextContent);
    }
}
