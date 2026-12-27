using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Theming;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public sealed class AccountPeersAndColorsTests : AccountTestBase
{
    private static readonly Guid NorCal = Guid.NewGuid();
    private static readonly Guid Brazil = Guid.NewGuid();
    private static readonly PeerSource Rivals = new(PeerSourceKind.Rivals, null, null, false, false);
    private static readonly PeerSource Level = new(PeerSourceKind.CompetitiveLevel, null, null, false, false);
    private static readonly PeerSource Pumbility = new(PeerSourceKind.Pumbility, null, null, false, false);
    private static readonly PeerSource Club = new(PeerSourceKind.Community, NorCal, "NorCal Pump", false, false);
    private static readonly PeerSource Country = new(PeerSourceKind.Community, Brazil, "Brazil", true, false);

    private readonly List<Chart> _charts = new();
    private readonly List<RecordedPhoenixScore> _mine = new();
    private readonly Dictionary<Guid, PeerStanding> _standings = new();
    private readonly List<Guid> _rare = new();
    private readonly List<Guid> _held = new();

    public AccountPeersAndColorsTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IEnumerable<Chart>> query, CancellationToken _) => _charts.Where(chart => ((GetChartsQuery)query).ChartIds?.Contains(chart.Id) ?? true).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _mine.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _mine.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IReadOnlyDictionary<Guid, PeerStanding>> query, CancellationToken _) => _standings.Where(each => ((GetPeerStandingsQuery)query).ChartIds.Contains(each.Key)).ToDictionary());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyPeersInCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<PeersInCounts> query, CancellationToken _) => ManyPeers(((GetMyPeersInCountsQuery)query).Scores.Select(score => score.ChartId).FirstOrDefault()));
        HardmodeReader.Setup(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(() => _rare.Select(Entry).ToArray());
        HardmodeReader.Setup(h => h.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(() => _held.Select(Entry).ToArray());
    }

    private static HardmodeChartEntry Entry(Guid chart) => new(chart, ChartType.Single, 20, 1, 1, 1, 1);

    private static PeersInCounts ManyPeers(Guid chart) => new(
        new PeerSourceInCounts[] { new(Rivals, true, 6, 6, 2), new(Level, true, 1_058, 61, 0), new(Pumbility, true, 41, 37, 0), new(Club, true, 12, 12, 0), new(Country, true, 239, 239, 0) },
        new PeerCrowd[] { new(new[] { 0 }, 5), new(new[] { 0, 1 }, 1), new(new[] { 1 }, 1_057), new(new[] { 2 }, 41), new(new[] { 3, 4 }, 12), new(new[] { 4 }, 227) },
        new PeerCrowd[] { new(new[] { 0 }, 6), new(new[] { 1 }, 61), new(new[] { 2 }, 37), new(new[] { 3, 4 }, 12), new(new[] { 4 }, 227) },
        chart == Guid.Empty ? null : new PeersOnChart(chart, new[] { Rivals, Club, Country, Level, Pumbility }, new[]
        {
            Crowd(new[] { 3 }, players: 10, broke: 2, better: 1, (30, 5), (45, 1)), Crowd(new[] { 0 }, players: 6, broke: 0, better: 1, (20, 1), (48, 1)),
            Crowd(new[] { 1, 2 }, players: 12, broke: 0, better: 0, (30, 3)), Crowd(new[] { 2 }, players: 227, broke: 0, better: 0, (0, 1))
        }, null));

    private static PeerCrowdOnChart Crowd(int[] sources, int players, int broke, int better, params (int Step, int Passes)[] passes)
    {
        var steps = new int[PeersOnChart.Steps];
        foreach (var (step, count) in passes) steps[step] = count;
        return new PeerCrowdOnChart(sources, players, broke, better, 0, 0, steps);
    }

    private Chart Passed(string song, int level, int score, int place = 0, int of = 0, ChartType type = ChartType.Double)
    {
        var chart = ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, song, type, level);
        _charts.Add(chart);
        _mine.Add(new RecordedPhoenixScore(chart.Id, score, PhoenixPlate.TalentedGame, false, DateTimeOffset.UnixEpoch));
        if (of > 0) _standings[chart.Id] = new PeerStanding(of + 5, of - 1, place - 1, 0, 2, Array.Empty<PeerStandingSource>(), null);
        return chart;
    }

    private void FiveFarApart()
    {
        Passed("Conflict", 21, 991_000, 1, 51);
        Passed("Hi Bi", 22, 986_593, 6, 47);
        Passed("Showdown", 21, 984_000, 12, 49);
        Passed("Star Command", 23, 971_066, 16, 49);
        Passed("Scorpion King", 23, 945_672, 26, 44);
    }

    private void TheMixInViewIs(MixEnum mix) => UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

    private static string Flat(INode node) => Regex.Replace(node.TextContent, @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(5)).Trim();

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string Corner(IRenderedFragment page) => Flat(page.Find(".ac-pane figcaption [role=status]"));

    private static string Row(IRenderedFragment page, string name) => page.Find($"[data-row={name}] .note").TextContent.Trim();

    private static string? Place(IRenderedFragment page) => page.FindAll(".ac-one .place").SingleOrDefault()?.TextContent;

    private static string Beat(IRenderedFragment page) => Flat(page.Find(".ac-beat"));

    private static string Tally(IRenderedFragment page) => Flat(page.Find(".ac-tally"));

    private static string[] Lines(IRenderedFragment page) => page.FindAll(".ac-each > span").Select(Flat).ToArray();

    private static string[] Sources(IRenderedFragment page) => page.FindAll(".ac-sources > div")
        .Select(row => $"{(row.QuerySelector("input")!.HasAttribute("data-on") ? "x " : "")}{(row.QuerySelector("input")!.HasAttribute("disabled") ? "off " : "")}{Flat(row.QuerySelector(".text")!)} | {Flat(row.QuerySelector(".ac-count")!)}").ToArray();

    private static string[] Dots(IRenderedFragment page) => page.FindAll(".ac-strip > span").SelectMany((step, at) => step.Children
        .Select(dots => $"{at}: {dots.GetAttribute("style")![4..]} {dots.GetAttribute("data-of") ?? "others"}")).ToArray();

    private static Task Tick(IRenderedFragment page, string source, bool on = true) => page.FindAll(".ac-sources > div").Single(row => Flat(row.QuerySelector(".text")!).StartsWith(source))
        .QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = on });

    private static string?[] Inks(IRenderedFragment page) => page.FindAll(".ac-scores .piu-score").Select(score => score.GetAttribute("style")).ToArray();

    private static bool[] Lit(IRenderedFragment page) => page.FindAll(".ac-scores .piu-score").Select(score => score.HasAttribute("data-glow")).ToArray();

    private static string?[] Bubbles(IRenderedFragment page) => page.FindAll(".ac-scores > li").Select(row => row.QuerySelector(".piu-bubble[data-glow]")?.GetAttribute("data-glow")).ToArray();

    private static Task PickSet(IRenderedFragment page, string? set) => page.InvokeAsync(() => page.FindComponent<PicturePick>().Instance.ValueChanged.InvokeAsync(set));

    private static Task PickRule(IRenderedFragment page, GlowRule rule) => page.InvokeAsync(() => page.FindComponent<RadioList<GlowRule>>().Instance.ValueChanged.InvokeAsync(rule));

    private static IRenderedComponent<NumberField<decimal>> Box(IRenderedFragment page, string name) => page.FindComponents<NumberField<decimal>>().Single(box => box.Instance.Label == name);

    private static Task Type(IRenderedFragment page, string box, decimal? number) => page.InvokeAsync(() => Box(page, box).Instance.ValueChanged.InvokeAsync(number));

    private static IElement[] QuickPicks(IRenderedFragment page) => page.FindAll(".piu-radios .line").Single(line => line.QuerySelector("input")!.HasAttribute("data-on")).QuerySelectorAll(".ac-quick .piu-btn").ToArray();

    private static Task Press(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-btn").Single(button => Flat(button) == words).ClickAsync(new MouseEventArgs());

    private string? Saved(string key) => Settings.GetValueOrDefault(key);

    [Fact]
    [Trait("Verifies", "PEERS-001")]
    [Trait("Verifies", "PEERS-003")]
    [Trait("Verifies", "PEERS-004")]
    [Trait("Verifies", "PEERS-005")]
    [Trait("Verifies", "PEERS-022")]
    public void YourPeersShowsOneScoreAmongTheDotsAndEverySourceWithItsCount()
    {
        Passed("Odin", 23, 982_276);

        var page = Open("/Account?open=peers");

        Assert.Equal(("One of your scores, and theirs", "Only you see this"), (Heading(page), Corner(page)));
        Assert.Equal(("Odin", "#2 of 7"), (page.Find(".ac-one .name").TextContent, Place(page)));
        Assert.Equal(new[] { "30: 5 others", "45: 1 others" }, Dots(page));
        Assert.Equal(PeersOnChart.Steps, page.FindAll(".ac-strip > span").Count);
        Assert.Equal(("--at:82.28%", "You"), (page.Find(".ac-strip > .me").GetAttribute("style"), page.Find(".ac-strip > .me").TextContent));
        Assert.Equal("6 peers passed it, 1 of them scored higher", page.Find(".ac-strip").GetAttribute("aria-label"));
        Assert.Equal("You beat 86%. 4 more haven’t passed it, 2 of them broke.", Beat(page));
        Assert.Equal(new[] { "Competitive level (peers) #2 of 7" }, Lines(page));
        Assert.Equal(new[]
        {
            "RivalsEveryone on your rivals list, also those who only stand on the official boards. | 6 players · 2 board-only",
            "x Competitive level (peers)Players within half a level of you. | 1,058 singles · 61 doubles",
            "PUMBILITY peersPlayers whose PUMBILITY is at most 500 below yours or 250 above. | 41 singles · 37 doubles",
            "NorCal Pump | 12 members",
            "BrazilYour region | 239 members"
        }, Sources(page));
        Assert.Equal("Your peers right now 1,058 singles 61 doubles", Tally(page));
        Assert.True(page.Find(".ac-pane .ac-window > .view").HasAttribute("inert"));
        Assert.Empty(page.FindAll(".ac-example"));
    }

    [Fact]
    [Trait("Verifies", "PEERS-005")]
    [Trait("Verifies", "PEERS-022")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ATickMovesTheDotsThePlaceAndTheCountsBeforeItIsSavedAndAsksNothing()
    {
        Passed("Odin", 23, 982_276);
        var page = Open("/Account?open=peers");
        Mediator.Invocations.Clear();
        var saved = new TaskCompletionSource();
        UiSettings.Setup(u => u.SetSetting(ScoreColorSettings.SettingKey, It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(saved.Task);

        var ticks = new[] { Tick(page, "Rivals"), Tick(page, "NorCal Pump") };

        Assert.Equal(new[] { "20: 1 rival", "30: 3 community", "30: 5 others", "45: 1 others", "48: 1 rival" }, Dots(page));
        Assert.Equal("#3 of 12", Place(page));
        Assert.Equal("You beat 83%. 17 more haven’t passed it, 2 of them broke.", Beat(page));
        Assert.Equal(new[] { "Rivals #2 of 3", "NorCal Pump #1 of 4", "Competitive level (peers) #2 of 7" }, Lines(page));
        Assert.Equal("Your peers right now 1,075 singles 79 doubles", Tally(page));
        Assert.Equal("Rivals, NorCal Pump, Competitive level (peers)", Row(page, "peers"));
        Assert.Null(Saved(PeerSourceSelection.SettingKey));

        await page.InvokeAsync(() => saved.SetResult());
        await Task.WhenAll(ticks);

        Assert.Equal(new PeerSourceSelection(true, true, false, new HashSet<Guid> { NorCal }).Serialize(), Saved(PeerSourceSelection.SettingKey));
        Assert.Equal("Saved Undo", Regex.Replace(Corner(page), "Saved", "Saved ", RegexOptions.None, TimeSpan.FromSeconds(5)));
        Assert.Empty(Mediator.Invocations);

        await page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

        Assert.Equal(PeerSourceSelection.Default.Serialize(), Saved(PeerSourceSelection.SettingKey));
        Assert.Equal(("#2 of 7", "Put back"), (Place(page), Corner(page)));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ATickThatCouldNotBeSavedIsSaidAndGoesBack()
    {
        Passed("Odin", 23, 982_276);
        var page = Open("/Account?open=peers");
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());

        await Tick(page, "Rivals");

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.Equal(("#2 of 7", "Competitive level (peers)"), (Place(page), Row(page, "peers")));
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public async Task WithNobodyTickedTheScoreIsPlainAndWithNobodyOnItThatIsSaid()
    {
        Passed("Odin", 23, 982_276);
        var page = Open("/Account?open=peers");

        await Tick(page, "Competitive level", on: false);

        Assert.Null(Place(page));
        Assert.Null(page.Find(".ac-one .piu-score").GetAttribute("style"));
        Assert.Equal(("Nobody to measure it against, so it’s plain.", "No peers"), (Beat(page), page.Find(".ac-strip").GetAttribute("aria-label")));
        Assert.Empty(Dots(page).Concat(Lines(page)));
        Assert.Equal(("Your peers right now 0 singles 0 doubles", "Nobody, so scores render plain"), (Tally(page), Row(page, "peers")));

        await Tick(page, "PUMBILITY peers");

        Assert.Equal("None of your peers have passed this yet.", Beat(page));
        Assert.Equal(new[] { "PUMBILITY peers No passes yet" }, Lines(page));
    }

    [Fact]
    [Trait("Verifies", "PEERS-005")]
    [Trait("Verifies", "PEERS-022")]
    public async Task ACountOfOneIsSaidAsOne()
    {
        var chart = Passed("Odin", 23, 982_276);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyPeersInCountsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new PeersInCounts(
            new PeerSourceInCounts[] { new(Rivals, true, 1, 1, 0), new(Level, true, 1, 0, 0), new(Club, true, 1, 1, 0) }, Array.Empty<PeerCrowd>(), Array.Empty<PeerCrowd>(),
            new PeersOnChart(chart.Id, new[] { Rivals, Club, Level }, new[]
            {
                Crowd(new[] { 0 }, players: 1, broke: 1, better: 0), Crowd(new[] { 1 }, players: 1, broke: 0, better: 1, (45, 1)), Crowd(new[] { 2 }, players: 4, broke: 0, better: 0)
            }, null)));
        var page = Open("/Account?open=peers");
        Assert.Equal(new[] { "1 player", "1 singles · 0 doubles", "1 member" }, page.FindAll(".ac-count").Select(Flat));

        await Tick(page, "Competitive level", on: false);
        await Tick(page, "Rivals");
        Assert.Equal("None of your peers have passed this yet. 1 of them tried and broke.", Beat(page));

        await Tick(page, "NorCal Pump");
        Assert.Equal("1 peer passed it, 1 scored higher", page.Find(".ac-strip").GetAttribute("aria-label"));

        await Tick(page, "Competitive level");
        Assert.Equal("You beat 50%. 5 more haven’t passed it, 1 of them broke.", Beat(page));
    }

    [Theory]
    [Trait("Verifies", "PEERS-005")]
    [InlineData(1, 0, "1 player")]
    [InlineData(1, 1, "1 player · 1 board-only")]
    [InlineData(2, 1, "2 players · 1 board-only")]
    public void RivalsAreCountedInWords(int rivals, int onBoardsOnly, string count)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMyPeersInCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeersInCounts(new PeerSourceInCounts[] { new(Rivals, true, rivals, rivals, onBoardsOnly) }, Array.Empty<PeerCrowd>(), Array.Empty<PeerCrowd>(), null));

        Assert.Equal(count, Flat(Open("/Account?open=peers").Find(".ac-count")).Replace(" (rivals)", ""));
    }

    [Fact]
    [Trait("Verifies", "PEERS-006")]
    public async Task ACommunityThatWasLeftGoesWithTheNextChange()
    {
        var left = Guid.NewGuid();
        Settings[PeerSourceSelection.SettingKey] = new PeerSourceSelection(false, true, false, new HashSet<Guid> { left, Brazil }).Serialize();
        Mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.Communities.Contracts.Queries.GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new ScoreTracker.Domain.Records.CommunityOverviewRecord("Night Owls", CommunityPrivacyType.Private, 3, false, left), new ScoreTracker.Domain.Records.CommunityOverviewRecord("Brazil", CommunityPrivacyType.Public, 239, true, Brazil)
        });
        var page = Open("/Account?open=peers");
        Assert.DoesNotContain(Sources(page), row => row.Contains("Night Owls"));

        await Tick(page, "Rivals");

        Assert.Equal(new PeerSourceSelection(true, true, false, new HashSet<Guid> { Brazil }).Serialize(), Saved(PeerSourceSelection.SettingKey));
        Assert.Equal("Rivals, Brazil, Competitive level (peers)", Row(page, "peers"));
    }

    [Fact]
    [Trait("Verifies", "PEERS-005")]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task ANewPlayerSeesAnExampleAndWhatStartsWithTheirFirstScores()
    {
        _charts.Add(ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, "Odin", ChartType.Double, 23));
        Mediator.Setup(m => m.Send(It.IsAny<GetMyPeersInCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeersInCounts(new PeerSourceInCounts[] { new(Rivals, true, 0, 0, 0), new(Level, true, 0, 0, 0), new(Pumbility, true, 0, 0, 0) }, Array.Empty<PeerCrowd>(), Array.Empty<PeerCrowd>(), null));

        var page = Open("/Account?open=peers");

        Assert.Equal("An example until you have scores", Flat(page.Find(".ac-example")));
        Assert.Equal(("Odin", "#7 of 40", "You beat 85%. 22 more haven’t passed it, 6 of them broke."), (page.Find(".ac-one .name").TextContent, Place(page), Beat(page)));
        Assert.Equal(new[] { "None yet", "Starts with your first scores", "Starts with your first scores" }, page.FindAll(".ac-count").Select(Flat));
        Assert.Contains("You aren’t in one yet. You join your country’s when you pick a country, and World when you go public.", page.Find(".ac-pane").TextContent);
        Assert.Equal("Your peers right now 0 singles 0 doubles", Tally(page));
        Assert.Empty(Lines(page));

        await Tick(page, "Competitive level", on: false);
        Assert.Equal("Nobody to measure it against, so it’s plain.", Beat(page));
        await Tick(page, "Rivals");
        Assert.Equal("#7 of 40", Place(page));
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public void WherePassesAreWorthNoPumbilityYetTheBestFiftyOfThemAreShownFrom()
    {
        for (var at = 0; at < 60; at++) Passed($"Song {at:00}", 3, 700_000 + at * 1_000);
        _mine.Add(new RecordedPhoenixScore(Passed("Broken", 8, 999_000).Id, 999_000, null, true, DateTimeOffset.UnixEpoch));
        _mine.RemoveAt(60);
        Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<RecordedPhoenixScore>());

        var page = Open("/Account?open=peers");

        Assert.Empty(page.FindAll(".ac-example"));
        Assert.Equal(("Song 59", "#2 of 7"), (page.Find(".ac-one .name").TextContent, Place(page)));
        Mediator.Verify(m => m.Send(new GetPhoenixRecordsQuery(MyId, MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.Is<GetMyPeersInCountsQuery>(query => query.Scores.Select(score => score.Score).SequenceEqual(Enumerable.Range(10, 50).Reverse().Select(at => 700_000 + at * 1_000))), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "PEERS-004")]
    [Trait("Verifies", "PEERS-020")]
    [Trait("Verifies", "PEERS-022")]
    [InlineData(MixEnum.XX, "One of your Phoenix 2 scores, and theirs", "Your Phoenix 2 scores, on any list", MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Rise, "One of your scores, and theirs", "Your scores, on any list", MixEnum.Rise, false)]
    public void WhereNothingIsScoredThePhoenixWayBothWindowsShowPhoenix2(MixEnum mix, string peers, string colors, MixEnum shown, bool isPumbilityOff)
    {
        TheMixInViewIs(mix);
        FiveFarApart();

        var page = Open("/Account?open=peers");

        Assert.Equal(peers, Heading(page));
        Mediator.Verify(m => m.Send(It.Is<GetMyPeersInCountsQuery>(q => q.Mix == shown), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(isPumbilityOff, Sources(page)[2].StartsWith("off ") && Sources(page)[2].EndsWith("| Not on this mix"));

        Assert.Equal(colors, Heading(Open("/Account?open=colors")));
        Mediator.Verify(m => m.Send(It.Is<GetPeerStandingsQuery>(q => q.Mix == shown), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PEERS-001")]
    [Trait("Verifies", "PEERS-015")]
    [Trait("Verifies", "PEERS-020")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ScoreColorsPaintsFiveScoresAsYouPickAndSavesEachPick()
    {
        FiveFarApart();
        var page = Open("/Account?open=colors");
        Assert.Equal(("Your scores, on any list", "Only you see this"), (Heading(page), Corner(page)));
        Assert.Equal(new[] { "Conflict 991,000", "Hi Bi 986,593", "Showdown 984,000", "Star Command 971,066", "Scorpion King 945,672" }, page.FindAll(".ac-scores > li").Select(row => $"{row.QuerySelector(".name")!.TextContent} {row.QuerySelector(".piu-score > .n")!.TextContent}"));
        Assert.Equal(new[] { "#1 of 51", "#6 of 47", "#12 of 49", "#16 of 49", "#26 of 44" }, page.FindAll(".ac-scores .place").Select(place => place.TextContent));
        Assert.Equal(new[] { true, false, false, false, false }, Lit(page));
        Assert.Empty(page.FindAll(".ac-scores button, .ac-example"));
        Assert.Equal(new[] { "Judgement spectrum", "Classic", "Letter-grade metals", "Podium", "Single hue", "Result screen", "Three steps", "Actual letter grade", "No color" }, page.FindAll(".ac-colors .pick > .name").Select(Flat));
        Assert.Equal("Peer standing", Flat(page.Find(".ac-colors .kinds")));

        await PickSet(page, "Podium");

        Assert.Equal(new[] { "--score:var(--plate-sg)", null, null, null, null }, Inks(page));
        Assert.Equal("Podium, top 10% glows", Row(page, "colors"));
        Assert.StartsWith("Medals for a place", Flat(page.Find(".ac-colors > p")));
        Assert.Equal(new ScoreColorSettings(ScoreColorSystem.Podium, GlowRule.TopPercent, 10).Serialize(), Saved(ScoreColorSettings.SettingKey));

        await PickSet(page, null);

        Assert.Equal(("Podium, top 10% glows", "Podium"), (Row(page, "colors"), page.FindComponent<PicturePick>().Instance.Value));

        await PickSet(page, "None");
        await page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

        Assert.Equal(ScoreColorSettings.Default.Serialize(), Saved(ScoreColorSettings.SettingKey));
        Assert.Equal("Judgement spectrum, top 10% glows", Row(page, "colors"));
    }

    [Theory]
    [Trait("Verifies", "PEERS-016")]
    [InlineData(GlowRule.TopPlaces, "places", 600, 50, "top 50 glow")]
    [InlineData(GlowRule.TopPlaces, "places", 0, 1, "first place glows")]
    [InlineData(GlowRule.TopPlaces, "places", 3, 3, "top 3 glow")]
    [InlineData(GlowRule.TopPercent, "percent", 51, 50, "top 50% glows")]
    [InlineData(GlowRule.UnderPointsToNextGrade, "points", 99_999_999_999, 5000, "under 5,000 from the next grade glows")]
    [InlineData(GlowRule.LastPercentOfGrade, "percent of a grade", 101, 100, "last 100% of a grade glows")]
    public async Task ANumberTypedPicksItsRuleAndOneTooLargeGoesToTheLimit(GlowRule rule, string box, long typed, int kept, string row)
    {
        FiveFarApart();
        var page = Open("/Account?open=colors");

        await Type(page, box, typed);

        Assert.Equal(new ScoreColorSettings(ScoreColorSystem.JudgementSpectrum, rule, kept).Serialize(), Saved(ScoreColorSettings.SettingKey));
        Assert.Equal(rule, page.FindComponent<RadioList<GlowRule>>().Instance.Value);
        Assert.EndsWith(row, Row(page, "colors"));
        Assert.Equal(kept, Box(page, box).Instance.Value);
    }

    [Fact]
    [Trait("Verifies", "PEERS-016")]
    public async Task ABoxAtItsLimitShowsItAgainAfterMoreIsTypedAndAfterItIsEmptied()
    {
        FiveFarApart();
        Settings[ScoreColorSettings.SettingKey] = new ScoreColorSettings(ScoreColorSystem.Classic, GlowRule.TopPlaces, 50).Serialize();
        var page = Open("/Account?open=colors");
        IElement Input() => Box(page, "places").Find("input");

        foreach (var typed in new[] { "700", "" })
        {
            await Input().ChangeAsync(new ChangeEventArgs { Value = typed });
            page.WaitForAssertion(() => Assert.Equal("50", Input().GetAttribute("value")));
        }

        Assert.Null(page.FindAll("[data-undo]").FirstOrDefault());
    }

    [Fact]
    [Trait("Verifies", "PEERS-016")]
    [Trait("Verifies", "PEERS-017")]
    [Trait("Verifies", "PEERS-018")]
    public async Task ARuleComesBackWithItsNumberAndTheGradeRulesHaveQuickPicksAndTwoGlows()
    {
        FiveFarApart();
        var page = Open("/Account?open=colors");
        await Type(page, "places", 7);
        await PickRule(page, GlowRule.LastPercentOfGrade);
        Assert.Contains("The last 1,000 points of an S, 2,000 of an AAA.", page.Find(".piu-radios").TextContent);
        Assert.Equal(new[] { "10%", "20%", "30%", "50%", "100%" }, QuickPicks(page).Select(Flat));

        await Press(page, "30%");

        Assert.Contains("The last 1,500 points of an S, 3,000 of an AAA.", page.Find(".piu-radios").TextContent);
        Assert.Equal("30%", Flat(QuickPicks(page).Single(pick => pick.GetAttribute("aria-pressed") == "true")));
        Assert.Equal(30, Box(page, "percent of a grade").Instance.Value);

        await page.InvokeAsync(() => page.FindComponents<Segmented<GlowStrength>>()[1].Instance.ValueChanged.InvokeAsync(GlowStrength.BrighterTheCloser));
        await PickRule(page, GlowRule.UnderPointsToNextGrade);

        Assert.Equal(new ScoreColorSettings(ScoreColorSystem.JudgementSpectrum, GlowRule.UnderPointsToNextGrade, 1_000, GlowStrength.BrighterTheCloser).Serialize(), Saved(ScoreColorSettings.SettingKey));
        Assert.Equal(new[] { "500", "1,000", "2,500", "5,000" }, QuickPicks(page).Select(Flat));

        await PickRule(page, GlowRule.Off);
        Assert.DoesNotContain(true, Lit(page));
        Assert.Empty(QuickPicks(page));
        await PickRule(page, GlowRule.TopPlaces);
        Assert.EndsWith("top 7 glow", Row(page, "colors"));
        Assert.Equal(new[] { true, true, false, false, false }, Lit(page));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-011")]
    public async Task TheDifficultyGlowInTheWindowGoesOffAndOnWithItsSwitch()
    {
        FiveFarApart();
        for (var at = 0; at < 60; at++) Passed($"Another {at}", 20, 980_000 - at, 30, 50);
        _rare.Add(Passed("Rarely held", 24, 940_000, 14, 50).Id);
        _held.Add(Passed("Often held", 20, 979_000, 20, 50).Id);
        var page = Open("/Account?open=colors");
        Assert.Equal(new[] { "held", "rare" }, Bubbles(page).OfType<string>().Order());

        var flip = page.FindComponent<Switch>();
        await page.InvokeAsync(() => flip.Instance.ValueChanged.InvokeAsync(false));

        Assert.Empty(Bubbles(page).OfType<string>());
        Assert.Equal("true", Saved(DifficultyGlow.SettingKey));

        await page.InvokeAsync(() => flip.Instance.ValueChanged.InvokeAsync(true));

        Assert.Equal(2, Bubbles(page).OfType<string>().Count());
        Assert.Null(Saved(DifficultyGlow.SettingKey));
    }

    [Theory]
    [Trait("Verifies", "PEERS-020")]
    [Trait("Verifies", "ACCOUNT-022")]
    [InlineData(0)]
    [InlineData(4)]
    public async Task WithFewerThanFiveScoresTheyAreExamplesAndArePaintedAllTheSame(int mine)
    {
        for (var at = 0; at < mine; at++) Passed($"Mine {at}", 15, 990_000, 1, 2);
        _mine.Add(new RecordedPhoenixScore(Guid.NewGuid(), 700_000, null, true, DateTimeOffset.UnixEpoch));
        foreach (var (type, level) in new[] { (ChartType.Single, 20), (ChartType.Single, 21), (ChartType.Single, 22), (ChartType.Double, 23), (ChartType.Double, 23) }) _charts.Add(ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, $"Example {type} {level}", type, level));

        var page = Open("/Account?open=colors");

        Assert.Equal("An example until you have scores", Flat(page.Find(".ac-example")));
        Assert.Equal(new[] { "#1 of 51", "#6 of 47", "#12 of 49", "#16 of 49", "#26 of 44" }, page.FindAll(".ac-scores .place").Select(place => place.TextContent));
        Assert.Equal(new[] { "rare", "held" }, Bubbles(page).OfType<string>());
        await PickSet(page, "Podium");
        Assert.Equal(new[] { "--score:var(--plate-sg)", null, null, null, null }, Inks(page));
    }

    [Fact]
    [Trait("Verifies", "PEERS-020")]
    public void WithNobodyTickedFiveScoresOfYoursStandThereWithoutAPlace()
    {
        Settings[PeerSourceSelection.SettingKey] = PeerSourceSelection.Nothing.Serialize();
        FiveFarApart();
        _standings.Clear();

        var page = Open("/Account?open=colors");

        Assert.Equal(5, page.FindAll(".ac-scores > li").Count);
        Assert.Empty(page.FindAll(".ac-scores .place, .ac-example"));
        Mediator.Verify(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PEERS-020")]
    public void ManyScoresAreAskedAboutAFewAtATimeAndAllOfThemOnlyWhereFewPeersPassedThem()
    {
        for (var at = 0; at < 400; at++) Passed($"Song {at}", 20, 990_000 - at, at + 1, 401);
        Assert.Equal(5, Open("/Account?open=colors").FindAll(".ac-scores .place").Count);
        Assert.Equal(new[] { 50 }, Asked());

        Mediator.Invocations.Clear();
        _standings.Clear();
        foreach (var (chart, place) in _charts.Skip(3).Take(5).Select((chart, at) => (chart, at + 1))) _standings[chart.Id] = new PeerStanding(9, 8, place, 0, 0, Array.Empty<PeerStandingSource>(), null);

        Assert.Equal(5, Open("/Account?open=colors").FindAll(".ac-scores .place").Count);
        Assert.Equal(new[] { 50, 400 }, Asked());

        IEnumerable<int> Asked() => Mediator.Invocations.Select(call => call.Arguments[0]).OfType<GetPeerStandingsQuery>().Select(query => query.ChartIds.Count);
    }

    [Fact]
    [Trait("Verifies", "PEERS-020")]
    public void ThePlacesLieAsFarApartAsTheScoresAllow()
    {
        var scores = new[] { 1, 2, 3, 4, 30, 48, 51, 52, 70, 99 }
            .Select(place => new ScoreShown(ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, $"{place}", ChartType.Single, 20), 950_000, null, new PeerStanding(100, 99, place - 1, 0, 0, Array.Empty<PeerStandingSource>(), null))).ToArray();

        Assert.Equal(new[] { "1", "30", "51", "70", "99" }, PlacesFarApart.Among(scores).Select(score => score.Chart.Song.Name.ToString()));
        Assert.Equal(new[] { "1", "4", "51", "70", "99" }, PlacesFarApart.Among(scores.Select(score => score.Standing!.Place == 4 ? score with { Glow = BubbleGlow.Rare } : score).ToArray()).Select(score => score.Chart.Song.Name.ToString()));
        Assert.Equal(3, PlacesFarApart.Among(scores[..3]).Count);
        Assert.Equal(5, PlacesFarApart.Among([.. scores[..3], .. scores[3..].Select(score => score with { Standing = null })]).Count);
        Assert.Equal(new[] { 0 }, PlacesFarApart.Spread(new[] { 0, 1, 2 }, 1));
        Assert.Equal(new[] { 0, 3, 7 }, PlacesFarApart.Spread(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, 3));
    }

    [Fact]
    [Trait("Verifies", "PEERS-010")]
    public async Task ScoreColorsWaitsForATickThatIsStillBeingSaved()
    {
        FiveFarApart();
        var page = Open("/Account?open=peers");
        var saved = new TaskCompletionSource();
        UiSettings.Setup(u => u.SetSetting(PeerSourceSelection.SettingKey, It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(saved.Task);
        var tick = Tick(page, "Rivals");

        await page.Find("[data-row=colors] button.title").ClickAsync(new MouseEventArgs());
        Mediator.Verify(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        await page.InvokeAsync(() => saved.SetResult());
        await tick;

        page.WaitForAssertion(() => Assert.Equal(5, page.FindAll(".ac-scores > li").Count));
        Mediator.Verify(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PEERS-012")]
    public void ChoosePeersOpensYourPeers()
    {
        var href = RenderComponent<PeerStandingPopover>(p => p.Add(x => x.SourcesChosen, false)).Find(".peer-pop-foot a").GetAttribute("href")!;

        Assert.Equal("Your peers", Open(href).Find("dialog .head h2").TextContent);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public async Task WhereThePageIsNotOnChoosePeersIsTodaysTabWithItsSave(FeatureState state)
    {
        Toggles.Set(FeatureToggle.AccountPage, state);
        Settings[ScoreColorSettings.SettingKey] = new ScoreColorSettings(ScoreColorSystem.Podium, GlowRule.TopPlaces, 7).Serialize();
        Settings[PeerSourceSelection.SettingKey] = new PeerSourceSelection(true, false, false, new HashSet<Guid>()).Serialize();
        var before = new Dictionary<string, string>(Settings);

        var page = Open("/Account?tab=peers");

        Assert.Empty(page.FindAll(".ac-page"));
        Assert.Contains("mud-tab-active", page.FindAll(".mud-tab")[3].ClassName);
        Assert.Equal(7, page.FindAll("[data-testid=pcd-preview] .pcd-prow").Count);
        Settings.Clear();
        await page.Find("[data-testid=pcd-save]").ClickAsync(new MouseEventArgs());
        Assert.Equal(before, Settings);
    }

    [Fact]
    [Trait("Verifies", "PEERS-001")]
    public async Task ThePageAndTodaysTabReadAndWriteTheSame()
    {
        FiveFarApart();
        var page = Open("/Account?open=colors");
        await Type(page, "points", 2_500);
        await PickSet(page, "Classic");
        await page.InvokeAsync(() => page.FindComponent<Switch>().Instance.ValueChanged.InvokeAsync(false));
        var written = new Dictionary<string, string>(Settings);

        Toggles.Set(FeatureToggle.AccountPage, FeatureState.Dark);
        var tab = Open("/Account?tab=peers");
        Settings.Clear();
        await tab.Find("[data-testid=pcd-save]").ClickAsync(new MouseEventArgs());

        Assert.Equal(written, Settings);
        Assert.Equal(new[] { ScoreColorSettings.SettingKey, PeerSourceSelection.SettingKey, DifficultyGlow.SettingKey }.Order(), written.Keys.Order());
    }
}
