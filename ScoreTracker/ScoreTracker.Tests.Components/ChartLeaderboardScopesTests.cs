using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MediatR;
using Moq;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChartLeaderboardScopesTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUserReader> _readers = new();

    public ChartLeaderboardScopesTests()
    {
        var chart = TestChart();
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<UserPhoenixScore>());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetCompetitivePlayersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        _mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PeerVoice>());
        _mediator.Setup(m => m.Send(It.IsAny<GetLimboChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<Guid>)new HashSet<Guid>());
        _mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.ChartIntelligence.Contracts.Queries.GetChartScoringLevelsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDictionary<Guid, double>)new Dictionary<Guid, double>());
        Services.AddSingleton(_mediator.Object);
        _readers.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<User>());
        Services.AddSingleton(_readers.Object);
        var repo = new Mock<IUserRepository>();
        repo.Setup(r => r.GetCountryImage(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Uri("https://example.invalid/flag.png"));
        Services.AddSingleton(repo.Object);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        ChartId = chart.Id;
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    private Guid ChartId { get; }

    [Fact]
    [Trait("Verifies", "CHARTLB-001")]
    public void AnEmptyBoardNamesWhatWouldFillItRatherThanRenderingNothing()
    {
        var dialog = RenderDialog();

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-empty']")));
        Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-World']"));
        Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-CompetitivePeers']"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, 1)]
    [InlineData(MixEnum.Phoenix2, 1)]
    [InlineData(MixEnum.Rise, 0)]
    [InlineData(MixEnum.RiseArcade, 0)]
    [InlineData(MixEnum.XX, 0)]
    [Trait("Verifies", "CHARTLB-001")]
    public void OnlyAMixWithOfficialBoardsShowsTheirChip(MixEnum mix, int chips)
    {
        var dialog = RenderDialog(mix);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-empty']")));
        Assert.Equal(chips, dialog.FindAll("[data-testid='cld-scope-Official']:not([disabled])").Count);
        Assert.Equal(chips, dialog.FindAll("[data-testid='cld-scope-Official']").Count);
    }

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [InlineData(MixEnum.XX)]
    [Trait("Verifies", "CHARTLB-001")]
    [Trait("Verifies", "CHARTLB-003")]
    public void AskedForAnOfficialBoardTheMixLacksItOpensOnWorld(MixEnum mix)
    {
        var dialog = RenderDialog(mix, ChartLeaderboardScopes.LeaderboardScope.Official);

        dialog.WaitForAssertion(() =>
            Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-scope-World']").ClassName));
        _mediator.Verify(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-007")]
    public void TiedScoresShareAPlaceAndTheNextPlaceSkipsTheTieBlock()
    {
        var perfect = Enumerable.Range(0, 5)
            .Select(i => Score(1_000_000, When.AddDays(-i)))
            .ToArray();
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfect.Append(Score(994_000, When)).ToArray());

        var dialog = RenderDialog();

        dialog.WaitForAssertion(() =>
        {
            var places = dialog.FindAll(".weekly-lb-place").Select(e => e.TextContent.Trim()).ToArray();
            Assert.Equal(new[] { "#1", "#1", "#1", "#1", "#1", "#6" }, places);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-007")]
    public void ATieOrdersOldestFirst()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Score(1_000_000, When, "LATEST"),
                Score(1_000_000, When.AddYears(-2), "EARLIEST")
            });

        var dialog = RenderDialog();

        dialog.WaitForAssertion(() =>
        {
            var names = dialog.FindAll(".weekly-lb-user").Select(e => e.TextContent.Trim()).ToArray();
            Assert.StartsWith("EARLIEST", names.First());
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-009")]
    public void RowsRenderTheAvatarAndTheCountryWashWhenTheUserResolves()
    {
        var score = Score(994_000, When, "MIDNIGHT");
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { score });
        _readers.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new User(score.UserId, Name.From("MIDNIGHT"), true, null,
                    new Uri("https://example.invalid/avatar.png"), Name.From("United States of America"),
                    false, When)
            });

        var dialog = RenderDialog();

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll(".user-label img.user-label-avatar")));
        Assert.NotEmpty(dialog.FindAll(".user-label.has-flag"));
        Assert.Empty(dialog.FindAll(".sbd-avatar"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-006")]
    public void TheCommunityPickerStaysHiddenWithoutTwoCommunities()
    {
        var dialog = RenderDialog();

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-World']")));
        Assert.Empty(dialog.FindAll("[data-testid='cld-community-picker']"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-019")]
    public void EveryBoardReadCarriesTheMixItWasGiven()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), Name.From("ME"), true, null,
            new Uri("https://piu.test/me.png"), null));
        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers);

        dialog.WaitForAssertion(() => VerifyWorldBoardRead(MixEnum.Phoenix2));
        _mediator.Verify(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        _mediator.Verify(m => m.Send(It.Is<GetCompetitivePlayersQuery>(q => q.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-019")]
    public void ChangingMixOnTheSameChartRebuildsTheBoard()
    {
        RenderComponent<MudDialogProvider>();
        var dialog = RenderComponent<ChartLeaderboardScopes>(p => p
            .Add(c => c.Active, true)
            .Add(c => c.ChartId, ChartId)
            .Add(c => c.Mix, MixEnum.Phoenix));
        dialog.WaitForAssertion(() => VerifyWorldBoardRead(MixEnum.Phoenix));

        dialog.SetParametersAndRender(p => p.Add(c => c.Mix, MixEnum.Phoenix2));

        dialog.WaitForAssertion(() => VerifyWorldBoardRead(MixEnum.Phoenix2));
    }

    private void VerifyWorldBoardRead(MixEnum mix)
    {
        _mediator.Verify(m => m.Send(It.Is<GetPhoenixScoresForChartQuery>(q => q.Mix == mix),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    private IRenderedFragment RenderDialog(MixEnum mix = MixEnum.Phoenix,
        ChartLeaderboardScopes.LeaderboardScope scope = ChartLeaderboardScopes.LeaderboardScope.World,
        bool officialSupplemented = false)
    {
        return Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ChartLeaderboardScopes>(1);
            builder.AddAttribute(2, nameof(ChartLeaderboardScopes.Active), true);
            builder.AddAttribute(3, nameof(ChartLeaderboardScopes.ChartId), ChartId);
            builder.AddAttribute(4, nameof(ChartLeaderboardScopes.Mix), mix);
            builder.AddAttribute(5, nameof(ChartLeaderboardScopes.InitialScope), scope);
            builder.AddAttribute(6, nameof(ChartLeaderboardScopes.OfficialSupplemented), officialSupplemented);
            builder.CloseComponent();
        });
    }

    private void SignIn(Guid me)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(me, Name.From("ME"), false, null,
            new Uri("https://example.invalid/me.png"), null));
    }

    private void GivenTheOfficialBoard(params OfficialChartBoardEntryRecord[] entries)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialChartBoardRecord(When, entries));
    }

    private static OfficialChartBoardEntryRecord BoardEntry(int place, string tag, int score, Guid? userId = null,
        bool isSupplemented = false) =>
        new(place, new OfficialPlayerRecord(place, tag, null, userId), score, isSupplemented);

    [Fact]
    [Trait("Verifies", "CHARTLB-011")]
    [Trait("Verifies", "SUPPL-004")]
    public void TheOfficialBoardAsksForTheSupplementedTailAndRailsIt()
    {
        GivenTheOfficialBoard(BoardEntry(1, "BOARD#1", 999_000),
            BoardEntry(2, "OURS#2", 998_000, isSupplemented: true));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official, officialSupplemented: true);

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll(".weekly-lb-row");
            Assert.Equal(2, rows.Count);
            Assert.DoesNotContain("cld-row-supp", rows[0].ClassName);
            Assert.Contains("cld-row-supp", rows[1].ClassName);
            Assert.Contains("PIU Scores account", cut.Find("[data-testid='cld-supp-legend']").TextContent);
        });
        _mediator.Verify(m => m.Send(It.Is<GetOfficialChartBoardQuery>(q => q.Supplemented),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-011")]
    public void WithoutTheFlagTheOfficialBoardIsPiugamesAlone()
    {
        GivenTheOfficialBoard(BoardEntry(1, "BOARD#1", 999_000));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official);

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".weekly-lb-row")));
        Assert.Empty(cut.FindAll("[data-testid='cld-supp-legend']"));
        _mediator.Verify(m => m.Send(It.Is<GetOfficialChartBoardQuery>(q => !q.Supplemented),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-010")]
    public void TheOfficialBoardGlowsAGhostRivalByTag()
    {
        SignIn(Guid.NewGuid());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RivalSubject(Guid.NewGuid(), null, "GHOST#9", "GHOST", null, true,
                    RivalCapabilities.OfficialStandings, When)
            });
        GivenTheOfficialBoard(BoardEntry(1, "BOARD#1", 999_000), BoardEntry(2, "ghost#9", 998_000));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official);

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll(".weekly-lb-row");
            Assert.Equal(2, rows.Count);
            Assert.DoesNotContain("is-rival", rows[0].ClassName);
            Assert.Contains("is-rival", rows[1].ClassName);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-010")]
    public void TheOfficialBoardGlowsAPrivateRivalsLinkedRow()
    {
        var hidden = Guid.NewGuid();
        SignIn(Guid.NewGuid());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RivalSubject(Guid.NewGuid(), hidden, null, "SITENAME", null, false,
                    RivalCapabilities.LiveScores, When)
            });
        _readers.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new User(hidden, Name.From("SITENAME"), false, null, new Uri("https://example.invalid/h.png"), null)
            });
        GivenTheOfficialBoard(BoardEntry(1, "BOARD#1", 999_000), BoardEntry(2, "HIDDEN#2", 998_000, hidden));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official);

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll(".weekly-lb-row");
            Assert.Equal(2, rows.Count);
            Assert.DoesNotContain("is-rival", rows[0].ClassName);
            Assert.Contains("is-rival", rows[1].ClassName);
            Assert.Contains("HIDDEN#2", rows[1].TextContent);
            Assert.DoesNotContain("SITENAME", rows[1].TextContent);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-010")]
    public void TheOfficialBoardGlowsALinkedRivalByTagWhenTheRowCarriesNoLink()
    {
        var hidden = Guid.NewGuid();
        SignIn(Guid.NewGuid());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RivalSubject(Guid.NewGuid(), hidden, "HIDDEN#2", "HIDDEN#2", null, true,
                    RivalCapabilities.LiveScores | RivalCapabilities.OfficialStandings, When)
            });
        GivenTheOfficialBoard(BoardEntry(1, "hidden#2", 999_000));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official);

        cut.WaitForAssertion(() =>
            Assert.Contains("is-rival", Assert.Single(cut.FindAll(".weekly-lb-row")).ClassName));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-008")]
    [Trait("Verifies", "CHARTLB-010")]
    public void YourOwnRowGlowsOnTheOfficialBoardEvenWhenYourAccountIsPrivate()
    {
        var me = Guid.NewGuid();
        SignIn(me);
        _readers.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new User(me, Name.From("ME"), false, null, new Uri("https://example.invalid/me.png"), null)
            });
        GivenTheOfficialBoard(BoardEntry(1, "BOARD#1", 999_000), BoardEntry(2, "MINE#7", 998_000, me));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official);

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll(".weekly-lb-row");
            Assert.Equal(2, rows.Count);
            Assert.Contains("weekly-lb-me", rows[1].ClassName);
            Assert.Contains("MINE#7", rows[1].TextContent);
            Assert.Contains("#2 of 2", cut.Find("[data-testid='cld-standing']").TextContent);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-002")]
    public void TheCompetitiveBoardIsTheSubjectsBandWhenAHostNamesOne()
    {
        var subject = Guid.NewGuid();
        var dialog = Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ChartLeaderboardScopes>(1);
            builder.AddAttribute(2, nameof(ChartLeaderboardScopes.Active), true);
            builder.AddAttribute(3, nameof(ChartLeaderboardScopes.ChartId), ChartId);
            builder.AddAttribute(4, nameof(ChartLeaderboardScopes.Mix), MixEnum.Phoenix);
            builder.AddAttribute(5, nameof(ChartLeaderboardScopes.InitialScope),
                ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers);
            builder.AddAttribute(6, nameof(ChartLeaderboardScopes.Subject), subject);
            builder.CloseComponent();
        });

        dialog.WaitForAssertion(() => _mediator.Verify(
            m => m.Send(It.Is<GetCompetitivePlayersQuery>(q => q.Subject == subject), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce));
        Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-scope-CompetitivePeers']").ClassName);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-001")]
    [Trait("Verifies", "CHARTLB-003")]
    public void LoggedOutWithNoSubjectTheCompetitiveChipIsOff()
    {
        var dialog = RenderDialog(MixEnum.Phoenix, ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-World']")));
        var chip = dialog.Find("[data-testid='cld-scope-CompetitivePeers']");
        Assert.True(chip.HasAttribute("disabled"));
        Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-scope-World']").ClassName);
        _mediator.Verify(m => m.Send(It.IsAny<GetCompetitivePlayersQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, true)]
    [InlineData(MixEnum.Phoenix2, ChartType.HalfDouble, false)]
    [InlineData(MixEnum.Phoenix2, ChartType.CoOp, false)]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, true)]
    [InlineData(MixEnum.XX, ChartType.HalfDouble, true)]
    [InlineData(MixEnum.XX, ChartType.SinglePerformance, true)]
    [InlineData(MixEnum.XX, ChartType.CoOp, false)]
    [Trait("Verifies", "CHARTLB-001")]
    [Trait("Verifies", "CHARTLB-005")]
    public void PeersCanBeChosenOnATypeTheMixKeepsInSinglesOrDoublesAndNoOther(MixEnum mix, ChartType type,
        bool offered)
    {
        SignedIn();
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { TestChart() with { Id = ChartId, Mix = mix, Type = type } });

        var dialog = RenderDialog(mix, ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-empty']")));
        var chip = dialog.Find("[data-testid='cld-scope-CompetitivePeers']");
        var bothBoards = offered && mix.UsesPhoenix2Pumbility();
        Assert.Equal(!offered, chip.HasAttribute("disabled"));
        Assert.Equal(offered, chip.ClassList.Contains("cld-chip-on"));
        Assert.Equal(bothBoards ? "Peers" : "Competitive Peers", chip.TextContent.Trim());
        Assert.Equal(bothBoards ? 1 : 0, dialog.FindAll("[data-testid='cld-peer-picker']").Count);
        _mediator.Verify(m => m.Send(It.IsAny<GetCompetitivePlayersQuery>(), It.IsAny<CancellationToken>()),
            offered ? Times.Once : Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-010")]
    public void ARivalWhoIsAlsoAClubmateGetsTheSegmentedRow()
    {
        var rivalAndClubmate = Guid.NewGuid();
        var clubmateOnly = Guid.NewGuid();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), Name.From("ME"), true, null,
            new Uri("https://example.invalid/me.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityOverviewRecord(Name.From("Crew"), CommunityPrivacyType.Public, 2, false, Guid.NewGuid()) });
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityMembersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { rivalAndClubmate, clubmateOnly });
        _mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RivalSubject(Guid.NewGuid(), rivalAndClubmate, null, "TRIGGER", null, false,
                    RivalCapabilities.LiveScores, When)
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                ScoreFor(rivalAndClubmate, 990_000, "TRIGGER"),
                ScoreFor(clubmateOnly, 980_000, "VALEX")
            });

        var cut = RenderDialog();

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll(".weekly-lb-row");
            Assert.Equal(2, rows.Count);
            Assert.Contains("is-both", rows[0].ClassName);
            Assert.Contains("weekly-lb-community", rows[1].ClassName);
            Assert.DoesNotContain("is-both", rows[1].ClassName);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-010")]
    [Trait("Verifies", "CHARTLB-011")]
    public void APrivateClubmateGlowsOnTheOfficialBoardAndAPrivateStrangerStaysABareTag()
    {
        var publicUser = Guid.NewGuid();
        var privateUser = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), Name.From("ME"), true, null,
            new Uri("https://example.invalid/me.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityOverviewRecord(Name.From("Crew"), CommunityPrivacyType.Public, 2, false, Guid.NewGuid()) });
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityMembersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { publicUser, privateUser });
        _readers.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new User(publicUser, Name.From("OPENBOOK"), true, null, new Uri("https://example.invalid/a.png"), null),
                new User(privateUser, Name.From("SECRETCREW"), false, null, new Uri("https://example.invalid/b.png"), null),
                new User(stranger, Name.From("SECRETSTRANGER"), false, null, new Uri("https://example.invalid/c.png"), null)
            });
        GivenTheOfficialBoard(BoardEntry(1, "OPENBOOK#1", 999_000, publicUser),
            BoardEntry(2, "HIDDEN#2", 998_000, privateUser), BoardEntry(3, "STRANGER#3", 997_000, stranger));

        var cut = RenderDialog(scope: ChartLeaderboardScopes.LeaderboardScope.Official);

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll(".weekly-lb-row");
            Assert.Equal(3, rows.Count);
            Assert.Contains("OPENBOOK#1", rows[0].TextContent);
            Assert.Contains("weekly-lb-community", rows[0].ClassName);
            Assert.Contains("HIDDEN#2", rows[1].TextContent);
            Assert.DoesNotContain("SECRETCREW", rows[1].TextContent);
            Assert.Contains("weekly-lb-community", rows[1].ClassName);
            Assert.Contains("STRANGER#3", rows[2].TextContent);
            Assert.DoesNotContain("SECRETSTRANGER", rows[2].TextContent);
            Assert.DoesNotContain("c.png", rows[2].InnerHtml);
            Assert.Equal("weekly-lb-row", rows[2].ClassName!.Trim());
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-011")]
    public async Task SwitchingBoardsWhileTheOfficialOneLoadsNeverNamesAPrivateStranger()
    {
        var stranger = Guid.NewGuid();
        var board = new TaskCompletionSource<OfficialChartBoardRecord?>();
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()))
            .Returns(board.Task);
        _readers.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Contains(stranger)
                ? new[]
                {
                    new User(stranger, Name.From("SECRETSTRANGER"), false, null,
                        new Uri("https://example.invalid/c.png"), Name.From("Peru"))
                }
                : Array.Empty<User>());
        var cut = RenderDialog();
        cut.WaitForElement("[data-testid='cld-empty']");

        var official = cut.Find("[data-testid='cld-scope-Official']").ClickAsync(new MouseEventArgs());
        await cut.Find("[data-testid='cld-scope-World']").ClickAsync(new MouseEventArgs());
        board.SetResult(new OfficialChartBoardRecord(When, new[] { BoardEntry(1, "STRANGER#3", 997_000, stranger) }));
        await official;

        Assert.DoesNotContain("SECRETSTRANGER", cut.Markup);
        Assert.DoesNotContain("c.png", cut.Markup);
    }

    [Theory]
    [InlineData("Latin America")]
    [InlineData("Latin America (Region)")]
    [Trait("Verifies", "PLACE-009")]
    [Trait("Verifies", "CHARTLB-001")]
    public void TheRegionRankingIsOfTheCountryAndNeverOfABigRegion(string bigRegion)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), Name.From("ME"), true, null,
            new Uri("https://example.invalid/me.png"), "Peru"));
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { bigRegion, "Peru" }.Select(name =>
                new CommunityOverviewRecord(name, CommunityPrivacyType.Public, 50, true, Guid.NewGuid())).ToArray());

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.Region);

        dialog.WaitForAssertion(() => _mediator.Verify(m => m.Send(
            It.Is<GetPhoenixRecordsForCommunityQuery>(q => q.CommuityName == "Peru"), It.IsAny<CancellationToken>()),
            Times.Once));
        _mediator.Verify(m => m.Send(It.Is<GetPhoenixRecordsForCommunityQuery>(q => q.CommuityName == bigRegion),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("Peru", new[] { "Chile", "Peru", "Spain" }, "Peru")]
    [InlineData("Peru", new[] { "Chile", "Spain" }, null)]
    [InlineData(null, new[] { "Chile", "Spain" }, null)]
    [Trait("Verifies", "CHARTLB-001")]
    [Trait("Verifies", "CHARTLB-002")]
    public void RegionIsYourOwnCountryAndNoneYouAreAGuestOf(string? country, string[] memberOf, string? region)
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        var me = Guid.NewGuid();
        var signedInBefore = new User(me, Name.From("ME"), true, null, new Uri("https://example.invalid/me.png"), "Chile");
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(signedInBefore);
        _readers.Setup(u => u.GetUser(me, It.IsAny<CancellationToken>())).ReturnsAsync(signedInBefore with { Country = country });
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(memberOf.Select(name =>
                new CommunityOverviewRecord(name, CommunityPrivacyType.Public, 50, true, Guid.NewGuid())).ToArray());

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.Region);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-empty']")));
        Assert.Equal(region == null, dialog.Find("[data-testid='cld-scope-Region']").HasAttribute("disabled"));
        var asked = _mediator.Invocations.Select(i => i.Arguments[0]).OfType<GetPhoenixRecordsForCommunityQuery>()
            .Select(q => q.CommuityName.ToString()).Where(name => name != "World");
        Assert.Equal(region == null ? [] : new[] { region }, asked);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-001")]
    public void AnUnflaggedChartShowsNoLimboChipAtAll()
    {
        var dialog = RenderDialog();

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-World']")));
        Assert.Empty(dialog.FindAll("[data-testid='cld-scope-LowestPassing']"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-001")]
    [Trait("Verifies", "CHARTLB-016")]
    public void AFlaggedChartShowsTheLimboChip()
    {
        GivenAFlaggedChart();

        var dialog = RenderDialog();

        dialog.WaitForAssertion(() =>
            Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-LowestPassing']")));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-007")]
    [Trait("Verifies", "CHARTLB-017")]
    public async Task TheLimboBoardRanksTheLowestPassFirst()
    {
        GivenAFlaggedChart();
        _mediator.Setup(m => m.Send(It.IsAny<GetLowestPassingScoresQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Score(640_500, When, "TRIER"),
                Score(312_004, When, "LOWBALLER"),
                Score(444_444, When, "BREAKER")
            });
        var dialog = RenderDialog();
        dialog.WaitForAssertion(() =>
            Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-LowestPassing']")));

        await dialog.Find("[data-testid='cld-scope-LowestPassing']").ClickAsync(new MouseEventArgs());

        dialog.WaitForAssertion(() =>
        {
            var names = dialog.FindAll(".weekly-lb-user").Select(e => e.TextContent.Trim()).ToArray();
            Assert.Equal(new[] { "LOWBALLER", "BREAKER", "TRIER" }, names);
            Assert.Equal(new[] { "#1", "#2", "#3" },
                dialog.FindAll(".weekly-lb-place").Select(e => e.TextContent.Trim()).ToArray());
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-005")]
    public void OnPhoenix1ThePeersChipIsTheCompetitiveBoardAndNoSubRowAppears()
    {
        SignedIn();
        var dialog = RenderDialog(MixEnum.Phoenix, ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-scope-CompetitivePeers']")));
        Assert.Contains("Competitive Peers", dialog.Find("[data-testid='cld-scope-CompetitivePeers']").TextContent);
        Assert.Empty(dialog.FindAll("[data-testid='cld-peer-picker']"));
        Assert.Empty(dialog.FindAll("[data-testid='cld-scope-PumbilityPeers']"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-005")]
    public void OnPhoenix2ThePeersChipOpensOnCompetitiveWithASubRowToSwitchPools()
    {
        SignedIn();
        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-peer-picker']")));
        Assert.Contains("Peers", dialog.Find("[data-testid='cld-scope-CompetitivePeers']").TextContent);
        Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-scope-CompetitivePeers']").ClassName);
        Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-peers-competitive']").ClassName);
        Assert.DoesNotContain("cld-chip-on", dialog.Find("[data-testid='cld-peers-pumbility']").ClassName);
        _mediator.Verify(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-005")]
    [Trait("Verifies", "CHARTLB-014")]
    public async Task ThePumbilityPeersBoardIsTheWorldBoardCutToYourPeersAndYouOnIt()
    {
        var me = Guid.NewGuid();
        SignedInAs(me);
        var peer = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                ScoreFor(peer, 990_000, "PEER"),
                ScoreFor(stranger, 999_000, "STRANGER"),
                ScoreFor(me, 970_000, "ME")
            });
        _mediator.Setup(m => m.Send(It.Is<GetPumbilityPeersQuery>(q => q.Mix == MixEnum.Phoenix2 && q.ChartType == ScoreTracker.SharedKernel.Enums.ChartType.Single),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerVoice.Account(peer) });

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers);

        dialog.WaitForAssertion(() =>
        {
            var names = dialog.FindAll(".weekly-lb-user").Select(e => e.TextContent.Trim()).ToArray();
            Assert.Equal(new[] { "PEER", "ME" }, names);
        });
        Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-peers-pumbility']").ClassName);
        Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-scope-CompetitivePeers']").ClassName);
        Assert.Contains("PUMBILITY", dialog.Find("[data-testid='cld-peers-pumbility']").TextContent);

        await dialog.Find("[data-testid='cld-peers-competitive']").ClickAsync(new MouseEventArgs());
        dialog.WaitForAssertion(() => Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-peers-competitive']").ClassName));
        await dialog.Find("[data-testid='cld-peers-pumbility']").ClickAsync(new MouseEventArgs());
        dialog.WaitForAssertion(() => Assert.Contains("cld-chip-on", dialog.Find("[data-testid='cld-peers-pumbility']").ClassName));
        _mediator.Verify(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(ChartLeaderboardScopes.LeaderboardScope.World)]
    [InlineData(ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers)]
    [InlineData(ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers)]
    [Trait("Verifies", "CHARTLB-002")]
    [Trait("Verifies", "CHARTLB-014")]
    public void APrivatePlayersScoreIsOnNoBoardReadFromWorld(ChartLeaderboardScopes.LeaderboardScope scope)
    {
        SignedIn();
        var (open, hidden) = (Guid.NewGuid(), Guid.NewGuid());
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserPhoenixScore(hidden, ChartId, Name.From("Anonymous"), PhoenixScore.From(995_000),
                    PhoenixPlate.SuperbGame, false, false, When),
                ScoreFor(open, 990_000, "PEER")
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetCompetitivePlayersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { open, hidden });
        _mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerVoice.Account(open), PeerVoice.Account(hidden) });

        var dialog = RenderDialog(MixEnum.Phoenix2, scope);

        dialog.WaitForAssertion(() => Assert.Equal("PEER",
            Assert.Single(dialog.FindAll(".weekly-lb-user")).TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-012")]
    public void ABoardPeerStandsOnThePumbilityBoardWithTheMirrorsMark()
    {
        var me = Guid.NewGuid();
        SignedInAs(me);
        var peer = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ScoreFor(peer, 990_000, "PEER"), ScoreFor(me, 970_000, "ME") });
        _mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerVoice.Account(peer), PeerVoice.FromBoard(11, "URUSA#9487") });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialScoresForTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialTagScores(When,
                new[] { new OfficialTagScore("URUSA#9487", ChartId, 3, 995_000) }));

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers);

        dialog.WaitForAssertion(() =>
        {
            var names = dialog.FindAll(".weekly-lb-user").Select(e => e.TextContent.Trim()).ToArray();
            Assert.Equal(new[] { "URUSA#9487*", "PEER", "ME" }, names);
        });
        Assert.Contains("Official board data", dialog.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-010")]
    public void APeerFromTheOfficialBoardWhoIsARivalIsMarkedWithoutAnotherBoardOpenedFirst()
    {
        SignedInAs(Guid.NewGuid());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RivalSubject(Guid.NewGuid(), null, "URUSA#9487", "URUSA", null, true, RivalCapabilities.OfficialStandings, When)
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerVoice.FromBoard(11, "URUSA#9487") });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialScoresForTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialTagScores(When,
                new[] { new OfficialTagScore("URUSA#9487", ChartId, 3, 995_000) }));

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers);

        dialog.WaitForAssertion(() =>
            Assert.Contains("is-rival", Assert.Single(dialog.FindAll(".weekly-lb-row")).ClassName));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-009")]
    public void ABoardPeerWearsTheFaceTheMirrorSwept()
    {
        var me = Guid.NewGuid();
        SignedInAs(me);
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ScoreFor(me, 970_000, "ME") });
        _mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerVoice.FromBoard(11, "URUSA#9487") });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialScoresForTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialTagScores(When,
                new[]
                {
                    new OfficialTagScore("URUSA#9487", ChartId, 3, 995_000,
                        new Uri("https://piuimages.test/urusa.png"))
                }));

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers);

        dialog.WaitForAssertion(() =>
            Assert.Contains("https://piuimages.test/urusa.png", dialog.Markup));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-009")]
    public void ABoardPeerWithNoSweptFaceStillGetsOne()
    {
        var me = Guid.NewGuid();
        SignedInAs(me);
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ScoreFor(me, 970_000, "ME") });
        _mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerVoice.FromBoard(11, "URUSA#9487") });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialScoresForTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialTagScores(When,
                new[] { new OfficialTagScore("URUSA#9487", ChartId, 3, 995_000) }));

        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll(".sbd-avatar")));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-014")]
    [Trait("Verifies", "CHARTLB-015")]
    public void NoPumbilityPeersYetSaysWhatLightsThemUp()
    {
        SignedIn();
        var dialog = RenderDialog(MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers);

        dialog.WaitForAssertion(() => Assert.NotEmpty(dialog.FindAll("[data-testid='cld-empty']")));
        Assert.Contains($"a pool of {PeerGroup.PumbilityProjectionGate} charts",
            dialog.Find("[data-testid='cld-empty']").TextContent);
    }

    private void SignedIn() => SignedInAs(Guid.NewGuid());

    private void SignedInAs(Guid id)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(id, Name.From("ME"), true, null,
            new Uri("https://example.invalid/me.png"), null));
    }

    private void GivenAFlaggedChart()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetLimboChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<Guid>)new HashSet<Guid> { ChartId });
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-007")]
    public void APassRanksAboveABrokenAttemptWhateverTheScore()
    {
        var passer = Guid.NewGuid();
        var breaker = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserPhoenixScore(breaker, ChartId, Name.From("BREAKER"), PhoenixScore.From(990_000), null, true,
                    true, When),
                ScoreFor(passer, 950_000, "PASSER")
            });

        var dialog = RenderDialog();

        dialog.WaitForAssertion(() =>
        {
            var rows = dialog.FindAll(".weekly-lb-row");
            Assert.Equal(2, rows.Count);
            Assert.Contains("PASSER", rows[0].TextContent);
            Assert.Contains("#1", rows[0].TextContent);
            Assert.Contains("BREAKER", rows[1].TextContent);
            Assert.Contains("#2", rows[1].TextContent);
        });
    }

    private static UserPhoenixScore ScoreFor(Guid userId, int score, string name) =>
        new(userId, Guid.NewGuid(), Name.From(name), PhoenixScore.From(score),
            PhoenixPlate.PerfectGame, false, true, When);

    private static UserPhoenixScore Score(int score, DateTimeOffset recordedAt, string name = "PLAYER")
    {
        return new UserPhoenixScore(Guid.NewGuid(), Guid.NewGuid(), Name.From(name),
            PhoenixScore.From(score), PhoenixPlate.PerfectGame, false, true, recordedAt);
    }

    private static readonly DateTimeOffset When = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);

    private static Chart TestChart()
    {
        var song = new Song("Seeded Song", SongType.Arcade, new Uri("https://example.invalid/a.png"),
            TimeSpan.FromMinutes(2), "Artist", null);
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix, song, ScoreTracker.SharedKernel.Enums.ChartType.Single, DifficultyLevel.From(21),
            MixEnum.Phoenix, null, null);
    }
}
