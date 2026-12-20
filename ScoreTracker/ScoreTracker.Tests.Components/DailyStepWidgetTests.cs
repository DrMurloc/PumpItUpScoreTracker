using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class DailyStepWidgetTests : ComponentTestBase
{
    private readonly Guid _me = Guid.NewGuid();

    private readonly Chart _chart = new(Guid.NewGuid(), MixEnum.Phoenix,
        new Song("District 1", SongType.Arcade, new Uri("https://piu.test/art.png"),
            TimeSpan.FromMinutes(2), "Bang", Bpm.From(160, 160)),
        ChartType.Single, 20, MixEnum.Phoenix, null, 900);

    public DailyStepWidgetTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));

        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalSubject>());
        Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(_chart.Id, DateTimeOffset.MinValue, false, DateTimeOffset.MaxValue));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { _chart });

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id =>
                new User(id, Name.From("P" + id.ToString("N")[..6]), true, null,
                    new Uri("https://piu.test/avatar.png"), null)).ToArray());
        Services.AddSingleton(users.Object);
        Services.AddScoped<ChartCatalogCache>();
        Services.AddScoped<CommunityGlowReader>();
        this.RenderInteractive();
    }

    private DailyStepEntry Entry(Guid userId, int score, PhoenixPlate plate = PhoenixPlate.SuperbGame) =>
        new(userId, _chart.Id, score, plate, false, 20.0, ChallengeEntrySource.Official);

    private IRenderedComponent<DailyStepWidget> Render(params DailyStepEntry[] entries)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepEntriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "daily-step", null, 0, "1x1",
            WidgetConfigJson.Write(new DailyStepConfig()), 1);
        return base.Render(builder =>
        {
            builder.OpenComponent<DailyStepWidget>(0);
            builder.AddAttribute(1, nameof(DailyStepWidget.Widget), widget);
            builder.AddAttribute(2, nameof(DailyStepWidget.EffectiveMix), MixEnum.Phoenix);
            builder.CloseComponent();
        }).FindComponent<DailyStepWidget>();
    }

    [Fact]
    [Trait("Verifies", "COMPWID-009")]
    public void ATieForFirstReadsFirstTwiceInTheTopColor()
    {
        var cut = Render(
            Entry(Guid.NewGuid(), 1_000_000, PhoenixPlate.PerfectGame),
            Entry(_me, 1_000_000, PhoenixPlate.PerfectGame),
            Entry(Guid.NewGuid(), 990_000));

        cut.WaitForAssertion(() =>
        {
            var places = cut.FindAll(".dash-top3-place");
            Assert.Equal(new[] { "1", "1", "3" }, places.Select(p => p.TextContent.Trim()).ToArray());
            Assert.Contains("--rarity-prism", places[0].GetAttribute("style"));
            Assert.Contains("--rarity-prism", places[1].GetAttribute("style"));
            Assert.Equal("#1", cut.Find(".dash-mine-rank").TextContent.Trim());
        });
    }

    private IRenderedFragment RenderWithDialogs(MixEnum? configuredMix, MixEnum effectiveMix)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepEntriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DailyStepEntry>());
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "daily-step", null, 0, "1x1",
            WidgetConfigJson.Write(new DailyStepConfig { Mix = configuredMix }), 1);
        return base.Render(builder =>
        {
            builder.OpenComponent<MudBlazor.MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<DailyStepWidget>(1);
            builder.AddAttribute(2, nameof(DailyStepWidget.Widget), widget);
            builder.AddAttribute(3, nameof(DailyStepWidget.EffectiveMix), effectiveMix);
            builder.CloseComponent();
        });
    }

    private Chart GivenTodaysChart(MixEnum mix, string song)
    {
        var chart = new Chart(Guid.NewGuid(), mix,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)),
            ChartType.Single, 20, mix, null, 900);
        Mediator.Setup(m => m.Send(It.Is<GetDailyStepQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(chart.Id, DateTimeOffset.MinValue, false, DateTimeOffset.MaxValue));
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        return chart;
    }

    [Fact]
    [Trait("Verifies", "COMPWID-002")]
    public void APinnedRiseArcadeDailyStepOnAPhoenix2PageShowsRiseArcadesChart()
    {
        GivenTodaysChart(MixEnum.RiseArcade, "Conflict");

        var cut = RenderWithDialogs(MixEnum.RiseArcade, MixEnum.Phoenix2);

        cut.WaitForAssertion(() => Assert.Contains("Conflict", cut.Markup));
    }

    [Fact]
    [Trait("Verifies", "DAILY-007")]
    public async Task AClearedPlateOnRiseRecordsAPassWithNoPlate()
    {
        GivenTodaysChart(MixEnum.Rise, "Rise Song");
        var cut = RenderWithDialogs(MixEnum.Rise, MixEnum.Phoenix);
        cut.WaitForAssertion(() => Assert.Contains("Rise Song", cut.Markup));

        await cut.Find("button[title='Record']").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindComponents<MudBlazor.MudSelect<string>>()));
        Assert.Equal("NM", cut.FindComponent<MudBlazor.MudSelect<string>>().Instance.Value);
        await cut.InvokeAsync(() =>
            cut.FindComponent<MudBlazor.MudNumericField<int?>>().Instance.ValueChanged.InvokeAsync(912_000));
        await cut.InvokeAsync(() =>
            cut.FindComponent<MudBlazor.MudSelect<string>>().Instance.ValueChanged.InvokeAsync(null));
        await cut.FindAll("button").First(b => b.TextContent.Trim() == "Submit").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(It.Is<RecordDailyStepScoreCommand>(c =>
            c.Mix == MixEnum.Rise && c.Score == (PhoenixScore)912_000 && c.Plate == null && !c.IsBroken),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "COMPWID-009")]
    public void ASoleEntrantIsFirstInTheTopColor()
    {
        var cut = Render(Entry(_me, 950_000));

        cut.WaitForAssertion(() =>
        {
            var first = cut.FindAll(".dash-top3-place")[0];
            Assert.Equal("1", first.TextContent.Trim());
            Assert.Contains("--rarity-prism", first.GetAttribute("style"));
        });
    }
}
