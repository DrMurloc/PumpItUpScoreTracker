using Bunit;
using Bunit.TestDoubles;
using MassTransit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Components.Challenges;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChallengeDialogHostTests : ComponentTestBase
{
    private const string PiugameLine = "Importing with your PIUGAME login records scores automatically";

    private readonly Guid _me = Guid.NewGuid();

    public ChallengeDialogHostTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalSubject>());
        Mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartEntriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentEntry>());

        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddSingleton(Mock.Of<IFileUploadClient>());
        Services.AddSingleton(Mock.Of<IBus>());
        Services.AddSingleton<ILogger<ChallengeDialogHost>>(NullLogger<ChallengeDialogHost>.Instance);
        Services.AddScoped<ChartCatalogCache>();
        Services.AddScoped<CommunityGlowReader>();
        this.RenderInteractive();
    }

    private Chart GivenChart(MixEnum mix, ChartType type, int level)
    {
        var chart = new Chart(Guid.NewGuid(), mix,
            new Song("Conflict", SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)),
            type, level, mix, null, 900);
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        return chart;
    }

    private async Task<IRenderedFragment> OpenRecord(MixEnum mix, Chart chart, bool isDaily)
    {
        var cut = Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ChallengeDialogHost>(1);
            builder.AddComponentParameter(2, nameof(ChallengeDialogHost.Mix), mix);
            builder.CloseComponent();
        });
        var host = cut.FindComponent<ChallengeDialogHost>();
        await cut.InvokeAsync(() => host.Instance.OpenRecord(chart.Id.ToString(), isDaily));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindComponents<MudNumericField<int?>>()));
        return cut;
    }

    private static async Task EnterScore(IRenderedFragment cut, int score)
    {
        await cut.InvokeAsync(() =>
            cut.FindComponent<MudNumericField<int?>>().Instance.ValueChanged.InvokeAsync(score));
    }

    private static async Task Submit(IRenderedFragment cut)
    {
        await cut.FindAll("button").First(b => b.TextContent.Trim() == "Submit").ClickAsync(new MouseEventArgs());
    }

    [Fact]
    public async Task OnRiseThePlateListIsBrokenThenTheMarksWithNoMissPickedAndNoPiugameLine()
    {
        var chart = GivenChart(MixEnum.Rise, ChartType.HalfDouble, 21);

        var cut = await OpenRecord(MixEnum.Rise, chart, isDaily: false);

        Assert.Equal(new[] { "Broken", "NM", "FC", "PG" },
            cut.FindComponents<MudSelectItem<string>>().Select(i => i.Instance.Value!).ToArray());
        Assert.Equal("NM", cut.FindComponent<MudSelect<string>>().Instance.Value);
        Assert.DoesNotContain(PiugameLine, cut.Markup);
    }

    [Theory]
    [InlineData(false, "challengeBoard.register")]
    [InlineData(true, "weeklyCharts.register")]
    public void OnTheOpenBoardItAnswersTheNewPagesScriptAlone(bool onTheOpenBoard, string script)
    {
        RenderComponent<ChallengeDialogHost>(p => p.Add(host => host.Mix, MixEnum.Phoenix2).Add(host => host.OnTheOpenBoard, onTheOpenBoard));

        Assert.Equal(new[] { script }, JSInterop.Invocations.Select(call => call.Identifier).Where(name => name.EndsWith(".register", StringComparison.Ordinal)));
        Mediator.Verify(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()), onTheOpenBoard ? Times.Never() : Times.AtLeastOnce());
    }

    [Fact]
    public async Task OnRiseAClearedPlateRecordsAPassWithNoPlate()
    {
        var chart = GivenChart(MixEnum.Rise, ChartType.HalfDouble, 21);
        var cut = await OpenRecord(MixEnum.Rise, chart, isDaily: false);

        await EnterScore(cut, 905_000);
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<string>>().Instance.ValueChanged.InvokeAsync(null));
        await Submit(cut);

        Mediator.Verify(m => m.Send(It.Is<RegisterWeeklyChartScoreCommand>(c =>
            c.Mix == MixEnum.Rise && c.Source == ChallengeEntrySource.Manual && c.Entry.ChartId == chart.Id
            && c.Entry.Score == (PhoenixScore)905_000 && c.Entry.Plate == null && !c.Entry.IsBroken),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OnPhoenix2AnEmptyPlateRecordsABrokenRunWithRoughGame()
    {
        var chart = GivenChart(MixEnum.Phoenix2, ChartType.Double, 24);
        var cut = await OpenRecord(MixEnum.Phoenix2, chart, isDaily: false);
        Assert.Contains(PiugameLine, cut.Markup);

        await EnterScore(cut, 912_345);
        await cut.InvokeAsync(() =>
            cut.FindComponent<MudSelect<PhoenixPlate?>>().Instance.ValueChanged.InvokeAsync(null));
        await Submit(cut);

        Mediator.Verify(m => m.Send(It.Is<RegisterWeeklyChartScoreCommand>(c =>
            c.Mix == MixEnum.Phoenix2 && c.Entry.Score == (PhoenixScore)912_345 && c.Entry.IsBroken
            && c.Entry.Plate == PhoenixPlate.RoughGame),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task TheFullMonthlyBoardOnRiseOffersRisesTabsAndItsHalfDoubleTabReadsTheHalfDoubles()
    {
        GivenChart(MixEnum.Rise, ChartType.HalfDouble, 21);
        Mediator.Setup(m => m.Send(It.IsAny<GetMonthlyLeaderboardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MonthlyLeaderboardView(Array.Empty<MonthlyLeaderboardRow>(), 1, 4, null, null));
        var cut = Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ChallengeDialogHost>(1);
            builder.AddComponentParameter(2, nameof(ChallengeDialogHost.Mix), MixEnum.Rise);
            builder.CloseComponent();
        });
        var host = cut.FindComponent<ChallengeDialogHost>();

        await cut.InvokeAsync(() => host.Instance.OpenMonthly("Combined"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".challenge-monthly-dialog .challenge-seg-btn")));

        var tabs = cut.FindAll(".challenge-monthly-dialog .challenge-seg-btn");
        Assert.Equal(new[] { "Combined", "Singles", "H. DOUBLE" }, tabs.Select(t => t.TextContent.Trim()).ToArray());
        await tabs.Single(t => t.TextContent.Trim() == "H. DOUBLE").ClickAsync(new MouseEventArgs());
        Mediator.Verify(m => m.Send(It.Is<GetMonthlyLeaderboardQuery>(q =>
                q.Mix == MixEnum.Rise && q.Type == ChartType.HalfDouble), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-007")]
    public async Task TheDailyRecordOnRiseOpensABrokenEntryOnBrokenAndRecordsItWithNoPlate()
    {
        var chart = GivenChart(MixEnum.Rise, ChartType.Single, 20);
        var mine = new DailyStepEntry(_me, chart.Id, 870_000, null, true, 20.0, ChallengeEntrySource.Manual);
        Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoardView(
                new DailyStepBoard(chart.Id, DateTimeOffset.MinValue, false, DateTimeOffset.MaxValue),
                new[] { new DailyStepBoardRow(1, null, mine) }, new DailyStepBoardRow(1, null, mine)));
        var cut = await OpenRecord(MixEnum.Rise, chart, isDaily: true);

        Assert.Equal("Broken", cut.FindComponent<MudSelect<string>>().Instance.Value);
        await EnterScore(cut, 880_000);
        await Submit(cut);

        Mediator.Verify(m => m.Send(It.Is<RecordDailyStepScoreCommand>(c =>
            c.Mix == MixEnum.Rise && c.Score == (PhoenixScore)880_000 && c.IsBroken && c.Plate == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChartDetailsGoesThroughTheWeekAndAPageThatShowsYourBestIsReadAgainOnceTheyAreClosed(bool isTheOpenBoard)
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var chart = GivenChart(MixEnum.Phoenix2, ChartType.Single, 21);
        var other = chart with { Id = Guid.NewGuid(), Song = chart.Song with { Name = "Halcyon" } };
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync([chart, other]);
        var host = RenderComponent<ChallengeDialogHost>(p => p.Add(h => h.Mix, MixEnum.Phoenix2).Add(h => h.OnTheOpenBoard, isTheOpenBoard).Add(h => h.Week, [other.Id, chart.Id]));
        await host.InvokeAsync(() => host.Instance.OpenChart(chart.Id.ToString()));
        Assert.Equal(["Halcyon", "Conflict"], host.Handed());

        await host.SaveInDetailsAsync(other, 991_204);
        Assert.Empty(Services.GetRequiredService<FakeNavigationManager>().History);
        await host.CloseDetailsAsync();

        Assert.Equal(isTheOpenBoard, Services.GetRequiredService<FakeNavigationManager>().History.Any(way => way.Options.ForceLoad));
    }
}
