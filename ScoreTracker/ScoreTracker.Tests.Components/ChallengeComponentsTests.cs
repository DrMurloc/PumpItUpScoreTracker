using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.Web.Components.Challenges;
using ScoreTracker.Web.Enums;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChallengeComponentsTests : ComponentTestBase
{
    public ChallengeComponentsTests()
    {
        Services.AddSingleton(Mock.Of<IUserRepository>());
        this.RenderInteractive();
    }

    private static string RowFaces(string row) =>
        $"{row} img.user-label-avatar, {row} img.challenge-avatar";

    private static Chart MakeChart(string name = "District 1", ChartType type = ChartType.Single, int level = 20) =>
        new(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(name, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)),
            type, level, MixEnum.Phoenix, null, 900);

    private static User MakeUser(string name = "HYNIX") =>
        new(Guid.NewGuid(), Name.From(name), true, null, new Uri("https://piu.test/a.png"), Name.From("KR"));

    private static WeeklyTournamentEntry Entry(Guid chartId, Guid userId, int score) =>
        new(userId, chartId, score, PhoenixPlate.SuperbGame, false, null, 18.0);

    [Fact]
    [Trait("Verifies", "DAILY-009")]
    public void DailyRailCardShowsTheMidnightEmptyStateWithoutABoard()
    {
        var cut = RenderComponent<DailyStepRailCard>(p => p
            .Add(x => x.View, null)
            .Add(x => x.Chart, null));

        Assert.Contains("posts at midnight", cut.Markup);
        Assert.Empty(cut.FindAll(".challenge-lb-row"));
    }

    [Fact]
    [Trait("Verifies", "DAILY-009")]
    public void DailyRailCardWearsTheLimboTreatmentOnLimboDays()
    {
        var chart = MakeChart("Butterfly", ChartType.Single, 3);
        var board = new DailyStepBoard(chart.Id, DateTimeOffset.UtcNow, IsLimbo: true, DateTimeOffset.UtcNow.AddHours(6));
        var view = new DailyStepBoardView(board, new[] { DailyRow(1, chart.Id, 610_000) }, null);

        var cut = RenderComponent<DailyStepRailCard>(p => p
            .Add(x => x.View, view).Add(x => x.Chart, chart).Add(x => x.IsLoggedIn, false));

        Assert.Single(cut.FindAll(".challenge-railcard.limbo"));
        Assert.Contains("lowest pass wins", cut.Markup);
    }

    private static DailyStepBoardRow DailyRow(int place, Guid chartId, int score, User? player = null) =>
        new(place, player ?? MakeUser(), new DailyStepEntry((player ?? MakeUser()).Id, chartId, score,
            PhoenixPlate.SuperbGame, false, 18, ChallengeEntrySource.Official));

    private static string[] RailLines(IRenderedFragment card) => card
        .FindAll(".challenge-lb > .challenge-lb-row, .challenge-lb > .leaderboard-gap")
        .Select(e => e.QuerySelector(".challenge-lb-place") is { } place
            ? (e.ClassList.Contains("mine") ? "you " : "") + place.TextContent.Trim()
            : e.TextContent.Trim())
        .ToArray();

    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 7, new[] { "1", "2", "3", "4", "5", "1 more", "you 7" })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 6, new[] { "1", "2", "3", "4", "5", "you 6" })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 5, 7, 8, 9 }, 7, new[] { "1", "2", "3", "4", "5", "1 more", "you 7" })]
    [InlineData(new[] { 1, 1, 1, 1, 1, 6, 7, 8, 9 }, 6, new[] { "1", "1", "1", "1", "1", "you 6" })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 3, new[] { "1", "2", "you 3", "4", "5" })]
    [Trait("Verifies", "DAILY-009")]
    public void DailyRailCardSaysHowManyStandBetweenFifthAndYou(int[] places, int mine, string[] lines)
    {
        var chart = MakeChart();
        var me = MakeUser("ME");
        var board = new DailyStepBoard(chart.Id, DateTimeOffset.UtcNow, false, DateTimeOffset.UtcNow.AddHours(6));
        var rows = places.Select(p => DailyRow(p, chart.Id, 999_000 - p * 1000, p == mine ? me : null)).ToArray();
        var view = new DailyStepBoardView(board, rows, rows.Single(r => r.Player == me));

        var cut = RenderComponent<DailyStepRailCard>(p => p
            .Add(x => x.View, view).Add(x => x.Chart, chart)
            .Add(x => x.IsLoggedIn, true).Add(x => x.UserId, me.Id));

        Assert.Equal(lines, RailLines(cut));
        Assert.Contains("9 on board", cut.Find(".challenge-railfoot").TextContent);
        Assert.DoesNotContain("Your standing", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "DAILY-007")]
    [Trait("Verifies", "DAILY-009")]
    public void DailyRailCardWearsTheWidgetIconPair()
    {
        var chart = MakeChart();
        var board = new DailyStepBoard(chart.Id, DateTimeOffset.UtcNow, false, DateTimeOffset.UtcNow.AddHours(6));
        var view = new DailyStepBoardView(board, new[] { DailyRow(1, chart.Id, 990_000) }, null);

        var cut = RenderComponent<DailyStepRailCard>(p => p
            .Add(x => x.View, view).Add(x => x.Chart, chart).Add(x => x.IsLoggedIn, true));

        Assert.Single(cut.FindAll("button.challenge-iconbtn.rec[data-challenge-record]"));
        Assert.Single(cut.FindAll("button.challenge-iconbtn.tro[data-challenge-board]"));
        Assert.Single(cut.FindAll(RowFaces(".challenge-lb-row")));
    }

    [Fact]
    public void DailyRailCardPaintsFirstPlaceTheTopOfTheRamp()
    {
        var chart = MakeChart();
        var day = new DateTimeOffset(2026, 10, 3, 0, 0, 0, TimeSpan.Zero);
        var board = new DailyStepBoard(chart.Id, day, false, day.AddHours(6));
        var view = new DailyStepBoardView(board,
            new[] { DailyRow(1, chart.Id, 990_000), DailyRow(2, chart.Id, 980_000) }, null);

        var cut = RenderComponent<DailyStepRailCard>(p => p
            .Add(x => x.View, view).Add(x => x.Chart, chart).Add(x => x.IsLoggedIn, false));

        Assert.Contains("--rarity-prism", cut.FindAll(".challenge-lb-place")[0].GetAttribute("style"));
    }

    private static MonthlyLeaderboardRow MonthlyRow(int place, User player, double total,
        double competitiveLevel = 21.4) =>
        new(place, player, total, Array.Empty<MonthlyEntry>(), Array.Empty<MonthlyEntry>(), competitiveLevel);

    [Fact]
    public void MonthlyRailCardPaintsFirstPlaceTheTopOfTheRamp()
    {
        var view = new MonthlyLeaderboardView(new[]
        {
            MonthlyRow(1, MakeUser(), 3137),
            MonthlyRow(2, MakeUser("PIUPRO"), 2489)
        }, 1, 4, null, null);

        var cut = RenderComponent<MonthlyRailCard>(p => p
            .Add(x => x.Boards, new[] { new MonthlyRailBoard(null, view) }));

        Assert.Contains("--rarity-prism", cut.FindAll(".challenge-lb-place")[0].GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-015")]
    [Trait("Verifies", "WEEKLY-020")]
    public void MonthlyRailCardRendersAllFourBoardsWithOnlyTheActiveVisible()
    {
        var view = new MonthlyLeaderboardView(new[] { MonthlyRow(1, MakeUser(), 3137) }, 1, 4, null, null);
        var boards = new[]
        {
            new MonthlyRailBoard(null, view),
            new MonthlyRailBoard(ChartType.Single, view),
            new MonthlyRailBoard(ChartType.Double, view),
            new MonthlyRailBoard(ChartType.CoOp, view)
        };

        var cut = RenderComponent<MonthlyRailCard>(p => p
            .Add(x => x.Boards, boards).Add(x => x.ActiveType, ChartType.Single));

        Assert.Equal(4, cut.FindAll(".challenge-mboard").Count);
        Assert.Single(cut.FindAll(".challenge-mboard:not([hidden])"));
        Assert.Equal(4, cut.FindAll(".challenge-seg-btn").Count);
        var active = Assert.Single(cut.FindAll(".challenge-seg-btn.on"));
        Assert.Equal("Single", active.GetAttribute("data-mtype"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-015")]
    public void MonthlyRailRowsCarryAvatarCompetitiveLevelAndTotal()
    {
        var me = MakeUser("ME");
        var view = new MonthlyLeaderboardView(new[]
        {
            MonthlyRow(1, MakeUser(), 3137, 21.86),
            MonthlyRow(2, me, 2489, 20.61)
        }, 1, 4, null, null);

        var cut = RenderComponent<MonthlyRailCard>(p => p
            .Add(x => x.Boards, new[] { new MonthlyRailBoard(null, view) })
            .Add(x => x.UserId, me.Id));

        Assert.Equal(2, cut.FindAll(RowFaces(".challenge-lb-row")).Count);
        Assert.Contains("21.86", cut.Markup);
        Assert.Contains("3,137", cut.Markup);
        Assert.Single(cut.FindAll(".challenge-lb-row.mine"));
    }

    [Theory]
    [InlineData(34, "13 more")]
    [InlineData(22, "1 more")]
    [InlineData(21, null)]
    [Trait("Verifies", "WEEKLY-015")]
    public void MonthlyRailCardSaysHowManyStandBetweenTwentiethAndYou(int mine, string? line)
    {
        var me = MakeUser("ME");
        var view = new MonthlyLeaderboardView(Enumerable.Range(1, 40)
            .Select(p => MonthlyRow(p, p == mine ? me : MakeUser(), 5000 - p * 10)).ToArray(), 2, 8, null, null);

        var cut = RenderComponent<MonthlyRailCard>(p => p
            .Add(x => x.Boards, new[] { new MonthlyRailBoard(null, view) })
            .Add(x => x.UserId, me.Id));

        var topTwenty = Enumerable.Range(1, 20).Select(p => p.ToString());
        Assert.Equal(topTwenty.Concat(line == null ? [] : [line]).Append($"you {mine}"), RailLines(cut));
        Assert.DoesNotContain("Your standing", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-015")]
    public void MonthlyDialogStickersCarryNoSongNamesOnlyTooltips()
    {
        var chart = MakeChart("Secret Song");
        var player = new User(Guid.NewGuid(), Name.From("Archi"), true, null,
            new Uri("https://piu.test/a.png"), null);
        var entry = new MonthlyEntry(chart.Id, 992_410, PhoenixPlate.SuperbGame, false, 824);
        var view = new MonthlyLeaderboardView(new[]
        {
            new MonthlyLeaderboardRow(1, player, 3137, new[] { entry }, new[] { entry }, 21.86)
        }, 1, 4, null, null);

        var cut = Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<MonthlyBoardDialog>(1);
            builder.AddComponentParameter(2, nameof(MonthlyBoardDialog.Visible), true);
            builder.AddComponentParameter(3, nameof(MonthlyBoardDialog.View), view);
            builder.AddComponentParameter(4, nameof(MonthlyBoardDialog.Charts),
                (IReadOnlyDictionary<Guid, Chart>)new Dictionary<Guid, Chart> { [chart.Id] = chart });
            builder.CloseComponent();
        });

        cut.WaitForAssertion(() =>
        {
            var sticker = cut.Find(".challenge-stik");
            Assert.Contains("Secret Song", sticker.GetAttribute("title"));
            Assert.DoesNotContain("Secret Song", sticker.QuerySelector(".challenge-stik-line")!.TextContent);
            Assert.Contains("824", sticker.TextContent);
            Assert.Contains("21.86", cut.Markup);
            Assert.Equal(4, cut.FindAll(".challenge-seg-btn").Count);
        });
    }

    private static WeeklyBoardChartSummary Summary(Chart chart, bool suggested, WeeklyBoardRow? mine)
    {
        var top = new WeeklyBoardRow(1, MakeUser(), Entry(chart.Id, Guid.NewGuid(), 990_000),
            ChallengeEntrySource.Official);
        return new WeeklyBoardChartSummary(chart.Id, DateTimeOffset.UtcNow.AddDays(3), 12,
            new[] { top }, mine, suggested, new[] { top }, 12);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void WeeklyGridRendersTheDensityVariantItIsGiven()
    {
        var chart = MakeChart();
        var view = new[] { Summary(chart, suggested: true, mine: null) };

        var cut = RenderComponent<WeeklyBoardGrid>(p => p
            .Add(x => x.Summaries, view).Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart })
            .Add(x => x.Density, UiDensity.Table).Add(x => x.IsLoggedIn, false));

        Assert.Equal("Table", cut.Find(".challenge-grid").GetAttribute("data-density"));
        Assert.Contains("on", cut.Find("[data-den=\"Table\"]").GetAttribute("class"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    [Trait("Verifies", "WEEKLY-013")]
    public void WeeklyCardMarksSuggestedWithTheBorderAttributeAndShowsTheUnplayedDash()
    {
        var chart = MakeChart();
        var view = new[] { Summary(chart, suggested: true, mine: null) };

        var cut = RenderComponent<WeeklyBoardGrid>(p => p
            .Add(x => x.Summaries, view).Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart })
            .Add(x => x.Density, UiDensity.Comfortable).Add(x => x.IsLoggedIn, true));

        Assert.Equal("true", cut.Find(".challenge-card").GetAttribute("data-suggested"));
        var unplayed = cut.Find(".challenge-card-line.unplayed");
        Assert.Equal("—", unplayed.TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-011")]
    public void WeeklyCardShipsBothWorldsOnItsRows()
    {
        var chart = MakeChart();
        var sandbagger = new WeeklyBoardRow(1, MakeUser("SBAG"), Entry(chart.Id, Guid.NewGuid(), 995_000),
            ChallengeEntrySource.Official, WasWithinRange: false, InRangePlace: null);
        var second = new WeeklyBoardRow(2, MakeUser("REAL"), Entry(chart.Id, Guid.NewGuid(), 970_000),
            ChallengeEntrySource.Official, WasWithinRange: true, InRangePlace: 1);
        var third = new WeeklyBoardRow(3, MakeUser("ALSO"), Entry(chart.Id, Guid.NewGuid(), 960_000),
            ChallengeEntrySource.Official, WasWithinRange: true, InRangePlace: 2);
        var summary = new WeeklyBoardChartSummary(chart.Id, DateTimeOffset.UtcNow.AddDays(3), 3,
            new[] { sandbagger, second, third }, null, false, new[] { second, third }, 2);

        var cut = RenderComponent<WeeklyBoardGrid>(p => p
            .Add(x => x.Summaries, new[] { summary })
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart })
            .Add(x => x.IsLoggedIn, false));

        var lines = cut.FindAll(".challenge-card-line");
        Assert.Equal(3, lines.Count);
        var sand = lines.Single(l => l.GetAttribute("data-inrange") == "false");
        Assert.DoesNotContain("w-r", sand.GetAttribute("class"));
        Assert.Contains("—", sand.QuerySelector(".challenge-lb-place.cr")!.TextContent);
        var real = lines.First(l => l.TextContent.Contains("REAL"));
        Assert.Contains("w-o", real.GetAttribute("class"));
        Assert.Contains("w-r", real.GetAttribute("class"));
        Assert.Equal("#2", real.QuerySelector(".challenge-lb-place.co")!.TextContent.Trim());
        Assert.Equal("#1", real.QuerySelector(".challenge-lb-place.cr")!.TextContent.Trim());
        Assert.Equal(3, cut.FindAll(RowFaces(".challenge-card-line")).Count);
        Assert.Single(cut.FindAll(".challenge-card-foot .challenge-iconbtn.tro[data-challenge-board]"));
    }

    private const double InTheBand = 20.6;
    private const double AboveTheBand = 24.1;

    private IRenderedFragment WeeklyCard(int mine, params (int Score, double Level)[] board)
    {
        var chart = MakeChart(level: 20);
        var entries = board.Select(e =>
            new WeeklyTournamentEntry(Guid.NewGuid(), chart.Id, e.Score, null, false, null, e.Level)).ToArray();
        var everyone = WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries).ToArray();
        var band = WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries.Where(e =>
            WeeklyChartSuggestionPolicy.IsWithinRange(chart, e.CompetitiveLevel))).ToArray();
        var rows = everyone.Select(r => new WeeklyBoardRow(r.Item1, MakeUser(), r.Item2,
            ChallengeEntrySource.Official, band.Any(b => b.Item2 == r.Item2),
            band.Where(b => b.Item2 == r.Item2).Select(b => (int?)b.Item1).FirstOrDefault())).ToArray();
        var summary = new WeeklyBoardChartSummary(chart.Id, DateTimeOffset.UtcNow.AddDays(3), rows.Length,
            rows.Take(3).ToArray(), rows[mine], false,
            rows.Where(r => r.WasWithinRange).Take(3).ToArray(), band.Length);

        return RenderComponent<WeeklyBoardGrid>(p => p
            .Add(x => x.Summaries, new[] { summary })
            .Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart })
            .Add(x => x.IsLoggedIn, true).Add(x => x.UserId, rows[mine].Entry.UserId));
    }

    private static string[] WeeklyLines(IRenderedFragment card, bool relevantPlayers)
    {
        var (row, mode) = relevantPlayers ? ("w-r", "cr") : ("w-o", "co");
        return card.FindAll($".challenge-card-line.{row}, .leaderboard-gap.{mode}")
            .Select(e => e.QuerySelector($".challenge-lb-place.{mode}") is { } place
                ? (e.ClassList.Contains("mine") ? "you " : "") + place.TextContent.Trim()
                : e.TextContent.Trim())
            .ToArray();
    }

    private static (int Score, double Level)[] FourteenApart(params int[] aboveTheBand) => Enumerable.Range(1, 14)
        .Select(p => (995_000 - p * 4_000, aboveTheBand.Contains(p) ? AboveTheBand : InTheBand)).ToArray();

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void WeeklyCardSaysHowManyStandBetweenThirdAndTenth()
    {
        var cut = WeeklyCard(mine: 9, FourteenApart());

        Assert.Equal(new[] { "#1", "#2", "#3", "6 more", "you #10" }, WeeklyLines(cut, relevantPlayers: false));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void WeeklyCardPutsFourthStraightUnderThird()
    {
        var cut = WeeklyCard(mine: 3, FourteenApart());

        Assert.Equal(new[] { "#1", "#2", "#3", "you #4" }, WeeklyLines(cut, relevantPlayers: false));
        Assert.Empty(cut.FindAll(".leaderboard-gap"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void SharingThirdPlaceLeavesNobodyOut()
    {
        var cut = WeeklyCard(mine: 3, (1_000_000, InTheBand), (992_080, InTheBand), (987_289, InTheBand),
            (987_289, InTheBand), (980_352, InTheBand));

        Assert.Equal(new[] { "#1", "#2", "#3", "you #3" }, WeeklyLines(cut, relevantPlayers: false));
        Assert.Empty(cut.FindAll(".leaderboard-gap"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void ASecondThirdPlaceAlreadyOnTheCardIsNotLeftOut()
    {
        var cut = WeeklyCard(mine: 4, (994_997, AboveTheBand), (994_627, AboveTheBand), (994_024, InTheBand),
            (994_024, InTheBand), (991_136, InTheBand));

        Assert.Equal(new[] { "#1", "#2", "#3", "#3", "you #5" }, WeeklyLines(cut, relevantPlayers: false));
        Assert.Empty(cut.FindAll(".leaderboard-gap"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void ASecondThirdPlaceMissingFromTheCardIsCounted()
    {
        var cut = WeeklyCard(mine: 4, (965_444, InTheBand), (952_525, InTheBand), (930_523, AboveTheBand),
            (930_523, AboveTheBand), (918_757, AboveTheBand));

        Assert.Equal(new[] { "#1", "#2", "#3", "1 more", "you #5" }, WeeklyLines(cut, relevantPlayers: false));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void WithRelevantPlayersTheLineCountsOnlyTheBand()
    {
        var cut = WeeklyCard(mine: 9, FourteenApart(aboveTheBand: [1, 3, 7]));

        Assert.Equal(new[] { "#1", "#2", "#3", "3 more", "you #7" }, WeeklyLines(cut, relevantPlayers: true));
        Assert.Equal(new[] { "#1", "#2", "#3", "6 more", "you #10" }, WeeklyLines(cut, relevantPlayers: false));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void OutsideTheBandRelevantPlayersDrawsNoLine()
    {
        var cut = WeeklyCard(mine: 9, FourteenApart(aboveTheBand: [1, 10]));

        Assert.Equal(new[] { "#1", "#2", "#3", "you —" }, WeeklyLines(cut, relevantPlayers: true));
        Assert.Equal(new[] { "#1", "#2", "#3", "6 more", "you #10" }, WeeklyLines(cut, relevantPlayers: false));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-010")]
    public void WeeklyGridEmptyStateNamesTheMondayRotation()
    {
        var cut = RenderComponent<WeeklyBoardGrid>(p => p
            .Add(x => x.Summaries, Array.Empty<WeeklyBoardChartSummary>())
            .Add(x => x.Charts, new Dictionary<Guid, Chart>()).Add(x => x.IsLoggedIn, false));

        Assert.Contains("post Monday at midnight", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-015")]
    public void MonthlyEmptyStateShowsWhenNoRows()
    {
        var view = new MonthlyLeaderboardView(Array.Empty<MonthlyLeaderboardRow>(), 1, 4, null, null);

        var cut = RenderComponent<MonthlyRailCard>(p => p
            .Add(x => x.Boards, new[]
            {
                new MonthlyRailBoard(null, view), new MonthlyRailBoard(ChartType.Single, view),
                new MonthlyRailBoard(ChartType.Double, view), new MonthlyRailBoard(ChartType.CoOp, view)
            }));

        Assert.Contains("Scores land here", cut.Markup);
        Assert.Contains("Co-Op", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "DAILY-012")]
    public void HistoryEmptyStateNamesTheAction()
    {
        var cut = RenderComponent<DailyStepHistory>(p => p
            .Add(x => x.Records, Array.Empty<DailyStepHistoryRecord>())
            .Add(x => x.Charts, new Dictionary<Guid, Chart>()));

        Assert.Contains("start your streak", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "DAILY-012")]
    public void HistoryTagsLimboDays()
    {
        var chart = MakeChart();
        var records = new[]
        {
            new DailyStepHistoryRecord(DateTimeOffset.UtcNow, chart.Id, IsLimbo: true, 2, 44,
                650_000, PhoenixPlate.RoughGame, false)
        };

        var cut = RenderComponent<DailyStepHistory>(p => p
            .Add(x => x.Records, records).Add(x => x.Charts, new Dictionary<Guid, Chart> { [chart.Id] = chart }));

        Assert.Single(cut.FindAll(".challenge-limbo-tag"));
    }

    [Fact]
    public void LegendShowsThePlateLadderOnlyForPhoenix2()
    {
        var phoenix = RenderComponent<ChallengeScoringLegend>(p => p.Add(x => x.Mix, MixEnum.Phoenix));
        Assert.DoesNotContain("Plate bonuses", phoenix.Markup);

        var phoenix2 = RenderComponent<ChallengeScoringLegend>(p => p.Add(x => x.Mix, MixEnum.Phoenix2));
        Assert.Contains("Plate bonuses", phoenix2.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, new[] { "Combined", "Singles", "Doubles", "Co-Op" })]
    [InlineData(MixEnum.Phoenix2, new[] { "Combined", "Singles", "Doubles", "Co-Op" })]
    [InlineData(MixEnum.Rise, new[] { "Combined", "Singles", "H. DOUBLE" })]
    [InlineData(MixEnum.RiseArcade, new[] { "Combined", "Singles", "Doubles" })]
    [Trait("Verifies", "WEEKLY-015")]
    public void TheMonthlyTabsAreTheMixsOwn(MixEnum mix, string[] tabs)
    {
        var view = new MonthlyLeaderboardView(Array.Empty<MonthlyLeaderboardRow>(), 1, 4, null, null);
        var boards = MonthlyRailCard.TypesFor(mix).Select(t => new MonthlyRailBoard(t, view)).ToArray();

        var cut = RenderComponent<MonthlyRailCard>(p => p.Add(x => x.Boards, boards));

        Assert.Equal(tabs, cut.FindAll(".challenge-seg-btn").Select(b => b.TextContent.Trim()).ToArray());
    }

    [Theory]
    [InlineData(MixEnum.Rise, "Double", ChartType.HalfDouble)]
    [InlineData(MixEnum.Rise, "Single", ChartType.Single)]
    [InlineData(MixEnum.Rise, "CoOp", null)]
    [InlineData(MixEnum.RiseArcade, "Double", ChartType.Double)]
    [InlineData(MixEnum.Phoenix, "Double", ChartType.Double)]
    [InlineData(MixEnum.Phoenix, "CoOp", ChartType.CoOp)]
    [InlineData(MixEnum.Phoenix, "double", null)]
    [InlineData(MixEnum.Phoenix, null, null)]
    [Trait("Verifies", "WEEKLY-015")]
    public void TheTypeParameterOpensTheMixsTabOrCombined(MixEnum mix, string? type, ChartType? expected)
    {
        Assert.Equal(expected, MonthlyRailCard.TabFor(mix, type));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-015")]
    public void RisesHalfDoubleTabAnswersToTheDoubleKey()
    {
        var view = new MonthlyLeaderboardView(Array.Empty<MonthlyLeaderboardRow>(), 1, 4, null, null);
        var boards = MonthlyRailCard.TypesFor(MixEnum.Rise).Select(t => new MonthlyRailBoard(t, view)).ToArray();

        var cut = RenderComponent<MonthlyRailCard>(p => p
            .Add(x => x.Boards, boards).Add(x => x.ActiveType, ChartType.HalfDouble));

        Assert.Equal("Double", Assert.Single(cut.FindAll(".challenge-seg-btn.on")).GetAttribute("data-mtype"));
    }
}
