using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Components.Rivals;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FolderPlaceTests : LanguageTestBase
{
    private static readonly Chart Conflict = new(Guid.NewGuid(), MixEnum.Phoenix2,
        new Song("Conflict", SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2), "Artist", null),
        ChartType.Single, 22, MixEnum.Phoenix2, null, null);

    private static readonly PlayerHighlightRecord FirstPass = new(Guid.NewGuid(), Guid.NewGuid(), "PLAYERTWENTY",
        new Uri("https://example.test/avatar.png"), IsPublic: true, MixEnum.Phoenix2,
        new DateTimeOffset(2026, 7, 12, 22, 0, 0, TimeSpan.Zero), SessionId: null,
        new[] { new SignificantWin(WinKind.FolderFirst, Conflict.Id, "Conflict", "S22", Rank: 1, Score: 950_000) });

    public FolderPlaceTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Conflict });
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { FirstPass });
        Services.AddScoped<ChartCatalogCache>();
        this.RenderInteractive();
    }

    [Theory]
    [InlineData("en-US", "🆕 1st · S22", "🆕 1st pass in this folder")]
    [InlineData("pt-BR", "🆕 1º · S22", "🆕 1º pass nesta pasta")]
    [InlineData("ko-KR", "🆕 1위 · S22", "🆕 이 폴더 1위 통과")]
    [InlineData("ja-JP", "🆕 1位 · S22", "🆕 このフォルダ 1位 通過")]
    [Trait("Verifies", "COMPWID-014")]
    public void AFirstPassInTheCommunitiesFeedReadsTheReadersWay(string language, string caption, string onHover)
    {
        In(language);
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "community-highlights", null, 0, "2x2",
            WidgetConfigJson.Write(new CommunityHighlightsConfig { Mix = MixEnum.Phoenix2, Communities = new[] { "Crew" } }), 1);

        AssertReads(RenderComponent<CommunityHighlightsWidget>(p => p
            .Add(w => w.Widget, widget)
            .Add(w => w.EffectiveMix, MixEnum.Phoenix2)), caption, onHover);
    }

    [Theory]
    [InlineData("en-US", "🆕 1st · S22", "🆕 1st pass in this folder")]
    [InlineData("pt-BR", "🆕 1º · S22", "🆕 1º pass nesta pasta")]
    [InlineData("ko-KR", "🆕 1위 · S22", "🆕 이 폴더 1위 통과")]
    [InlineData("ja-JP", "🆕 1位 · S22", "🆕 このフォルダ 1位 通過")]
    [Trait("Verifies", "RIVAL-018")]
    public void AFirstPassInTheRivalsFeedReadsTheReadersWay(string language, string caption, string onHover)
    {
        In(language);

        AssertReads(RenderComponent<RivalHighlightsFeed>(p => p
            .Add(f => f.Records, new[] { FirstPass })
            .Add(f => f.Charts, new Dictionary<Guid, Chart> { [Conflict.Id] = Conflict })), caption, onHover);
    }

    private static void AssertReads(IRenderedFragment feed, string caption, string onHover)
    {
        var win = feed.Find(".dash-ch-why");
        Assert.Equal(caption, win.TextContent.Trim());
        Assert.Equal(onHover, win.GetAttribute("title"));
    }
}
