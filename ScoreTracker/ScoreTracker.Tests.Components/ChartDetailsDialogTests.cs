using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Moq;
using MudBlazor;
using MudBlazor.Services;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Web.Configuration;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services.Theming;
using ScoreTracker.Web;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartDetailsDialogTests : TestContext
{
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IAdminNotificationClient> _notifications = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();

    public ChartDetailsDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices(o => o.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_notifications.Object);
        Services.AddSingleton(_currentUser.Object);
        Services.AddSingleton(_uiSettings.Object);
        _uiSettings.Setup(s => s.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string?)null);
        _currentUser.Setup(u => u.IsLoggedIn).Returns(false);
        Services.AddScoped<ScoreColorPreferences>();
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        Services.AddScoped<ChartScoringLevels>();
        Services.AddHardmodeStub();
        _mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
        _mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Services.AddSingleton(Mock.Of<IUserReader>());
        Services.AddSingleton<IFeatureToggleReader>(new FakeFeatureToggles());
        Services.AddScoped<FeatureGate>();
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<UserPhoenixScore>());
        _mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.ScoreLedger.Contracts.Queries.GetLimboChartsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<Guid>)new HashSet<Guid>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartSimilarityRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartVerdictFacet>());
        var localizer = new Mock<IStringLocalizer<App>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        localizer.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));
        Services.AddSingleton(localizer.Object);
        CommentsLoad();
        this.RenderInteractive();
    }

    private Chart SetupChart(string? videoUrl)
    {
        var chart = ChartSlugsTests.BuildChart(song: "Anchor");
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<ChartVideoInformation>)(videoUrl == null
                ? Array.Empty<ChartVideoInformation>()
                : new[] { new ChartVideoInformation(chart.Id, new Uri(videoUrl), Name.From("Some Channel")) }));
        return chart;
    }

    private IRenderedFragment RenderDialog(Chart chart, ChartDetailsDialog.DetailsTab? initialTab = null,
        EventCallback<Guid>? onToDo = null)
    {
        return Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ChartDetailsDialog>(1);
            builder.AddAttribute(2, nameof(ChartDetailsDialog.Chart), chart);
            builder.AddAttribute(3, nameof(ChartDetailsDialog.Visible), true);
            builder.AddAttribute(4, nameof(ChartDetailsDialog.InitialTab), initialTab);
            if (onToDo != null) builder.AddAttribute(5, nameof(ChartDetailsDialog.OnToDo), onToDo.Value);
            builder.CloseComponent();
        });
    }

    [Fact]
    [Trait("Verifies", "DETAILS-003")]
    [Trait("Verifies", "VIDEO-004")]
    public void AChartWithAVideoLeadsWithIt()
    {
        var cut = RenderDialog(SetupChart("https://www.youtube.com/embed/abc"));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("iframe.chart-details-video")));
    }

    [Fact]
    public void MoreInfoLeadsToTheChartsPage()
    {
        var chart = SetupChart(null);

        var cut = RenderDialog(chart);

        cut.WaitForAssertion(() => Assert.Equal(ChartSlugs.CanonicalPath(chart), cut.FindAll("a").Single(link => link.TextContent.Trim() == "More info").GetAttribute("href")));
        Assert.EndsWith("/anchor/", ChartSlugs.CanonicalPath(chart)[..(ChartSlugs.CanonicalPath(chart).LastIndexOf('/') + 1)]);
    }

    private Chart SetupPairedChart(bool partnerInMix)
    {
        var chart = ChartSlugsTests.BuildChart(song: "Uh-Heung",
            type: SharedKernel.Enums.ChartType.Single, level: 22);
        var partner = ChartSlugsTests.BuildChart(song: "Uh-Heung",
            type: SharedKernel.Enums.ChartType.Single, level: 17);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<ChartVideoInformation>)new[]
            {
                new ChartVideoInformation(chart.Id, new Uri("https://www.youtube.com/embed/abc"),
                    Name.From("NEVSISTER"), VideoSide.Right, partner.Id)
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Chart>)(partnerInMix ? new[] { partner } : Array.Empty<Chart>()));
        return chart;
    }

    [Fact]
    [Trait("Verifies", "VIDEO-006")]
    public void ASharedVideoCaptionsTheSidesWithTheViewedChartEmphasized()
    {
        var cut = RenderDialog(SetupPairedChart(partnerInMix: true));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".video-side-caption")));
        Assert.Contains("S22", cut.Find(".video-side-on").TextContent);
        Assert.Contains("S17", cut.Find(".video-side-caption").TextContent);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-006")]
    public void ASoloVideoShowsNoSideCaption()
    {
        var cut = RenderDialog(SetupChart("https://www.youtube.com/embed/abc"));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("iframe.chart-details-video")));
        Assert.Empty(cut.FindAll(".video-side-caption"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-006")]
    public void APartnerAbsentFromTheSelectedMixCaptionsTheViewedHalfAlone()
    {
        var cut = RenderDialog(SetupPairedChart(partnerInMix: false));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".video-side-caption")));
        Assert.Contains("S22", cut.Find(".video-side-on").TextContent);
        Assert.DoesNotContain("S17", cut.Find(".video-side-caption").TextContent);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-002")]
    [Trait("Verifies", "VIDEO-006")]
    public void ReopeningTheSameChartUnderAnotherMixReloadsThePartner()
    {
        var chart = SetupPairedChart(partnerInMix: true);
        var partnerMixes = new List<MixEnum>();
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback((IRequest<IEnumerable<Chart>> q, CancellationToken _) =>
                partnerMixes.Add(((GetChartsQuery)q).Mix))
            .ReturnsAsync(Array.Empty<Chart>());
        var cut = RenderDialog(chart);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".video-side-caption")));
        var dialog = cut.FindComponent<ChartDetailsDialog>();

        dialog.SetParametersAndRender(p => p.Add(c => c.Visible, false));
        dialog.SetParametersAndRender(p => p
            .Add(c => c.Visible, true)
            .Add(c => c.Mix, MixEnum.Phoenix2));

        cut.WaitForAssertion(() => Assert.Contains(MixEnum.Phoenix2, partnerMixes));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-004")]
    public void AChartWithNoVideoRendersTheRestOfTheDialog()
    {
        var cut = RenderDialog(SetupChart(null), ChartDetailsDialog.DetailsTab.Stats);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-details-rows")));
        Assert.Empty(cut.FindAll("iframe.chart-details-video"));
    }

    [Fact]
    public void TheToDoBookmarkIsAbsentWhereNoHostHandlesIt()
    {
        SignIn();
        var cut = RenderDialog(SetupChart(null));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-details-title")));
        Assert.Empty(cut.FindAll("[aria-label='To Do']"));
    }

    [Fact]
    public void TheToDoBookmarkAppearsWhereAHostHandlesIt()
    {
        SignIn();
        var cut = RenderDialog(SetupChart(null), onToDo: EventCallback.Factory.Create<Guid>(this, _ => { }));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[aria-label='To Do']")));
    }

    private void SignIn()
    {
        _currentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(u => u.User)
            .Returns(new User(Guid.NewGuid(), "Me", true, null, new Uri("https://piu.test/me.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-015")]
    public async Task ThePopoverLinesBoardDoesNotOutliveTheOpening()
    {
        SignIn();
        var chart = SetupChart(null);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        var standing = new PeerStanding(120, 93, 5, 0, 4,
            new[] { new PeerStandingSource(PeerSourceKind.CompetitiveLevel, null, null, false, false, 120, 93, 5, 0) },
            null);
        var cut = Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<MudPopoverProvider>(1);
            builder.CloseComponent();
            builder.OpenComponent<ChartDetailsDialog>(2);
            builder.AddAttribute(3, nameof(ChartDetailsDialog.Chart), chart);
            builder.AddAttribute(4, nameof(ChartDetailsDialog.Visible), true);
            builder.AddAttribute(5, nameof(ChartDetailsDialog.Score),
                new RecordedPhoenixScore(chart.Id, PhoenixScore.From(972_000), null, false, DateTimeOffset.UnixEpoch));
            builder.AddAttribute(6, nameof(ChartDetailsDialog.Standing), standing);
            builder.CloseComponent();
        });
        cut.WaitForAssertion(() => Assert.Contains("cld-chip-on", cut.Find("[data-testid='cld-scope-World']").ClassName));

        await cut.Find("[data-testid='peer-score']").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid='peer-pop-source']")));
        await cut.Find("[data-testid='peer-pop-source']").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() =>
            Assert.Contains("cld-chip-on", cut.Find("[data-testid='cld-scope-CompetitivePeers']").ClassName));

        var dialog = cut.FindComponent<ChartDetailsDialog>();
        dialog.SetParametersAndRender(p => p.Add(c => c.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(c => c.Visible, true));

        cut.WaitForAssertion(() => Assert.Contains("cld-chip-on", cut.Find("[data-testid='cld-scope-World']").ClassName));
    }

    [Fact]
    public void TheSharedBoardRendersInsideTheDialogAndIsTheDefaultTab()
    {
        var cut = RenderDialog(SetupChart(null));

        cut.WaitForAssertion(() =>
        {
            Assert.NotEmpty(cut.FindAll("[data-testid='cld-scope-World']"));
            Assert.Equal("true",
                cut.Find("[data-testid='cdt-tab-Leaderboard']").GetAttribute("aria-selected"));
        });
    }

    [Fact]
    public void AnUnselectedTabFetchesNothing()
    {
        RenderDialog(SetupChart(null));

        _mediator.Verify(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void InitialTabDecidesWhereTheDialogOpens()
    {
        var cut = RenderDialog(SetupChart(null), ChartDetailsDialog.DetailsTab.Stats);

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("true", cut.Find("[data-testid='cdt-tab-Stats']").GetAttribute("aria-selected"));
            _mediator.Verify(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()),
                Times.Once);
        });
    }

    [Fact]
    public void SignedOutThereIsNoScoreHistoryTab()
    {
        var cut = RenderDialog(SetupChart(null));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid='cdt-tab-Stats']")));
        Assert.Empty(cut.FindAll("[data-testid='cdt-tab-History']"));
    }

    [Fact]
    public void AVisitorWhoHasNotSignedInIsOfferedCommentsAsTheFirstTab()
    {
        var cut = RenderDialog(SetupChart(null));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid='cdt-tab-Leaderboard']")));
        Assert.Equal("cdt-tab-Comments", cut.FindAll("[role=tab]")[0].GetAttribute("data-testid"));
    }

    [Fact]
    public void AClosedDialogAsksForNoBoard()
    {
        var chart = SetupChart(null);

        Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ChartDetailsDialog>(1);
            builder.AddAttribute(2, nameof(ChartDetailsDialog.Chart), chart);
            builder.AddAttribute(3, nameof(ChartDetailsDialog.Visible), false);
            builder.CloseComponent();
        });

        _mediator.Verify(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void TappingASimilarChartSwapsTheDialogAndLeavesACrumbBack()
    {
        var anchor = SetupChart(null);
        var neighbour = ChartSlugsTests.BuildChart(song: "TRICKL4SH 220");
        _mediator.Setup(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartSimilarityRecord(neighbour.Id, 0.81, 0.8, 0.8, Array.Empty<ChartSharedBadgeRecord>())
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { neighbour });

        var cut = RenderDialog(anchor, ChartDetailsDialog.DetailsTab.Stats);

        cut.WaitForAssertion(() => cut.Find("[data-testid='chart-similar-tile']").Click());

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(neighbour.Song.Name.ToString(), cut.Find(".chart-details-title").TextContent);
            Assert.Contains(anchor.Song.Name.ToString(), cut.Find(".chart-details-crumb").TextContent);
        });
    }

    [Fact]
    public void AChartWithNoSimilarityEdgesSaysSoRatherThanShowingAnEmptyGrid()
    {
        var cut = RenderDialog(SetupChart(null), ChartDetailsDialog.DetailsTab.Stats);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-similar-empty")));
        Assert.Empty(cut.FindAll("[data-testid='chart-similar-tile']"));
    }

    private void SetupStepChart(StepChartVisibility visibility = StepChartVisibility.Full)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartStepChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStepChartRecord("82626", DateTimeOffset.UnixEpoch, 5, true,
                visibility, 100, 99,
                Array.Empty<StepChartRowRecord>(), Array.Empty<StepChartHoldRecord>(),
                Array.Empty<decimal>(), Array.Empty<StepChartSegmentRecord>(),
                Array.Empty<StepChartRangeRecord>()));
    }

    [Fact]
    [Trait("Verifies", "STEPS-001")]
    public void StepsTabAppearsOnlyWhenATimelineIsBanked()
    {
        SetupStepChart();
        var cut = RenderDialog(SetupChart(null));

        var tab = cut.Find("[data-testid=cdt-tab-Steps]");
        Assert.Equal("Steps", tab.TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    public void AChartWithoutStepsOpensOnScoresAndTheNextOneWithThemOnStepsAgain()
    {
        RememberedTab(ChartDetailsDialog.DetailsTab.Steps);
        SetupStepChart();
        var cut = RenderDialog(SetupChart(null));
        Assert.Equal("Steps", PickedTab(cut));

        NoStepChart();
        Show(cut, SetupChart(null));
        Assert.Equal("Leaderboard", PickedTab(cut));

        SetupStepChart();
        Show(cut, SetupChart(null));
        Assert.Equal("Steps", PickedTab(cut));
    }

    private void RememberedTab(ChartDetailsDialog.DetailsTab tab)
    {
        _uiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(tab.ToString());
    }

    private void NoStepChart()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartStepChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChartStepChartRecord?)null);
    }

    private static void Show(IRenderedFragment cut, Chart chart)
    {
        var dialog = cut.FindComponent<ChartDetailsDialog>();
        dialog.SetParametersAndRender(p => p.Add(c => c.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(c => c.Chart, chart).Add(c => c.Visible, true));
    }

    private static string PickedTab(IRenderedFragment cut)
    {
        var picked = Assert.Single(cut.FindAll("[role=tab][aria-selected=true]")).GetAttribute("data-testid")!;
        Assert.Single(cut.FindAll(".chart-details-panel:not(.chart-details-panel-hidden)"));
        return picked["cdt-tab-".Length..];
    }

    [Fact]
    [Trait("Verifies", "STEPS-001")]
    public void NoTimelineMeansNoStepsTab()
    {
        var cut = RenderDialog(SetupChart(null));

        Assert.Empty(cut.FindAll("[data-testid=cdt-tab-Steps]"));
    }

    [Fact]
    public async Task ActivatingStepsMountsTheCompactShell()
    {
        SetupStepChart(StepChartVisibility.StepsOnly);
        var cut = RenderDialog(SetupChart(null));

        await cut.Find("[data-testid=cdt-tab-Steps]").ClickAsync(new MouseEventArgs());

        var shell = cut.Find("[data-stepchart]");
        Assert.Equal("1", shell.GetAttribute("data-compact"));
        Assert.Equal("StepsOnly", shell.GetAttribute("data-visibility"));
        Assert.Single(cut.FindAll(".stepchart-minicol"));
    }

    private void CommentsLoad(params CommentRecord[] anchored)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetCommentConsentQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentConsentRecord(false, false));
        _mediator.Setup(m => m.Send(It.IsAny<GetChartCommentMarksQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(anchored);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartCommentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentPageRecord(anchored, anchored.Length, false));
    }

    private static CommentRecord Anchored(decimal second)
    {
        return new CommentRecord(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Name.From("JUNO"), Name.From("KR"),
            null, new[] { CommentSpan.OfText("This quad is a bracket.") }, 6, false, false, false,
            DateTimeOffset.UtcNow, null, null, Array.Empty<CommentRecord>(), null, second);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-008")]
    public async Task TheStepsTabHostsTheCommentPanel()
    {
        SetupStepChart();
        var cut = RenderDialog(SetupChart(null));

        await cut.Find("[data-testid=cdt-tab-Steps]").ClickAsync(new MouseEventArgs());

        Assert.Single(cut.FindAll("[data-testid=sc-panel]"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    [Trait("Verifies", "STEPCMT-015")]
    public async Task OpenThreadFromTheStripLandsOnTheCommentsTabFocused()
    {
        var comment = Anchored(33.45m);
        CommentsLoad(comment);
        SetupStepChart();
        var cut = RenderDialog(SetupChart(null));
        await cut.Find("[data-testid=cdt-tab-Steps]").ClickAsync(new MouseEventArgs());

        await cut.Find("[data-testid=sc-thread]").ClickAsync(new MouseEventArgs());

        Assert.Equal("true", cut.Find("[data-testid=cdt-tab-Comments]").GetAttribute("aria-selected"));
        Assert.Single(cut.FindAll($"#comment-{comment.Id}.cmt-focused"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public async Task AStripHandoffDoesNotOutliveTheOpening()
    {
        var comment = Anchored(33.45m);
        CommentsLoad(comment);
        SetupStepChart();
        var cut = RenderDialog(SetupChart(null));
        await cut.Find("[data-testid=cdt-tab-Steps]").ClickAsync(new MouseEventArgs());
        await cut.Find("[data-testid=sc-thread]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.TakeRoots == 500),
            It.IsAny<CancellationToken>()), Times.Once));

        var dialog = cut.FindComponent<ChartDetailsDialog>();
        dialog.SetParametersAndRender(p => p.Add(c => c.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(c => c.Visible, true));
        await cut.Find("[data-testid=cdt-tab-Comments]").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.TakeRoots < 500),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce));
        _mediator.Verify(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.TakeRoots == 500), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Empty(cut.FindAll(".cmt-focused"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public async Task ATimeChipInTheCommentsTabLandsOnTheStepsTab()
    {
        var comment = Anchored(33.45m);
        CommentsLoad(comment);
        SetupStepChart();
        var cut = RenderDialog(SetupChart(null), ChartDetailsDialog.DetailsTab.Comments);

        await cut.Find($"[data-testid=anchor-{comment.Id}]").ClickAsync(new MouseEventArgs());

        Assert.Equal("true", cut.Find("[data-testid=cdt-tab-Steps]").GetAttribute("aria-selected"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public void WithoutABankedTimelineTheChipIsALabel()
    {
        var comment = Anchored(33.45m);
        CommentsLoad(comment);
        var cut = RenderDialog(SetupChart(null), ChartDetailsDialog.DetailsTab.Comments);

        Assert.Equal("span", cut.Find($"[data-testid=anchor-{comment.Id}]").TagName.ToLowerInvariant());
    }

    [Theory]
    [InlineData(ChartDetailsDialog.DetailsTab.Comments)]
    [InlineData(ChartDetailsDialog.DetailsTab.Leaderboard)]
    [InlineData(ChartDetailsDialog.DetailsTab.Stats)]
    [Trait("Verifies", "DETAILS-003")]
    [Trait("Verifies", "DETAILS-004")]
    [Trait("Verifies", "CHANNEL-013")]
    public void TheHeaderCarriesTheIdentityLineOnEveryTab(ChartDetailsDialog.DetailsTab tab)
    {
        var chart = SetupChart(null) with { StepArtist = Name.From("SPHAM"), NoteCount = 1111 };
        chart = chart with { Song = chart.Song with { Bpm = Bpm.From(173, 173), Channel = Channel.WorldMusic } };

        var cut = RenderDialog(chart, tab);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-details-sub")));
        Assert.Equal(
            "Full Song · Channel: World Music · song by msgoon · steps by SPHAM · 173 BPM · 1,111 notes",
            cut.Find(".chart-details-sub").TextContent);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-004")]
    public void TheIdentityLineDropsWhatTheCatalogLacks()
    {
        var cut = RenderDialog(SetupChart(null), ChartDetailsDialog.DetailsTab.Leaderboard);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-details-sub")));
        Assert.Equal("Full Song · song by msgoon", cut.Find(".chart-details-sub").TextContent);
    }

    [Fact]
    public void TheStatsTabListsTheChartsLifeAsEvents()
    {
        var chart = SetupChart(null) with
        {
            OriginalMix = MixEnum.Prime,
            Mix = MixEnum.Phoenix2,
            Debut = new VersionStamp(MixEnum.Prime, "1.06.0", null, 60),
            AddedIn = new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10)
        };
        chart = chart with { Song = chart.Song with { Channel = Channel.WorldMusic } };
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartVerdictFacet[]
            {
                new HistoryVerdict(MixEnum.Prime,
                    new[] { new MixLevelRecord(MixEnum.Prime, 19), new MixLevelRecord(MixEnum.Phoenix2, 19) },
                    new[]
                    {
                        new ChartHistoryEvent(MixEnum.Prime, ChartHistoryEventKind.Debuted,
                            new VersionStamp(MixEnum.Prime, "1.06.0", null, 60), 19, 0),
                        new ChartHistoryEvent(MixEnum.Phoenix, ChartHistoryEventKind.Removed,
                            new VersionStamp(MixEnum.Phoenix, "1.00.0", new DateOnly(2023, 7, 4), 100), null, 0),
                        new ChartHistoryEvent(MixEnum.Phoenix, ChartHistoryEventKind.Revived,
                            new VersionStamp(MixEnum.Phoenix, "2.00.0", new DateOnly(2024, 5, 27), 200), 18, -1),
                        new ChartHistoryEvent(MixEnum.Phoenix2, ChartHistoryEventKind.Rerated,
                            new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10), 19, 1)
                    })
            });

        var cut = RenderDialog(chart, ChartDetailsDialog.DetailsTab.Stats);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-details-row-history .chart-details-event")));
        var events = cut.FindAll(".chart-details-row-history .chart-details-event").Select(l => l.TextContent).ToArray();
        Assert.Equal(4, events.Length);
        Assert.Contains("Prime", events[0]);
        Assert.Contains("v1.06.0", events[0]);
        Assert.Contains("Debuted", events[0]);
        Assert.Contains("D19", events[0]);
        Assert.Contains("Phoenix", events[1]);
        Assert.Contains("Jul 4, 2023", events[1]);
        Assert.Contains("v1.00.0", events[1]);
        Assert.Contains("Removed", events[1]);
        Assert.DoesNotContain("D1", events[1]);
        Assert.Contains("May 27, 2024", events[2]);
        Assert.Contains("v2.00.0", events[2]);
        Assert.Contains("Revived", events[2]);
        Assert.Contains("D18", events[2]);
        Assert.Contains("-1", events[2]);
        Assert.Contains("Phoenix 2", events[3]);
        Assert.Contains("Rerated", events[3]);
        Assert.Contains("D19", events[3]);
        Assert.Contains("+1", events[3]);
        Assert.Single(cut.FindAll(".chart-details-tag-removed"));
        Assert.Single(cut.FindAll(".chart-details-tag-revived"));
        Assert.Equal(new[] { "Prime", "Phoenix", "Phoenix 2" },
            cut.FindAll(".chart-details-mix-head").Select(h => h.TextContent).ToArray());

        var channel = cut.Find(".chart-details-row-channel [href]");
        Assert.Contains("World Music", channel.TextContent);
        Assert.Contains("Channel=WorldMusic", channel.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-013")]
    public void ADebutWithNoRerateShowsOneEventAndNoChannelRow()
    {
        var stamp = new VersionStamp(MixEnum.Exceed2, "Release", new DateOnly(2004, 11, 30), 1);
        var chart = SetupChart(null) with { OriginalMix = MixEnum.Exceed2, Mix = MixEnum.Exceed2, AddedIn = stamp, Debut = stamp };

        var cut = RenderDialog(chart, ChartDetailsDialog.DetailsTab.Stats);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".chart-details-row-history .chart-details-event")));
        var line = Assert.Single(cut.FindAll(".chart-details-row-history .chart-details-event")).TextContent;
        Assert.Contains("Exceed 2", line);
        Assert.Contains("Nov 30, 2004", line);
        Assert.DoesNotContain("Release", line);
        Assert.Contains("Debuted", line);
        Assert.Contains("D20", line);
        Assert.Empty(cut.FindAll(".chart-details-row-channel"));
    }
}
