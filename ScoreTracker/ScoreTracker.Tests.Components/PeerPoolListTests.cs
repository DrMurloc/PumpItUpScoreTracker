using System;
using System.Collections.Generic;
using System.Linq;
using Bunit;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PeerPoolListTests : ComponentTestBase
{
    public PeerPoolListTests() => this.RenderInteractive();

    [Fact]
    [Trait("Verifies", "PMBPLAY-013")]
    [Trait("Verifies", "PMBPLAY-017")]
    public void PrevalenceGroupsIntoTheLensTiersWithSlimAndPoorFolded()
    {
        var f = new Fixture()
            .Held("Staple", TierListCategory.Overrated, holders: 17, points: 550, mine: null)
            .Held("Solid", TierListCategory.Easy, holders: 8, points: 200, mine: 966_887, myRank: 20)
            .Held("Slim", TierListCategory.VeryHard, holders: 2, points: 30, mine: null)
            .Held("Poor", TierListCategory.Underrated, holders: 1, points: 3, mine: null);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Density, UiDensity.Comfortable));

        var names = cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray();
        Assert.Equal(new[] { "Staple", "Solid", "Slim", "Poor" }, names);
        Assert.Equal(2, cut.FindAll(".tier-section-body").Count);
        Assert.Empty(cut.FindAll(".tier-section-stat"));
        Assert.Empty(cut.FindAll(".tier-chart-card-corner"));
        Assert.Contains("17 of 23 peers", cut.Markup);
        Assert.Contains("In your pool #20", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-022")]
    public void TheJacketCarriesTheGainOnlyWhenTheChartPaysAndTheProjectedGradeInCompact()
    {
        var f = new Fixture()
            .Held("Pays", TierListCategory.Overrated, holders: 12, points: 500, mine: null, gain: 18.4, projected: 987_475)
            .Held("Free", TierListCategory.Overrated, holders: 10, points: 450, mine: null);

        var comfortable = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.Density, UiDensity.Comfortable));
        var corners = comfortable.FindAll(".tier-chart-card-corner");
        Assert.Single(corners);
        Assert.Contains("pmb-corner-gain", corners[0].ClassName);
        Assert.Equal("+18", corners[0].TextContent.Trim());

        var compact = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.Density, UiDensity.Compact));
        Assert.Equal(2, compact.FindAll(".tier-chart-card-compact").Count);
        Assert.Single(compact.FindAll(".tier-chart-card-compact-grade.pmb-corner-gain"));
        Assert.Single(compact.FindAll(".tier-chart-card-corner-start.pmb-corner-gain"));
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-021")]
    public void ProjectedGainsBandsThePayingChartsAndInterleavesCarriedRows()
    {
        var f = new Fixture()
            .Held("Big", TierListCategory.Overrated, holders: 12, points: 500, mine: null, gain: 18.4, projected: 987_475)
            .Held("Small", TierListCategory.Easy, holders: 5, points: 100, mine: null, gain: 3.2, projected: 975_000)
            .Held("None", TierListCategory.Medium, holders: 4, points: 60, mine: null)
            .CarriedUnheld("Further", gain: 24.4, projected: 980_127);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.GroupBy, PeerGrouping.ProjectedGains).Add(x => x.Density, UiDensity.Comfortable));

        var names = cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray();
        Assert.Equal(new[] { "+15 to +25", "+2 to +5" }, names);
        var firstBand = cut.FindAll(".tier-chart-card-name").Select(n => n.TextContent).ToArray();
        Assert.Equal(new[] { "Further", "Big", "Small" }, firstBand);
        Assert.DoesNotContain("None", cut.Markup);
        Assert.Single(cut.FindAll(".tier-chart-card-other-mix"));
        Assert.Contains("Phoenix 1:", cut.Markup);
        Assert.Contains("Staple · 12 of 23 peers", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-017")]
    public void TheGainsCutUnderPrevalenceKeepsTheTiersAndHidesYoursAloneAndTheCarriedRows()
    {
        var f = new Fixture()
            .Held("Pays", TierListCategory.Overrated, holders: 12, points: 500, mine: null, gain: 18.4, projected: 987_475)
            .Held("Free", TierListCategory.Overrated, holders: 10, points: 450, mine: null)
            .CarriedUnheld("Further", gain: 24.4, projected: 980_127)
            .Alone("Paradoxx", myRank: 3, score: 855_394);

        var whole = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.Density, UiDensity.Comfortable));
        Assert.Equal(new[] { "Staple", "Yours alone" }, whole.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.DoesNotContain("Further", whole.Markup);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.GainsOnly, true).Add(x => x.Density, UiDensity.Comfortable));
        Assert.Equal(new[] { "Staple" }, cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.DoesNotContain("Carried from Phoenix 1", cut.Markup);
        Assert.DoesNotContain("Free", cut.Markup);
        Assert.DoesNotContain("Paradoxx", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-023")]
    public void TheBorderPrecedenceIsTheTierListsPassedThenToDoThenCarried()
    {
        var f = new Fixture()
            .Held("Passed", TierListCategory.Overrated, holders: 12, points: 500, mine: 980_205, myRank: 10)
            .Held("Wanted", TierListCategory.Overrated, holders: 10, points: 450, mine: null)
            .CarriedUnheld("Further", gain: 24.4, projected: 980_127);
        var todos = new HashSet<Guid> { f.Id("Wanted"), f.Id("Further") };

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.GroupBy, PeerGrouping.ProjectedGains).Add(x => x.ShowToDo, true)
            .Add(x => x.ToDos, todos).Add(x => x.Density, UiDensity.Compact));

        Assert.Single(cut.FindAll(".tier-card-grid .tier-chart-card-todo"));
        Assert.Empty(cut.FindAll(".tier-card-grid .tier-chart-card-other-mix"));
        Assert.DoesNotContain("Passed", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-022")]
    public void TableCarriesTheColumnsAndTheWeightedSumInTheTooltip()
    {
        var f = new Fixture()
            .Held("Row", TierListCategory.Overrated, holders: 17, points: 550, mine: 966_887, myRank: 20,
                median: 985_000, gain: 10.2, projected: 985_000, percentile: 0.11);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.Density, UiDensity.Table));

        var headers = cut.FindAll("thead th").Select(h => h.TextContent.Trim()).ToArray();
        Assert.Contains("Peers", headers);
        Assert.Contains("Projected", headers);
        Assert.DoesNotContain("Peers' median", headers);
        Assert.Contains("Gain", headers);
        Assert.Contains("Better Than", headers);
        Assert.Contains("Your pool", headers);
        var row = cut.Find("tbody tr");
        Assert.Contains("17 of 23 peers", row.TextContent);
        Assert.Contains("Weighted sum: 550", row.QuerySelector("td[title]")!.GetAttribute("title"));
        Assert.Contains("11%", row.TextContent);
        Assert.Contains("In your pool #20", row.TextContent);
        Assert.Contains("tier-row-pass", row.ClassName);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-018")]
    public void RarityBandsEveryChartInReachByHowFewPeersKeepItAndFoldsTheMostKept()
    {
        var f = new Fixture().InReach(20, 21)
            .Held("Few", TierListCategory.Underrated, holders: 2, points: 40, mine: null, level: 21, scored: 9)
            .Held("Some", TierListCategory.Hard, holders: 5, points: 120, mine: null, level: 20, scored: 11)
            .Held("Many", TierListCategory.Easy, holders: 9, points: 300, mine: null, level: 21, scored: 15)
            .Held("Elsewhere", TierListCategory.Underrated, holders: 1, points: 3, mine: null, level: 23)
            .Unheld("Untouched", level: 20)
            .Unheld("Tried", level: 21, scored: 6, projected: 951_000);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.GroupBy, PeerGrouping.Rarity).Add(x => x.Density, UiDensity.Comfortable));

        Assert.Equal(new[] { "Not in anyone's PUMBILITY", "Kept by 1–10%", "Kept by 10–25%", "Kept by 25–50%" },
            cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.Equal(3, cut.FindAll(".tier-section-body").Count);
        Assert.DoesNotContain("Elsewhere", cut.Markup);
        Assert.Equal(new[] { "Untouched", "Tried", "Few", "Some" },
            cut.FindAll(".tier-chart-card-name").Select(n => n.TextContent).ToArray());
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-018")]
    public void ChartsNobodyKeepsAreAlwaysASectionApartFromTheRarestBand()
    {
        var f = new Fixture().WithPeers(200)
            .Held("OneKeeper", TierListCategory.Underrated, holders: 1, points: 3, mine: null, scored: 12)
            .Unheld("NoKeeper", scored: 7, projected: 948_000);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.GroupBy, PeerGrouping.Rarity).Add(x => x.Density, UiDensity.Comfortable));

        Assert.Equal(new[] { "Not in anyone's PUMBILITY", "Kept by 1% or fewer" },
            cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.Equal(new[] { "NoKeeper", "OneKeeper" },
            cut.FindAll(".tier-chart-card-name").Select(n => n.TextContent).ToArray());
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-018")]
    public void UnderRarityTheCaptionSaysHowManyKeepAndPlayedIt()
    {
        var f = new Fixture()
            .Held("Kept", TierListCategory.Hard, holders: 2, points: 40, mine: null, scored: 20)
            .Unheld("Nobody");

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.GroupBy, PeerGrouping.Rarity).Add(x => x.Density, UiDensity.Comfortable));

        Assert.Contains("Kept by 2 of 23 · played by 20", cut.Markup);
        Assert.Contains("Kept by 0 of 23 · played by fewer than 5", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-022")]
    public void UnderRarityTheTableCarriesKeptAndPlayedInsteadOfPeersAndBetterThan()
    {
        var f = new Fixture()
            .Held("Row", TierListCategory.Hard, holders: 2, points: 40, mine: 966_887, myRank: 20, scored: 17,
                percentile: 0.11)
            .Unheld("Nobody");

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.GroupBy, PeerGrouping.Rarity).Add(x => x.Density, UiDensity.Table));

        var headers = cut.FindAll("thead th").Select(h => h.TextContent.Trim()).ToArray();
        Assert.Contains("Kept", headers);
        Assert.Contains("Played", headers);
        Assert.DoesNotContain("Peers", headers);
        Assert.DoesNotContain("Better Than", headers);
        var row = cut.FindAll("tbody tr").Single(r => r.TextContent.Contains("Row"));
        Assert.Contains("2 of 23", row.TextContent);
        Assert.Equal("17", row.QuerySelector("td.pmb-num")!.TextContent.Trim());
        var nobody = cut.FindAll("tbody tr").Single(r => r.TextContent.Contains("Nobody"));
        Assert.Equal("under 5", nobody.QuerySelector("td.pmb-num")!.TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-019")]
    public void UnderPrevalenceTheChartsACrowdedRankingUndercountsLeaveTheirTierAndLeadTheList()
    {
        var f = new Fixture()
            .Held("Staple", TierListCategory.Overrated, holders: 17, points: 550, mine: null)
            .Held("Crowded", TierListCategory.Easy, holders: 8, points: 200, mine: null)
            .Held("AlsoCrowded", TierListCategory.Overrated, holders: 12, points: 400, mine: null)
            .Undercounted("Crowded", "AlsoCrowded");

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Density, UiDensity.Comfortable));

        Assert.Equal(new[] { "Held by more than shown", "Staple" },
            cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.Equal("2 charts the official rankings undercount", cut.Find(".tier-section-stat").TextContent);
        Assert.Equal(new[] { "AlsoCrowded", "Crowded", "Staple" },
            cut.FindAll(".tier-chart-card-name").Select(n => n.TextContent).ToArray());
        Assert.Single(cut.FindAll("[data-testid=ppl-section-HeldByMore]"));
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-019")]
    public void UnderRarityTheChartsACrowdedRankingUndercountsCloseTheListFolded()
    {
        var f = new Fixture()
            .Held("Few", TierListCategory.Underrated, holders: 2, points: 40, mine: null, scored: 9)
            .Held("Crowded", TierListCategory.Overrated, holders: 20, points: 500, mine: null, scored: 22)
            .Undercounted("Crowded");

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.GroupBy, PeerGrouping.Rarity).Add(x => x.Density, UiDensity.Comfortable));

        Assert.Equal(new[] { "Kept by 1–10%", "Held by more than shown" },
            cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
        Assert.Equal("1 chart the official rankings undercount", cut.Find(".tier-section-stat").TextContent);
        Assert.Single(cut.FindAll(".tier-section-body"));
        Assert.DoesNotContain("Crowded", cut.Find(".tier-section-body").TextContent);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-019")]
    public void ProjectedGainsHasNoSectionForUndercountedCharts()
    {
        var f = new Fixture()
            .Held("Crowded", TierListCategory.Overrated, holders: 12, points: 500, mine: null, gain: 18.4, projected: 987_475)
            .Undercounted("Crowded");

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page()).Add(x => x.Charts, f.Charts)
            .Add(x => x.Gains, f.Gains).Add(x => x.GroupBy, PeerGrouping.ProjectedGains)
            .Add(x => x.Density, UiDensity.Comfortable));

        Assert.Equal(new[] { "+15 to +25" }, cut.FindAll(".tier-section-name").Select(n => n.TextContent).ToArray());
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-023")]
    public void ThePagesBoardHandlerReachesTheScoreThatDrawsTheSourceRows()
    {
        var f = new Fixture().Held("Mine", TierListCategory.Easy, holders: 8, points: 200, mine: 966_887,
            myRank: 20);
        var chartId = f.Charts.Keys.Single();
        var standing = new PeerStanding(12, 8, 2, 0, 0, new[]
        {
            new PeerStandingSource(PeerSourceKind.Pumbility, null, null, false, false, 12, 8, 2, 0)
        }, null);

        var cut = RenderComponent<PeerPoolList>(p => p.Add(x => x.Page, f.Page())
            .Add(x => x.Charts, f.Charts).Add(x => x.Density, UiDensity.Comfortable)
            .Add(x => x.Standings, new Dictionary<Guid, PeerStanding> { [chartId] = standing })
            .Add(x => x.OnOpenBoard, _ => { }));

        Assert.True(cut.FindComponent<ScoreTracker.Web.Components.PeerScore>().Instance.OnOpenBoard.HasDelegate);
    }

    private sealed class Fixture
    {
        private readonly List<PeerPoolEntry> _entries = new();
        private readonly List<PeerPoolEntry> _unheld = new();
        private int _peers = 23;
        private IReadOnlyList<int> _levels = new[] { 21 };
        private readonly List<PeerAloneEntry> _alone = new();
        private readonly Dictionary<Guid, PumbilityTarget> _gains = new();
        private readonly Dictionary<string, Guid> _ids = new();

        public Dictionary<Guid, Chart> Charts { get; } = new();

        public IReadOnlyDictionary<Guid, PumbilityTarget> Gains => _gains;

        public Guid Id(string name) => _ids[name];

        public Fixture Held(string name, TierListCategory tier, int holders, int points, int? mine, int? myRank = null,
            int? median = null, double? gain = null, int? projected = null, double? percentile = null, int level = 21,
            int? scored = null)
        {
            var chart = NewChart(name, level);
            _entries.Add(new PeerPoolEntry(chart.Id, ChartType.Single, holders, _peers, points, tier, _entries.Count,
                scored ?? holders, myRank, mine, mine == null ? null : PhoenixPlate.MarvelousGame, percentile, median));
            if (gain is { } g)
                _gains[chart.Id] = new PumbilityTarget(chart.Id, projected ?? 980_000, g, mine, false, null);
            return this;
        }

        public Fixture CarriedUnheld(string name, double gain, int projected)
        {
            var chart = NewChart(name);
            _gains[chart.Id] = new PumbilityTarget(chart.Id, projected, gain, null, false, null, TargetSource.Phoenix1);
            return this;
        }

        public Fixture Alone(string name, int myRank, int score)
        {
            var chart = NewChart(name);
            _alone.Add(new PeerAloneEntry(chart.Id, ChartType.Single, myRank, score, PhoenixPlate.RoughGame, 300));
            return this;
        }

        public Fixture Unheld(string name, int level = 21, int scored = 0, int? mine = null, int? projected = null)
        {
            var chart = NewChart(name, level);
            _unheld.Add(new PeerPoolEntry(chart.Id, ChartType.Single, 0, _peers, 0, TierListCategory.Unrecorded, 0,
                scored, null, mine, mine == null ? null : PhoenixPlate.MarvelousGame, null, projected));
            return this;
        }

        public Fixture WithPeers(int peers)
        {
            _peers = peers;
            return this;
        }

        public Fixture InReach(params int[] levels)
        {
            _levels = levels;
            return this;
        }

        public Fixture Undercounted(params string[] names)
        {
            foreach (var name in names) _undercounted.Add(_ids[name]);
            return this;
        }

        private readonly HashSet<Guid> _undercounted = new();

        public PumbilityPeersPageRecord Page()
        {
            return new PumbilityPeersPageRecord(MixEnum.Phoenix2, ChartType.Single,
                new Dictionary<ChartType, PeerGroup> { [ChartType.Single] = PeerGroup.Pumbility(17_609.59, 23, 50) },
                _entries, _alone, Array.Empty<PeerRosterEntry>(), 0, null, _unheld,
                new Dictionary<ChartType, IReadOnlyList<int>> { [ChartType.Single] = _levels }, _undercounted);
        }

        private Chart NewChart(string name, int level = 21)
        {
            var chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix2,
                new Song(name, SongType.Arcade, new Uri("https://piu.test/i.png"), TimeSpan.FromMinutes(2), "Artist", 180),
                ChartType.Single, level, MixEnum.Phoenix2, null, null);
            Charts[chart.Id] = chart;
            _ids[name] = chart.Id;
            return chart;
        }
    }
}
