using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.OfficialLeaderboards;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using Chart = ScoreTracker.SharedKernel.Models.Chart;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class OfficialLeaderboardsHubTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private static readonly DateTimeOffset Week2 = new(2026, 7, 12, 17, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Week1 = Week2.AddDays(-7);

    public OfficialLeaderboardsHubTests()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.Catalog.Contracts.Queries.GetChartVideosQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartVideoInformation>());
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(Mock.Of<IAdminNotificationClient>());
        Services.AddScoped<CommunityGlowReader>();
        this.RenderInteractive();
    }

    private static Chart MakeChart(string name = "District 1", ChartType type = ChartType.Double,
        int level = 26) =>
        new(Guid.NewGuid(), MixEnum.Phoenix2,
            new Song(name, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Doin", Bpm.From(195, 195)),
            type, level, MixEnum.Phoenix2, null, 1200);

    private static OfficialPlayerRecord Player(int id = 1, string name = "VOLTEDGE", bool linked = false) =>
        new(id, name, null, linked ? Guid.NewGuid() : null);

    [Fact]
    [Trait("Verifies", "OFFICIAL-004")]
    public void ThisWeekShowsTheFirstSnapshotEmptyStateBeforeAnySeal()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WeeklyHighlightsRecord?)null);

        var cut = RenderComponent<HubThisWeek>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        Assert.Contains("first weekly snapshot", cut.Markup);
    }

    [Fact]
    public void ThisWeekRendersMoversFirstsAndNumberOnes()
    {
        var chart = MakeChart();
        var record = new WeeklyHighlightsRecord(Week2, Week1,
            new[]
            {
                new OfficialMoverRecord(Player(), 31, 17, 18204.51m),
                new OfficialMoverRecord(Player(2, "PUMPJACK"), 27, 18, 18101.09m)
            },
            new[] { new OfficialBoardsClimbedRecord(Player(3, "HALCYON"), 21, 388) },
            new[]
            {
                new OfficialGradeFirstRecord(Player(), chart.Id, "Double", 26, "PG", 1_000_000, true),
                new OfficialGradeFirstRecord(Player(2, "PUMPJACK"), chart.Id, "Double", 26, "SSS", 991_000,
                    false)
            },
            new[]
            {
                new OfficialNewNumberOneRecord(Player(3, "HALCYON"), chart.Id, 997_342, Player(4, "MIRAGE"))
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var cut = RenderComponent<HubThisWeek>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));

        Assert.Contains("▲14", cut.Markup);
        Assert.Contains("VOLTEDGE", cut.Markup);
        Assert.Contains("+388 places", cut.Markup.Replace("<b>", "").Replace("</b>", ""));
        Assert.Contains("21 chart boards", cut.Markup);
        Assert.Contains("PG", cut.Markup);
        Assert.Contains("First in the folder", cut.Markup);
        Assert.Contains("dethroned MIRAGE", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-016")]
    public void ThisWeekRendersTheHypeHeroWhenThePulseIsStored()
    {
        var chart = MakeChart();
        var record = new WeeklyHighlightsRecord(Week2, Week1,
            new[] { new OfficialMoverRecord(Player(), 31, 17, 18204.51m) },
            new[] { new OfficialBoardsClimbedRecord(Player(3, "HALCYON"), 21, 388) },
            new[]
            {
                new OfficialGradeFirstRecord(Player(2, "PUMPJACK"), chart.Id, "Double", 26, "SSS", 991_000,
                    false)
            },
            Array.Empty<OfficialNewNumberOneRecord>(),
            new WeeklyPulseRecord(612, 1235, 428, 41),
            new[] { new OfficialGainerRecord(Player(5, "NIMGO"), 8102.10m, 8614.54m, 41, 23) },
            new[]
            {
                new OfficialDebutRecord(Player(6, "NEWSTEP"), 3),
                new OfficialDebutRecord(Player(7, "PUMPFRESH"), 9)
            },
            new[]
            {
                new OfficialFloorMarkRecord(100, 7851.20m, 7636.80m, 22, 21),
                new OfficialFloorMarkRecord(1000, 4982.75m, 4831.65m, 17, 17)
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var cut = RenderComponent<HubThisWeek>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));

        var flat = cut.Markup.Replace("<b>", "").Replace("</b>", "");
        Assert.Contains("1,847", flat);
        Assert.Contains("+512", flat);
        Assert.Contains("#41 → #23", flat);
        Assert.Contains("NEWSTEP", flat);
        Assert.Contains("+39 more", flat);
        Assert.Contains("Lv.21", flat);
        Assert.Contains("Lv.22", flat);
        Assert.Contains("held", flat);
        Assert.Contains("fell to its first SSS", flat);
        Assert.Contains("/OfficialLeaderboards/Players?player=NEWSTEP", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-016")]
    public void ThisWeekDebutStripPlopsOutEveryDebutOnClick()
    {
        var record = new WeeklyHighlightsRecord(Week2, Week1,
            new[] { new OfficialMoverRecord(Player(), 31, 17, 18204.51m) },
            Array.Empty<OfficialBoardsClimbedRecord>(),
            Array.Empty<OfficialGradeFirstRecord>(),
            Array.Empty<OfficialNewNumberOneRecord>(),
            new WeeklyPulseRecord(100, 50, 80, 41),
            Array.Empty<OfficialGainerRecord>(),
            Enumerable.Range(1, 41)
                .Select(i => new OfficialDebutRecord(Player(10 + i, $"FRESH{i}"), i))
                .ToArray(),
            Array.Empty<OfficialFloorMarkRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var cut = RenderComponent<HubThisWeek>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        Assert.Contains("FRESH6", cut.Markup);
        Assert.DoesNotContain("FRESH7", cut.Markup);
        Assert.Contains("+35 more", cut.Markup);

        cut.Find("button.olb-debut-chip").Click();

        Assert.Contains("FRESH7", cut.Markup);
        Assert.Contains("FRESH41", cut.Markup);
        Assert.Empty(cut.FindAll(".olb-debut-chip.more"));
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-016")]
    public void ThisWeekDebutStripStillCountsALegacyCappedTail()
    {
        var record = new WeeklyHighlightsRecord(Week2, Week1,
            new[] { new OfficialMoverRecord(Player(), 31, 17, 18204.51m) },
            Array.Empty<OfficialBoardsClimbedRecord>(),
            Array.Empty<OfficialGradeFirstRecord>(),
            Array.Empty<OfficialNewNumberOneRecord>(),
            new WeeklyPulseRecord(100, 50, 80, 41),
            Array.Empty<OfficialGainerRecord>(),
            Enumerable.Range(1, 8)
                .Select(i => new OfficialDebutRecord(Player(10 + i, $"FRESH{i}"), i))
                .ToArray(),
            Array.Empty<OfficialFloorMarkRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var cut = RenderComponent<HubThisWeek>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));
        cut.Find("button.olb-debut-chip").Click();

        Assert.Contains("FRESH8", cut.Markup);
        Assert.Contains("+33 more", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-004")]
    public void ThisWeekLabelsAGapWiderThanOneWeek()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WeeklyHighlightsRecord(Week2, Week2.AddDays(-14),
                new[] { new OfficialMoverRecord(Player(), 5, 3, 17000m) },
                Array.Empty<OfficialBoardsClimbedRecord>(),
                Array.Empty<OfficialGradeFirstRecord>(),
                Array.Empty<OfficialNewNumberOneRecord>()));

        var cut = RenderComponent<HubThisWeek>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        Assert.Contains("(2 weeks)", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-013")]
    public void ThisWeekDrawsWorldFirstBandsAsGradeArt()
    {
        var chart = MakeChart();
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WeeklyHighlightsRecord(Week2, Week1,
                Array.Empty<OfficialMoverRecord>(),
                Array.Empty<OfficialBoardsClimbedRecord>(),
                new[]
                {
                    new OfficialGradeFirstRecord(Player(), chart.Id, "Double", 26, "PG", 1_000_000, true),
                    new OfficialGradeFirstRecord(Player(2, "PUMPJACK"), chart.Id, "Double", 26, "AA+",
                        930_000, false)
                },
                Array.Empty<OfficialNewNumberOneRecord>()));

        var cut = RenderComponent<HubThisWeek>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));

        Assert.Contains("plates/pg.png", cut.Markup);
        Assert.Contains("letters/aaplus.png", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-012")]
    public void WhatItTakesDrawsItsGradeLadderAsArtAndHidesAOneBoardPicker()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetWhatItTakesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WhatItTakesRecord(Week2, true, 1000,
                new CutlineTierRecord(1000, 13000m, 100m, 23, 22, 21, 20),
                new[] { new CutlineTierRecord(1000, 13000m, 100m, 23, 22, 21, 20) },
                new[] { new BoardCutlineRecord("All", 13000m, 100m, true) },
                Array.Empty<CutlineHistoryPointRecord>()));

        var cut = RenderComponent<HubWhatItTakes>(p => p.Add(x => x.Mix, MixEnum.Phoenix));

        Assert.Contains("letters/aaa.png", cut.Markup);
        Assert.Contains("letters/sss.png", cut.Markup);
        Assert.Empty(cut.FindAll(".mud-select"));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-012")]
    public void WhatItTakesOffersThePickerWhenTheMixSplitsItsBoard()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetWhatItTakesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WhatItTakesRecord(Week2, true, 1000,
                new CutlineTierRecord(1000, 13000m, 100m, 23, 22, 21, 20),
                new[] { new CutlineTierRecord(1000, 13000m, 100m, 23, 22, 21, 20) },
                new[]
                {
                    new BoardCutlineRecord("All", 13000m, 100m, true),
                    new BoardCutlineRecord("Singles", 11000m, 50m, true),
                    new BoardCutlineRecord("Doubles", 9000m, 25m, true)
                },
                Array.Empty<CutlineHistoryPointRecord>()));

        var cut = RenderComponent<HubWhatItTakes>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        Assert.NotEmpty(cut.FindAll(".mud-select"));
    }

    private IRenderedComponent<HubWhatItTakes> RenderWhatItTakes(MixEnum mix, int rows, int? lastPlace)
    {
        static CutlineTierRecord Tier(int rank) => new(rank, 20000m - rank, null, 23, 22, 21, 20);
        var entry = lastPlace == null ? null : Tier(lastPlace.Value);
        _mediator.Setup(m => m.Send(It.Is<GetWhatItTakesQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WhatItTakesRecord(Week2, entry != null, rows, entry,
                new[] { 7000, 6000, 5000, 2000, 1000, 900, 500, 200, 100, 90, 10, 9, 1 }.Where(rank => rank <= rows)
                    .Select(Tier).ToArray(),
                new[] { new BoardCutlineRecord("All", entry?.Value, null, entry != null) },
                Array.Empty<CutlineHistoryPointRecord>()));
        return RenderComponent<HubWhatItTakes>(p => p.Add(x => x.Mix, mix));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 7000)]
    [InlineData(MixEnum.Phoenix, 1000)]
    [Trait("Verifies", "RANKINGS-014")]
    public void WhatItTakesLeadsWithTheLastPlaceOfTheMixesRanking(MixEnum mix, int lastPlace)
    {
        var cut = RenderWhatItTakes(mix, lastPlace, lastPlace);

        Assert.Contains($"To get on the board · #{lastPlace}<", cut.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 5480, "(5480 / 7000)")]
    [InlineData(MixEnum.Phoenix, 912, "(912 / 1000)")]
    [Trait("Verifies", "RANKINGS-014")]
    public void ABoardThatIsNotFullCountsItsRowsOutOfTheMixesLastPlace(MixEnum mix, int rows, string count)
    {
        var cut = RenderWhatItTakes(mix, rows, null);

        Assert.Contains(count, cut.Find(".mud-alert").TextContent);
        Assert.DoesNotContain("To get on the board", cut.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 7000, "#7000 #1000 #500 #100 #10 #1")]
    [InlineData(MixEnum.Phoenix, 1000, "#1000 #500 #100 #10 #1")]
    [Trait("Verifies", "RANKINGS-015")]
    public void TheExactNumbersListTheLastPlaceAndTheLandmarksAboveIt(MixEnum mix, int lastPlace, string ranks)
    {
        var cut = RenderWhatItTakes(mix, lastPlace, lastPlace);

        Assert.Equal(ranks, string.Join(' ', cut.FindAll(".olb-tier-table tbody tr td:first-child")
            .Select(td => td.TextContent.Trim())));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 7000, "#7000 - - - #1000 - #500 - #100 - #10 - #1")]
    [InlineData(MixEnum.Phoenix2, 6000, "#6000 - - #1000 - #500 - #100 - #10 - #1")]
    [Trait("Verifies", "RANKINGS-015")]
    public void OnAPhoneTheGraphNamesTheFirstAndTheLastTierAndTheLandmarksBetween(MixEnum mix, int rows, string named)
    {
        var ladder = RenderWhatItTakes(mix, rows, rows).FindComponents<IComponent>().First(part => part.Instance.GetType().Name.StartsWith("ApexChart`", StringComparison.Ordinal)).Instance;

        var onAPhone = Assert.Single(JsonSerializer.SerializeToNode(ladder.GetType().GetProperty("Options")!.GetValue(ladder), JsonSerializerOptions.Web)!["responsive"]!.AsArray())!;
        Assert.Equal(700, onAPhone["breakpoint"]!.GetValue<int>());
        Assert.Equal(named, string.Join(' ', onAPhone["options"]!["xaxis"]!["overwriteCategories"]!.AsArray().Select(tier => tier!.GetValue<string>() is { Length: > 0 } words ? words : "-")));
    }

    private static readonly DateTimeOffset ReadAt = new(2026, 12, 22, 16, 40, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(typeof(ThisWeek), "This Week", true)]
    [InlineData(typeof(Rankings), "Rankings", true)]
    [InlineData(typeof(Players), "Players", false)]
    [InlineData(typeof(Popularity), "Popularity", true)]
    [InlineData(typeof(WhatItTakes), "What It Takes", true)]
    [Trait("Verifies", "OFFICIAL-001")]
    public void EveryPageOfTheSectionWearsItsHeaderAndTheFiveTabsWithItsOwnFilled(Type page, string tab, bool isRead)
    {
        ComponentFactories.AddStub<HubThisWeek>();
        ComponentFactories.AddStub<HubRankings>();
        ComponentFactories.AddStub<HubPlayers>();
        ComponentFactories.AddStub<HubPopularity>();
        ComponentFactories.AddStub<HubWhatItTakes>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        _mediator.Setup(m => m.Send(new GetLastLeaderboardImportTimestampQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync(isRead ? ReadAt : null);

        var cut = Render(builder =>
        {
            builder.OpenComponent(0, page);
            builder.CloseComponent();
        });

        Assert.Equal("Official Leaderboards", cut.Find("h4").TextContent);
        Assert.Equal($"Last Updated · {(isRead ? ReadAt.ToLocalTime().ToString("g") : "—")}", cut.Find(".olb-subtitle").TextContent.Trim());
        Assert.Equal(new[]
        {
            ("/OfficialLeaderboards", "This Week"), ("/OfficialLeaderboards/Rankings", "Rankings"), ("/OfficialLeaderboards/Players", "Players"),
            ("/OfficialLeaderboards/Popularity", "Popularity"), ("/OfficialLeaderboards/WhatItTakes", "What It Takes")
        }, cut.FindAll(".olb-section-nav a").Select(link => (link.GetAttribute("href")!, link.TextContent.Trim())));
        Assert.Equal(tab, Assert.Single(cut.FindAll(".olb-section-nav a.mud-button-filled")).TextContent.Trim());
        Assert.Equal($"{tab} · Official Leaderboards", Render(cut.FindComponent<PageTitle>().Instance.ChildContent!).Markup);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-003")]
    [Trait("Verifies", "RANKINGS-004")]
    public void RankingsShowOfficialCaptionDeltasAndArchetypes()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialRankingsRecord(Week2, true, new[]
            {
                new OfficialRankingRecord(1, 2, Player(1, "STARFORGE", linked: true), 19412.88m, 241,
                    RecapPlayerType.Perfectionist),
                new OfficialRankingRecord(2, 1, Player(2, "MIRAGE"), 19205.13m, 228,
                    RecapPlayerType.Competitive)
            }));

        var cut = RenderComponent<HubRankings>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        Assert.Contains("official PUMBILITY board", cut.Markup);
        Assert.Contains("▲1", cut.Markup);
        Assert.Contains("▼1", cut.Markup);
        Assert.Contains("19,412.88", cut.Markup);
        Assert.Contains("Perfectionist", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-006")]
    public void RankingsAreCompactCardsWithTheArchetypeAndNoBoardCount()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialRankingsRecord(Week2, true, new[]
            {
                new OfficialRankingRecord(1, 2, Player(1, "STARFORGE", linked: true), 19412.88m, 241,
                    RecapPlayerType.Perfectionist)
            }));

        var cut = RenderComponent<HubRankings>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        Assert.Empty(cut.FindAll("table"));
        var card = Assert.Single(cut.FindAll(".olb-rank-card"));
        Assert.Contains("STARFORGE", card.TextContent);
        Assert.Contains("19,412.88", card.TextContent);
        Assert.Contains("Perfectionist", card.TextContent);
        Assert.Contains("▲1", card.TextContent);
        Assert.DoesNotContain("241", card.TextContent);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-006")]
    public void RankingsGlowYourOwnLinkedRow()
    {
        var me = Guid.NewGuid();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(me, "Me", true, null, new Uri("https://piu.test/me.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalSubject>());
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialRankingsRecord(Week2, true, new[]
            {
                new OfficialRankingRecord(1, null,
                    new OfficialPlayerRecord(9, "DRMURLOC#7222", null, me), 19412.88m, 241, null),
                new OfficialRankingRecord(2, null, Player(2, "MIRAGE"), 19205.13m, 228, null)
            }));

        var cut = RenderComponent<HubRankings>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        var mine = Assert.Single(cut.FindAll(".olb-rank-card.olb-row-me"));
        Assert.Contains("DRMURLOC", mine.TextContent);
        Assert.DoesNotContain("#7222", mine.TextContent);
        Assert.Contains("DRMURLOC#7222", mine.InnerHtml);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-002")]
    public void PhoenixOffersOnlyTheBoardAndTheCoOpEstimate()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialRankingsRecord(Week2, true, new[]
            {
                new OfficialRankingRecord(1, null, Player(), 1040.25m, 100, null)
            }));

        static string[] Options(IRenderedComponent<HubRankings> c) =>
            c.FindComponents<MudSelectItem<string>>().Select(i => i.Instance.Value!).ToArray();

        var phoenix = RenderComponent<HubRankings>(p => p.Add(x => x.Mix, MixEnum.Phoenix));
        Assert.Equal(new[] { "All", "CoOp" }, Options(phoenix));

        var phoenix2 = RenderComponent<HubRankings>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));
        Assert.Equal(new[] { "All", "Singles", "Doubles", "CoOp" }, Options(phoenix2));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-006")]
    public void RankingsPlayerNameLinksIntoThePlayersView()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialRankingsRecord(Week2, true, new[]
            {
                new OfficialRankingRecord(1, null, Player(1, "STARFORGE"), 19412.88m, 241,
                    null)
            }));
        var shown = string.Empty;
        var cut = RenderComponent<HubRankings>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.OnShowPlayer, (string username) => shown = username));

        cut.FindAll("a").First(a => a.TextContent.Contains("STARFORGE")).Click();

        Assert.Equal("STARFORGE", shown);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-009")]
    public void PlayersAutoSelectYourLinkedTagWhenNothingIsPicked()
    {
        var me = Guid.NewGuid();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(me, "Me", true, null, new Uri("https://piu.test/me.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "DRMURLOC#7222" });
        _mediator.Setup(m => m.Send(It.Is<GetLinkedOfficialPlayerTagQuery>(q => q.UserId == me),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("DRMURLOC#7222");
        _mediator.Setup(m => m.Send(It.Is<GetOfficialPlayerProfileQuery>(q => q.Username == "DRMURLOC#7222"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialPlayerProfileRecord(Player(9, "DRMURLOC#7222"), null,
                17903.40m, 8, null, 182, 4, 1, 61,
                Array.Empty<OfficialPlayerHistoryPoint>(), Array.Empty<OfficialPlayerChartRecord>()));

        var cut = RenderComponent<HubPlayers>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));

        cut.WaitForAssertion(() => Assert.Contains("DRMURLOC#7222", cut.Markup));
        _mediator.Verify(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static ChartDetailsDialog Details(IRenderedFragment cut) =>
        cut.FindComponent<ChartDetailsDialog>().Instance;

    private static WeeklyHighlightsRecord WorldFirstOn(Chart chart, WeeklyPulseRecord? pulse = null) =>
        new(Week2, Week1,
            Array.Empty<OfficialMoverRecord>(),
            Array.Empty<OfficialBoardsClimbedRecord>(),
            new[]
            {
                new OfficialGradeFirstRecord(Player(3, "FEFEMZ#1489"), chart.Id, "Double", 29, "AAA+", 962777,
                    false)
            },
            Array.Empty<OfficialNewNumberOneRecord>(), pulse,
            Array.Empty<OfficialGainerRecord>(), Array.Empty<OfficialDebutRecord>(),
            Array.Empty<OfficialFloorMarkRecord>());

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "OFFICIAL-015")]
    [Trait("Verifies", "SUPPL-002")]
    public async Task ThisWeekWorldFirstOpensChartDetailsOnTheOfficialBoard()
    {
        var chart = MakeChart("1948", ChartType.Double, 29);
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WorldFirstOn(chart));

        var cut = RenderComponent<HubThisWeek>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Supplemented, true)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));
        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll("a"), a => a.TextContent.Contains("1948")));

        await cut.FindAll("a").First(a => a.TextContent.Contains("1948")).ClickAsync(new MouseEventArgs());

        var dialog = Details(cut);
        Assert.True(dialog.Visible);
        Assert.Equal(chart.Id, dialog.Chart!.Id);
        Assert.Equal(ChartLeaderboardScopes.LeaderboardScope.Official, dialog.BoardScope);
        Assert.True(dialog.BoardSupplemented);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    [Trait("Verifies", "OFFICIAL-015")]
    public async Task ThisWeekHeroFirstOpensChartDetails()
    {
        var chart = MakeChart("1948", ChartType.Double, 29);
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WorldFirstOn(chart, new WeeklyPulseRecord(612, 1235, 428, 41)));

        var cut = RenderComponent<HubThisWeek>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".olb-hero-card.first a")));

        await cut.Find(".olb-hero-card.first a").ClickAsync(new MouseEventArgs());

        Assert.True(Details(cut).Visible);
        Assert.Equal(chart.Id, Details(cut).Chart!.Id);
        Assert.Equal(ChartLeaderboardScopes.LeaderboardScope.Official, Details(cut).BoardScope);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    [Trait("Verifies", "OFFICIAL-015")]
    public async Task ThisWeekNewNumberOneJacketOpensChartDetails()
    {
        var chart = MakeChart("1948", ChartType.Double, 29);
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyHighlightsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WeeklyHighlightsRecord(Week2, Week1,
                Array.Empty<OfficialMoverRecord>(),
                Array.Empty<OfficialBoardsClimbedRecord>(),
                Array.Empty<OfficialGradeFirstRecord>(),
                new[] { new OfficialNewNumberOneRecord(Player(3, "HALCYON"), chart.Id, 997_342, null) }));

        var cut = RenderComponent<HubThisWeek>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("a.olb-chartlink")));

        await cut.Find("a.olb-chartlink").ClickAsync(new MouseEventArgs());

        Assert.True(Details(cut).Visible);
        Assert.Equal(chart.Id, Details(cut).Chart!.Id);
    }

    private static OfficialPlayerChartRecord Placement(Chart chart, double rating, int place = 3) =>
        new(chart.Id, place, null, 990_000, rating);

    private static OfficialPlayerProfileRecord ProfileWith(IReadOnlyList<OfficialPlayerChartRecord> placements,
        params OfficialPlayerPoolRecord[] pools) =>
        new(Player(9, "NIMBUS9"), null, 17903.40m, 8, null, placements.Count, 0, 1, 0,
            new[] { new OfficialPlayerHistoryPoint(Week2, 17903.40m, 8, placements.Count) }, placements,
            Pools: pools);

    private async Task<IRenderedComponent<HubPlayers>> RenderPlayer(MixEnum mix, OfficialPlayerProfileRecord profile,
        IDictionary<Guid, Chart> charts)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "NIMBUS9" });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        var cut = RenderComponent<HubPlayers>(p => p.Add(x => x.Mix, mix).Add(x => x.Charts, charts));
        await cut.InvokeAsync(() => cut.Instance.SelectPlayer("NIMBUS9"));
        return cut;
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-012")]
    public async Task PlayersShowTheTop50WithABoardSelectWhereTheSnapshotSplitsItsBoard()
    {
        var single = MakeChart("Single Song", ChartType.Single, 24);
        var doubles = MakeChart("Double Song", ChartType.Double, 24);
        var cut = await RenderPlayer(MixEnum.Phoenix2,
            ProfileWith(new[] { Placement(single, 380), Placement(doubles, 390) },
                new OfficialPlayerPoolRecord("All", 17903.40m, true),
                new OfficialPlayerPoolRecord("Singles", 9000m, true),
                new OfficialPlayerPoolRecord("Doubles", 8900m, true)),
            new Dictionary<Guid, Chart> { [single.Id] = single, [doubles.Id] = doubles });

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".olb-player-top50 .tier-chart-card").Count));
        Assert.Equal(new[] { "All", "Singles", "Doubles" },
            cut.FindComponents<MudSelectItem<string>>().Select(i => i.Instance.Value!).ToArray());
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-012")]
    public async Task PlayersOnAOneBoardMixOfferNoBoardSelect()
    {
        var chart = MakeChart("Single Song", ChartType.Single, 24);
        var cut = await RenderPlayer(MixEnum.Phoenix,
            ProfileWith(new[] { Placement(chart, 380) }, new OfficialPlayerPoolRecord("All", 900m, true)),
            new Dictionary<Guid, Chart> { [chart.Id] = chart });

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".olb-player-top50 .tier-chart-card")));
        Assert.Empty(cut.FindComponents<MudSelect<string>>());
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-012")]
    public async Task APlayerWithOnlyCoOpRowsHasNoTop50Section()
    {
        var coop = MakeChart("Co-op Song", ChartType.CoOp, 3);
        var cut = await RenderPlayer(MixEnum.Phoenix2,
            ProfileWith(new[] { Placement(coop, 120) },
                new OfficialPlayerPoolRecord("All", null, false),
                new OfficialPlayerPoolRecord("Singles", null, false),
                new OfficialPlayerPoolRecord("Doubles", null, false)),
            new Dictionary<Guid, Chart> { [coop.Id] = coop });

        cut.WaitForAssertion(() => Assert.Contains("Co-op Song", cut.Find(".olb-board-table").TextContent));
        Assert.Empty(cut.FindAll(".olb-player-top50"));
        Assert.Empty(cut.FindComponents<MudSelect<string>>());
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-012")]
    public async Task ABoardThePlayerHoldsNoChartsOnIsGreyedOut()
    {
        var doubles = MakeChart("Double Song", ChartType.Double, 24);
        var cut = await RenderPlayer(MixEnum.Phoenix2,
            ProfileWith(new[] { Placement(doubles, 390) },
                new OfficialPlayerPoolRecord("All", null, false),
                new OfficialPlayerPoolRecord("Singles", null, false),
                new OfficialPlayerPoolRecord("Doubles", null, false)),
            new Dictionary<Guid, Chart> { [doubles.Id] = doubles });

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".olb-player-top50 .tier-chart-card")));
        var disabled = cut.FindComponents<MudSelectItem<string>>()
            .ToDictionary(i => i.Instance.Value!, i => i.Instance.Disabled);
        Assert.False(disabled["All"]);
        Assert.True(disabled["Singles"]);
        Assert.False(disabled["Doubles"]);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "OPLAYER-014")]
    [Trait("Verifies", "RANKINGS-008")]
    public async Task APlayersTop50CardOpensChartDetailsOnTheOfficialBoard()
    {
        var chart = MakeChart("1948", ChartType.Double, 29);
        var cut = await RenderPlayer(MixEnum.Phoenix2,
            ProfileWith(new[] { Placement(chart, 400) }, new OfficialPlayerPoolRecord("All", 400m, true)),
            new Dictionary<Guid, Chart> { [chart.Id] = chart });
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".olb-player-top50 .tier-chart-card-compact")));

        await cut.Find(".olb-player-top50 .tier-chart-card-compact").ClickAsync(new MouseEventArgs());

        Assert.True(Details(cut).Visible);
        Assert.Equal(chart.Id, Details(cut).Chart!.Id);
        Assert.Equal(ChartLeaderboardScopes.LeaderboardScope.Official, Details(cut).BoardScope);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "OPLAYER-014")]
    public async Task APlayersPlacementOpensChartDetailsOnTheOfficialBoard()
    {
        var chart = MakeChart("1948", ChartType.Double, 29);
        var cut = await RenderPlayer(MixEnum.Phoenix2,
            ProfileWith(new[] { Placement(chart, 400) }, new OfficialPlayerPoolRecord("All", 400m, true)),
            new Dictionary<Guid, Chart> { [chart.Id] = chart });
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".olb-board-table a")));

        await cut.FindAll(".olb-board-table a").First(a => a.TextContent.Contains("1948"))
            .ClickAsync(new MouseEventArgs());

        Assert.True(Details(cut).Visible);
        Assert.Equal(chart.Id, Details(cut).Chart!.Id);
        Assert.Equal(ChartLeaderboardScopes.LeaderboardScope.Official, Details(cut).BoardScope);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-008")]
    public void TheTop50IsTheBoardsOwnPoolByComputedRating()
    {
        var single = MakeChart("Single Song", ChartType.Single, 24);
        var doubles = MakeChart("Double Song", ChartType.Double, 24);
        var coop = MakeChart("Co-op Song", ChartType.CoOp, 3);
        var performance = MakeChart("Performance Song", ChartType.SinglePerformance, 24);
        var profile = ProfileWith(new[]
            {
                Placement(single, 380), Placement(doubles, 390), Placement(coop, 120), Placement(performance, 0)
            },
            new OfficialPlayerPoolRecord("All", null, true));
        var charts = new Dictionary<Guid, Chart>
        {
            [single.Id] = single, [doubles.Id] = doubles, [coop.Id] = coop, [performance.Id] = performance
        };

        Guid[] Cards(string board) =>
            RenderComponent<HubRankingsTopCharts>(p => p
                    .Add(x => x.Profile, profile)
                    .Add(x => x.TypeFilter, board)
                    .Add(x => x.Charts, charts))
                .FindComponents<TierListChartCard>().Select(c => c.Instance.Chart.Id).ToArray();

        Assert.Equal(new[] { single.Id }, Cards("Singles"));
        Assert.Equal(new[] { doubles.Id }, Cards("Doubles"));
        Assert.Equal(new[] { coop.Id }, Cards("CoOp"));
        Assert.Equal(new[] { doubles.Id, single.Id }, Cards("All"));
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-013")]
    [Trait("Verifies", "RANKINGS-009")]
    public void TheTop50SaysWhenTheChartBoardsCannotBeThePlayersWholeFifty()
    {
        var single = MakeChart("Single Song", ChartType.Single, 24);
        var doubles = MakeChart("Double Song", ChartType.Double, 24);
        var charts = new Dictionary<Guid, Chart> { [single.Id] = single, [doubles.Id] = doubles };
        var placements = new[] { Placement(single, 380), Placement(doubles, 390) };

        IRenderedComponent<HubRankingsTopCharts> TopCharts(string board, params OfficialPlayerPoolRecord[] pools) =>
            RenderComponent<HubRankingsTopCharts>(p => p
                .Add(x => x.Profile, ProfileWith(placements, pools))
                .Add(x => x.TypeFilter, board)
                .Add(x => x.Charts, charts));

        var shortAll = TopCharts("All", new OfficialPlayerPoolRecord("All", 18_000m, false),
            new OfficialPlayerPoolRecord("Singles", 9_000m, true));
        Assert.Contains("Only 2 of this player's charts are on the chart boards",
            shortAll.Find("[data-testid='olb-top50-short']").TextContent);
        Assert.Empty(TopCharts("Singles", new OfficialPlayerPoolRecord("All", 18_000m, false),
            new OfficialPlayerPoolRecord("Singles", 9_000m, true)).FindAll("[data-testid='olb-top50-short']"));
        Assert.Empty(TopCharts("All", new OfficialPlayerPoolRecord("All", 770m, true))
            .FindAll("[data-testid='olb-top50-short']"));
    }

    private IRenderedComponent<HubRankingsTopCharts> TopFifty(string board, IDictionary<Guid, Chart> charts,
        params OfficialPlayerChartRecord[] placements) =>
        RenderComponent<HubRankingsTopCharts>(p => p
            .Add(x => x.Profile, ProfileWith(placements, new OfficialPlayerPoolRecord("All", null, true)))
            .Add(x => x.TypeFilter, board)
            .Add(x => x.Charts, charts));

    [Fact]
    [Trait("Verifies", "RANKINGS-008")]
    public void TheTop50IsCompactCardsWithTheGradeInOneCornerAndTheValueInTheOther()
    {
        var chart = MakeChart("1948", ChartType.Double, 29);

        var cut = TopFifty("All", new Dictionary<Guid, Chart> { [chart.Id] = chart }, Placement(chart, 389.62));

        var card = cut.Find(".tier-chart-card-compact");
        var label = card.GetAttribute("aria-label");
        Assert.Contains("1948", label);
        Assert.Contains("990,000", label);
        Assert.NotNull(card.QuerySelector(".tier-chart-card-corner-start.pmb-corner-gain img"));
        Assert.Equal("390", card.QuerySelector(".tier-chart-card-compact-grade.tier-chart-card-corner")!
            .TextContent.Trim());
        Assert.Equal("390 · 990,000", cut.FindComponent<TierListChartCard>().Instance.TooltipNote);
        Assert.Empty(cut.FindAll(".tier-chart-card-pass"));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-008")]
    public void TheTop50IsBandedByValueIntoNamedSectionsThatDoNotFold()
    {
        var single = MakeChart("Single Song", ChartType.Single, 24);
        var doubles = MakeChart("Double Song", ChartType.Double, 24);

        var cut = TopFifty("All", new Dictionary<Guid, Chart> { [single.Id] = single, [doubles.Id] = doubles },
            Placement(single, 380), Placement(doubles, 390));

        Assert.Equal(new[] { "Very High", "Low" },
            cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.Equal("D24", cut.Find("[data-testid='olb-top50-section-VeryEasy'] img.difficulty-bubble")
            .GetAttribute("alt"));
        Assert.Equal("S24", cut.Find("[data-testid='olb-top50-section-Hard'] img.difficulty-bubble")
            .GetAttribute("alt"));
        Assert.Equal(2, cut.FindAll(".tier-section-header.tier-section-header-static").Count);
        Assert.Empty(cut.FindAll(".tier-section-header[role]"));
        Assert.Equal(2, cut.FindAll(".tier-section-body").Count);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-008")]
    public void AChartPricedAtZeroTakesNoPlaceInTheFifty()
    {
        var single = MakeChart("Single Song", ChartType.Single, 24);
        var doubles = MakeChart("Double Song", ChartType.Double, 24);
        var unpriced = MakeChart("Unpriced Song", ChartType.Single, 24);

        var cut = TopFifty("All",
            new Dictionary<Guid, Chart> { [single.Id] = single, [doubles.Id] = doubles, [unpriced.Id] = unpriced },
            Placement(single, 380), Placement(doubles, 390), Placement(unpriced, 0));

        Assert.Equal(2, cut.FindAll(".tier-chart-card-compact").Count);
        Assert.DoesNotContain("Unpriced Song", cut.Markup);
        Assert.Equal(new[] { "Very High", "Low" },
            cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-008")]
    public void TheCoOpTop50IsOneGridOfCompactCardsWithNoSections()
    {
        var perfect = MakeChart("Co-op Perfect", ChartType.CoOp, 3);
        var ultimate = MakeChart("Co-op Ultimate", ChartType.CoOp, 2);

        var cut = TopFifty("CoOp", new Dictionary<Guid, Chart> { [perfect.Id] = perfect, [ultimate.Id] = ultimate },
            Placement(ultimate, 121.28), Placement(perfect, 121.6));

        Assert.Empty(cut.FindAll(".tier-section"));
        Assert.Equal(new[] { "122", "121" },
            cut.FindAll(".tier-chart-card-compact-grade.tier-chart-card-corner").Select(c => c.TextContent.Trim())
                .ToArray());
        Assert.Equal(2, cut.FindAll(".tier-chart-card-corner-start img").Count);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-010")]
    public void PopularityRendersTrendArrowsAndNewEntrants()
    {
        var climbing = MakeChart("Papasito", ChartType.Single, 20);
        var fresh = MakeChart("Move Like This", ChartType.Single, 18);
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OfficialPopularityRecord(climbing.Id, 1, 3, new[] { 4, 3, 1 }),
                new OfficialPopularityRecord(fresh.Id, 2, null, new[] { 2 })
            });

        var cut = RenderComponent<HubPopularity>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart>
            {
                [climbing.Id] = climbing, [fresh.Id] = fresh
            }));

        Assert.Contains("Papasito", cut.Markup);
        Assert.Contains("▲2", cut.Markup);
        Assert.Contains("olb-spark", cut.Markup);
        Assert.Contains("＊", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "POPULAR-009")]
    [Trait("Verifies", "SUPPL-002")]
    public async Task APopularityCardOpensChartDetailsOnTheWorldBoard()
    {
        var hottest = MakeChart("Papasito", ChartType.Single, 14);
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new OfficialPopularityRecord(hottest.Id, 1, 1, new[] { 1, 1 }) });
        var cut = RenderComponent<HubPopularity>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Supplemented, true)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [hottest.Id] = hottest }));

        await cut.FindAll(".olb-pop-card").First().ClickAsync(new MouseEventArgs());

        Assert.True(Details(cut).Visible);
        Assert.Equal(hottest.Id, Details(cut).Chart!.Id);
        Assert.Equal(ChartLeaderboardScopes.LeaderboardScope.World, Details(cut).BoardScope);
        Assert.True(Details(cut).BoardSupplemented);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-014")]
    public void PopularitySongsViewAggregatesByBestChart()
    {
        var single = MakeChart("Papasito", ChartType.Single, 20);
        var doubles = MakeChart("Papasito", ChartType.Double, 21);
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OfficialPopularityRecord(single.Id, 4, 5, new[] { 5, 4 }),
                new OfficialPopularityRecord(doubles.Id, 2, 2, new[] { 2, 2 })
            });
        var cut = RenderComponent<HubPopularity>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart>
            {
                [single.Id] = single, [doubles.Id] = doubles
            }));

        cut.FindAll("button").First(b => b.TextContent.Contains("Songs")).Click();

        Assert.Single(cut.FindAll(".olb-poprow"));
    }

    [Fact]
    [Trait("Verifies", "POPULAR-008")]
    [Trait("Verifies", "POPULAR-012")]
    public void PopularityHighlightsShowExtremesMoversAndTheRankedCount()
    {
        var charts = new[] { "Alpha", "Bravo", "Charlie", "Delta", "Echo" }
            .Select(name => MakeChart(name, ChartType.Single, 20)).ToArray();
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OfficialPopularityRecord(charts[0].Id, 1, 3, new[] { 3, 1 }),
                new OfficialPopularityRecord(charts[1].Id, 2, 2, new[] { 2, 2 }),
                new OfficialPopularityRecord(charts[2].Id, 3, null, new[] { 3 }),
                new OfficialPopularityRecord(charts[3].Id, 4, 1, new[] { 1, 4 }),
                new OfficialPopularityRecord(charts[4].Id, 5, 5, new[] { 5, 5 })
            });

        var cut = RenderComponent<HubPopularity>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, charts.ToDictionary(c => c.Id)));

        Assert.Contains("Hottest Charts", cut.Markup);
        Assert.Contains("Coldest Charts", cut.Markup);
        Assert.Contains("Biggest Movers", cut.Markup);
        Assert.Contains("5 charts ranked", cut.Markup);
        Assert.Contains("/ 5", cut.Markup);
        Assert.Contains("▼3", cut.Markup);
        Assert.Contains("＊ #3", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-012")]
    public async Task PopularityHighlightsOnlyRenderOnTheUnfilteredChartsView()
    {
        var s20 = MakeChart("Papasito", ChartType.Single, 20);
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new OfficialPopularityRecord(s20.Id, 1, 1, new[] { 1, 1 }) });
        var cut = RenderComponent<HubPopularity>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [s20.Id] = s20 }));
        Assert.Contains("Hottest Charts", cut.Markup);

        await cut.InvokeAsync(() => cut.Instance.SetFolder((ChartTypeCategory.Single, 20)));
        Assert.DoesNotContain("Hottest Charts", cut.Markup);

        await cut.InvokeAsync(() => cut.Instance.ClearFolder());
        await cut.FindAll("button").First(b => b.TextContent.Contains("Songs")).ClickAsync(new MouseEventArgs());
        Assert.DoesNotContain("Hottest Charts", cut.Markup);
        Assert.DoesNotContain("charts ranked", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-013")]
    public void FolderWeightSumsBoardSizeMinusPlacePerFolder()
    {
        var ranked = new[]
        {
            (MakeChart("A", ChartType.Single, 20), 10),
            (MakeChart("B", ChartType.Single, 20), 20),
            (MakeChart("C", ChartType.Single, 29), 50),
            (MakeChart("D", ChartType.Double, 20), 30)
        };

        var singles = HubPopularity.FolderWeight(ranked, ChartType.Single, 100);
        var doubles = HubPopularity.FolderWeight(ranked, ChartType.Double, 100);

        Assert.Equal(new[] { (20, 170L), (29, 50L) }, singles);
        var d = Assert.Single(doubles);
        Assert.Equal((20, 70L), d);
    }

    [Fact]
    public void FolderHeatDropsFoldersUnderTheSampleFloor()
    {
        var ranked = new[]
        {
            (MakeChart("A", ChartType.Single, 20), 10),
            (MakeChart("B", ChartType.Single, 20), 20),
            (MakeChart("Lone", ChartType.Single, 29), 500)
        };

        var floored = HubPopularity.FolderHeat(ranked, ChartType.Single, 1000, minCharts: 2);

        var only = Assert.Single(floored);
        Assert.Equal(20, only.Level);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-013")]
    public void FolderHeatIsTheMedianBoardPercentilePerLevelAndType()
    {
        var ranked = new[]
        {
            (MakeChart("A", ChartType.Single, 20), 10),
            (MakeChart("B", ChartType.Single, 20), 20),
            (MakeChart("C", ChartType.Single, 20), 400),
            (MakeChart("D", ChartType.Single, 22), 100),
            (MakeChart("E", ChartType.Single, 22), 200),
            (MakeChart("F", ChartType.Double, 20), 500)
        };

        var singles = HubPopularity.FolderHeat(ranked, ChartType.Single, 1000);
        var doubles = HubPopularity.FolderHeat(ranked, ChartType.Double, 1000);

        Assert.Equal(new[] { (20, 2.0m, 1.5m, 21.0m), (22, 15.0m, 12.5m, 17.5m) }, singles);
        var d = Assert.Single(doubles);
        Assert.Equal((20, 50.0m, 50.0m, 50.0m), d);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-011")]
    public async Task PopularityFolderFilterNarrowsTheBoardAndClearsBack()
    {
        var s20 = MakeChart("Papasito", ChartType.Single, 20);
        var d24 = MakeChart("Witch Doctor", ChartType.Double, 24);
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OfficialPopularityRecord(s20.Id, 1, 1, new[] { 1 }),
                new OfficialPopularityRecord(d24.Id, 2, 2, new[] { 2 })
            });
        var cut = RenderComponent<HubPopularity>(p => p
            .Add(x => x.Mix, MixEnum.Phoenix2)
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [s20.Id] = s20, [d24.Id] = d24 }));
        Assert.Equal(2, cut.FindAll(".olb-poprow").Count);

        await cut.InvokeAsync(() => cut.Instance.SetFolder((ChartTypeCategory.Single, 20)));

        Assert.Single(cut.FindAll(".olb-poprow"));
        Assert.Contains("Papasito", cut.Markup);
        Assert.DoesNotContain("Witch Doctor", cut.Markup);

        await cut.InvokeAsync(() => cut.Instance.ClearFolder());

        Assert.Equal(2, cut.FindAll(".olb-poprow").Count);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-010")]
    public void PlayersViewRendersProfileTilesAfterSelection()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "NIMBUS9" });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialPlayerProfileRecord(Player(9, "NIMBUS9"),
                RecapPlayerType.Competitive, 17903.40m, 8, 1, 182, 4, 1, 61,
                new[] { new OfficialPlayerHistoryPoint(Week2, 17903.40m, 8, 182) },
                Array.Empty<OfficialPlayerChartRecord>()));

        var cut = RenderComponent<HubPlayers>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));
        cut.InvokeAsync(() => cut.Instance.SelectPlayer("NIMBUS9"));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("17,903.40", cut.Markup);
            Assert.Contains("182", cut.Markup);
            Assert.Contains("Competitive", cut.Markup);
        });
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task ChartDetailsGoesThroughThePlayersTop50OrTheirPlacementsWhicheverTheChartStandsIn()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var (best, second, last) = (MakeChart("1948", ChartType.Double, 29), MakeChart("1949", ChartType.Double, 28), MakeChart("1950", ChartType.Double, 27));
        var cut = await RenderPlayer(MixEnum.Phoenix2,
            ProfileWith([Placement(last, 300, 9), Placement(second, 390, 2), Placement(best, 400, 4)], new OfficialPlayerPoolRecord("All", 400m, true)),
            new[] { best, second, last }.ToDictionary(chart => chart.Id));

        await cut.Find(".olb-player-top50 .tier-chart-card-compact").ClickAsync(new MouseEventArgs());
        Assert.Equal(["1948", "1949", "1950"], cut.Handed());

        await cut.FindAll(".olb-board-table .mud-table-sort-label")[0].ClickAsync(new MouseEventArgs());
        await cut.Find(".olb-board-table a").ClickAsync(new MouseEventArgs());
        Assert.Equal(["1949", "1948", "1950"], cut.Handed());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task ChartDetailsGoesThroughThePopularityListTheChartStandsIn()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var charts = Enumerable.Range(1, 7).Select(at => MakeChart($"Song {at}", ChartType.Single, 14)).ToArray();
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select((chart, at) => new OfficialPopularityRecord(chart.Id, at + 1, at + 1, new[] { at + 1, at + 1 })).ToArray());
        var cut = RenderComponent<HubPopularity>(p => p.Add(x => x.Mix, MixEnum.Phoenix2).Add(x => x.Charts, charts.ToDictionary(chart => chart.Id)));

        await cut.FindAll(".olb-pop-card")[1].ClickAsync(new MouseEventArgs());
        Assert.Equal(["Song 1", "Song 2", "Song 3"], cut.Handed());
        await cut.FindAll(".olb-pop-card")[^1].ClickAsync(new MouseEventArgs());
        Assert.Equal(["Song 5", "Song 6", "Song 7"], cut.Handed());
        await cut.Find(".olb-poprow a").ClickAsync(new MouseEventArgs());
        Assert.Equal(charts.Select(chart => chart.Song.Name.ToString()), cut.Handed());
    }
}
