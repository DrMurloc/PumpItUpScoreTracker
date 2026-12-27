using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class AccountHardmodeAndRiseTests : AccountTestBase
{
    private static readonly Guid Tonight = Guid.NewGuid();
    private static readonly DateTimeOffset Evening = new(2026, 12, 20, 19, 0, 0, TimeSpan.Zero);

    private readonly List<Chart> _charts = new();
    private readonly List<RecordedPhoenixScore> _mine = new();
    private readonly List<RecentSessionsPage.ScoreEventRecord> _plays = new();
    private readonly List<ScoreHighlightRecord> _highlights = new();
    private readonly List<PlayerMilestoneRecord> _milestones = new();
    private (double Singles, double Doubles) _level = (17.4, 20.3);

    public AccountHardmodeAndRiseTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IEnumerable<Chart>> query, CancellationToken _) => _charts.Where(chart => ((GetChartsQuery)query).ChartIds?.Contains(chart.Id) ?? ((GetChartsQuery)query).Mix == MixEnum.Phoenix2).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IEnumerable<RecordedPhoenixScore>> query, CancellationToken _) => ((GetPhoenixRecordsQuery)query).Mix == MixEnum.Phoenix2 ? _mine.ToArray() : Array.Empty<RecordedPhoenixScore>());
        Answer<GetPlayerStatsQuery, PlayerStatsRecord>(_ => new PlayerStatsRecord(MyId, 0, 1, 0, 0, 0, 17_738.42, 0, 0, 0, 0, 0, 0, 0, 0, 20.3, _level.Singles, _level.Doubles));
        Answer<GetLatestSessionQuery, RecentSessionsPage.SessionGroup?>(query => _plays.Count == 0 || query != new GetLatestSessionQuery(MyId, MixEnum.Phoenix2) ? null
            : new RecentSessionsPage.SessionGroup(Tonight, new[] { Tonight }, null, MixEnum.Phoenix2, "officialImport", Evening, Evening.AddHours(2), _plays.ToArray()));
        Answer<GetScoreHighlightsForSessionsQuery, IEnumerable<ScoreHighlightRecord>>(_ => _highlights.ToArray());
        Answer<GetPlayerMilestonesForSessionsQuery, IEnumerable<PlayerMilestoneRecord>>(_ => _milestones.ToArray());
    }

    private Chart Catalog(string song, int level, ChartType type = ChartType.Double, bool isRise = false)
    {
        var chart = ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, song, type, level);
        chart = chart with { Song = chart.Song with { Channel = isRise ? Channel.RiseVol1 : Channel.Original } };
        _charts.Add(chart);
        return chart;
    }

    private Chart Played(string song, int level, int? score, int? before = null, HighlightFlags flags = HighlightFlags.None, HighlightDetail? detail = null, bool broken = false, Chart? again = null)
    {
        var chart = again ?? Catalog(song, level);
        var at = Evening.AddMinutes(_plays.Count * 4);
        _plays.Add(new RecentSessionsPage.ScoreEventRecord(chart.Id, at, score, broken ? null : "Talented Game", broken, "officialImport", Tonight,
            broken ? ScoreEventClassification.Played : before == null ? ScoreEventClassification.NewPass : ScoreEventClassification.Upscore, before, IsStageBroken: score == null, JudgedNotes: score == null ? 600 : null));
        if (flags != HighlightFlags.None || detail != null) _highlights.Add(new ScoreHighlightRecord(chart.Id, Tonight, at, flags, level, level, detail));
        return chart;
    }

    private void Moved(MilestoneKind kind, double from, double to, string? detail = null) => _milestones.Add(new PlayerMilestoneRecord(kind, Tonight, Evening, from, to, null, detail));

    private void ANightWithHardmode()
    {
        Played("Conflict", 18, 991_000);
        Played("Odin", 23, 982_276, 981_000, HighlightFlags.PumbilityTop50 | HighlightFlags.HardmodeTop50, new HighlightDetail(PumbilityRank: 2, PumbilityGain: 4.94, HardmodeGain: 31.27, HardmodeRank: 3));
        Played("Darkside of The Mind", 21, 985_045, 980_835, HighlightFlags.HardmodeTop50, new HighlightDetail(HardmodeRank: 17));
        Played("Giselle", 22, 975_520, flags: HighlightFlags.PumbilityTop50);
        Moved(MilestoneKind.SinglesCompetitiveGain, 21.4, 21.52);
        Moved(MilestoneKind.HardmodeSinglesPumbilityGain, 5_000, 5_100, "12|400");
        Moved(MilestoneKind.HardmodePumbilityGain, 9_312.2, 9_480.4, "48|1200");
        Moved(MilestoneKind.PumbilityGain, 17_712.1, 17_738.4);
        Moved(MilestoneKind.TitleProgress, 10, 20, "Doubles|1|2");
    }

    private static string Flat(INode node) => Regex.Replace(node.TextContent, @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(5)).Trim();

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string Corner(IRenderedFragment page) => Flat(page.Find(".ac-pane figcaption [role=status]"));

    private static string Row(IRenderedFragment page, string name) => page.Find($"[data-row={name}] .note").TextContent.Trim();

    private static string[] Milestones(IRenderedFragment page) => page.FindAll(".ac-miles .piu-tag").Select(tag => $"{(tag.ParentElement!.HasAttribute("data-hard") ? "! " : "")}{Flat(tag)}").ToArray();

    private static string[] Scores(IRenderedFragment page) => page.FindAll(".ac-session .piu-chartrow").Select(row =>
        $"{row.QuerySelector(".name")!.FirstChild!.TextContent} {Flat(row.QuerySelector(".piu-score .n")!)}: {string.Join(", ", row.QuerySelectorAll("button.piu-earned > .mark").Select(mark => $"{mark.GetAttribute("data-kind")} {Flat(mark)}".Trim()))}").ToArray();

    private static string[] Tiles(IRenderedFragment page) => page.FindAll(".ac-tiles > *").Select(tile => tile.ClassList.Contains("ac-rise") ? $"RISE {tile.LastElementChild!.TextContent}" : tile.GetAttribute("data-name")!).ToArray();

    private static string? Footnote(IRenderedFragment page) => page.FindAll(".ac-star").SingleOrDefault()?.TextContent;

    private static Task Turn(IRenderedFragment page, bool on) => page.Find(".ac-pane .piu-setting input[type=checkbox]").ChangeAsync(new ChangeEventArgs { Value = on });

    private static Task Undo(IRenderedFragment page) => page.Find(".ac-pane [data-undo]").ClickAsync(new MouseEventArgs());

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    [Trait("Verifies", "ACCOUNT-023")]
    [Trait("Verifies", "HARDMODE-014")]
    [Trait("Verifies", "HARDMODE-015")]
    public async Task TurningHardmodeOnPutsItsMilestoneAndMarksIntoTheLatestSessionAndAsksNothingMore()
    {
        ANightWithHardmode();
        var page = Open("/Account?open=hardmode");
        Assert.Equal(("On your session page", "Others see this", "Not shown"), (Heading(page), Corner(page), Row(page, "hardmode")));
        Assert.Equal(new[] { "PUMBILITY 17,712 → 17,738", "Singles 21.40 → 21.52" }, Milestones(page));
        Assert.Equal(new[] { "Odin 982,276: top50 #2, gain +4.9, better +1,276 better", "Giselle 975,520: top50, pass New pass", "Darkside of The Mind 985,045: better +4,210 better" }, Scores(page));
        Assert.True(page.Find(".ac-pane .ac-window > .view").HasAttribute("inert"));
        Assert.Equal("/Pumbility/Hardmode", page.Find(".ac-pane .ac-acts a").GetAttribute("href"));
        Mediator.Invocations.Clear();

        await Turn(page, true);

        Assert.Equal(new[] { "PUMBILITY 17,712 → 17,738", "Singles 21.40 → 21.52", "! Hardmode 9,312 → 9,480, #48" }, Milestones(page));
        Assert.Equal(new[] { "Odin 982,276: top50 #2, gain +4.9, hard #3", "Giselle 975,520: top50, pass New pass", "Darkside of The Mind 985,045: hard #17, better +4,210 better" }, Scores(page));
        Assert.Equal(("true", "Shown on your sessions, Discord cards and highlights", "Account: SavedUndo"), (Settings[HardmodeOptIn.SettingKey], Row(page, "hardmode"), Corner(page)));

        await Undo(page);

        Assert.False(Settings.ContainsKey(HardmodeOptIn.SettingKey));
        Assert.DoesNotContain(Milestones(page), milestone => milestone.StartsWith('!'));
        Assert.Empty(Mediator.Invocations);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public void APlayerWithHardmodeOnFindsItOnAndOnlyTheirOwnPoolsWhereTheCombinedOneDidNotMove()
    {
        Settings[HardmodeOptIn.SettingKey] = "true";
        Played("Odin", 23, 982_276, flags: HighlightFlags.HardmodeTop50);
        Moved(MilestoneKind.HardmodeDoublesPumbilityGain, 5_000, 5_100, "12|400");
        Moved(MilestoneKind.HardmodeSinglesPumbilityGain, 4_000, 4_020);
        Moved(MilestoneKind.DoublesCompetitiveGain, 22.1, 22.34);

        var page = Open("/Account?open=hardmode");

        Assert.Equal(new[] { "Doubles 22.10 → 22.34", "! Hardmode Singles 4,000 → 4,020 (+20)", "! Hardmode Doubles 5,000 → 5,100 (+100)" }, Milestones(page));
        Assert.Equal(new[] { "Odin 982,276: hard, pass New pass" }, Scores(page));
        Assert.True(page.Find(".ac-pane .piu-setting input[type=checkbox]").HasAttribute("data-on"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public async Task AHardmodeMilestoneWithoutAPlaceSaysWhatItAdded()
    {
        Played("Odin", 23, 982_276);
        Moved(MilestoneKind.HardmodePumbilityGain, 9_312, 9_480);
        var page = Open("/Account?open=hardmode");

        await Turn(page, true);

        Assert.Equal(new[] { "! Hardmode 9,312 → 9,480 (+168)" }, Milestones(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public void ANightOfTitlesAndLampsShowsFourMilestonesInTheOrderOfTheSessionPage()
    {
        Played("Odin", 23, 982_276);
        _milestones.Add(new PlayerMilestoneRecord(MilestoneKind.FolderPassLamp, Tonight, Evening, null, null, null, "D22"));
        _milestones.Add(new PlayerMilestoneRecord(MilestoneKind.FolderProgress, Tonight, Evening, null, null, null, "D23"));
        foreach (var title in new[] { "[D] ADVANCED LV.6", "[D] ADVANCED LV.7", "[D] ADVANCED LV.8" }) _milestones.Add(new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, Tonight, Evening, null, null, title, null));

        Assert.Equal(new[] { "Completed [D] ADVANCED LV.6", "Completed [D] ADVANCED LV.7", "Completed [D] ADVANCED LV.8", "All D22 passed" }, Milestones(Open("/Account?open=hardmode")));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public void AChartPlayedOftenIsOneRowAndABrokenNightStillShowsItsPlays()
    {
        var odin = Played("Odin", 23, 700_000, broken: true);
        Played("Odin", 23, 940_000, flags: HighlightFlags.FolderDebut, detail: new HighlightDetail(FolderDebutOrdinal: 1), again: odin);
        Played("Odin", 23, 951_000, 940_000, HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 40), again: odin);
        Played("Paradoxx", 26, null, broken: true);

        Assert.Equal(new[] { "Odin 951,000: top50 #40, first #1, better +11,000 better", "Paradoxx Stage break · 50% in: " }, Scores(Open("/Account?open=hardmode")).Order());
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-007")]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.XX)]
    public void OnAMixWithoutHardmodeTheLinkToTheNumberGoesToPhoenix2(MixEnum mix)
    {
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

        Assert.Equal("/Mix/Set?mix=Phoenix2&redirectUrl=%2fPumbility%2fHardmode", Open("/Account?open=hardmode").Find(".ac-pane .ac-acts a").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public async Task ANewPlayerSeesASampleSessionAndTheSwitchWorksOnIt()
    {
        foreach (var (song, level) in new[] { ("Odin", 23), ("Giselle", 22), ("Conflict", 21) }) Catalog(song, level);
        var page = Open("/Account?open=hardmode");
        Assert.Equal("An example until you have scores", Flat(page.Find(".ac-example")));
        Assert.Equal(new[] { "PUMBILITY 17,712 → 17,738", "Singles 21.40 → 21.50" }, Milestones(page));

        await Turn(page, true);

        Assert.Equal("! Hardmode 9,312 → 9,480, #48", Milestones(page)[^1]);
        Assert.Equal(new[] { "Odin 982,276: top50 #2, gain +4.9, hard #3", "Giselle 985,045: hard #17, better +4,210 better", "Conflict 975,520: pass New pass" }, Scores(page));
        Assert.Equal("true", Settings[HardmodeOptIn.SettingKey]);
    }

    private void TheTwenties()
    {
        foreach (var song in new[] { "Amor Fati", "Beethoven Virus", "Cleaner", "Dement", "Emperor" }) Catalog(song, 20);
        _mine.Add(new RecordedPhoenixScore(_charts.Single(chart => chart.Song.Name == "Emperor").Id, 984_000, PhoenixPlate.TalentedGame, false, Evening));
        Catalog("Skybound", 20, isRise: true);
        Catalog("The Last Stand", 20, isRise: true);
        Catalog("Skybound", 23, isRise: true);
        Catalog("Skybound", 18, ChartType.Single, true);
        Catalog("Napalm", 18, ChartType.Single);
        Catalog("Napalm", 21);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task TurningRiseOnBringsItsSongsIntoTheFolderNearestYourLevelAndOffLeavesTheTierListsLine()
    {
        TheTwenties();
        var page = Open("/Account?open=rise");
        Assert.Equal(("Doubles 20, on your tier list", "Only you see this", "Not linked, so those songs are left out"), (Heading(page), Corner(page), Row(page, "rise")));
        Assert.Equal(new[] { "Emperor", "Amor Fati", "Beethoven Virus", "Cleaner" }, Tiles(page));
        Assert.Equal("* 2 R!SE Vol.1 charts aren't listed. They need a linked RISE account.", Footnote(page));
        Mediator.Invocations.Clear();

        await Turn(page, true);

        Assert.Equal(new[] { "Emperor", "Amor Fati", "RISE Skybound", "RISE The Last Stand", "Beethoven Virus", "Cleaner" }, Tiles(page));
        Assert.Null(Footnote(page));
        Assert.Equal(("True", "RISE linked"), (Settings[RiseLink.SettingKey], Row(page, "rise")));

        await Undo(page);

        Assert.False(Settings.ContainsKey(RiseLink.SettingKey));
        Assert.Equal(4, Tiles(page).Length);
        Assert.Empty(Mediator.Invocations);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    public async Task OnBecauseOfAScoreSaysSoAndTurnedOffByHandItStaysOff()
    {
        TheTwenties();
        _mine.Add(new RecordedPhoenixScore(_charts.Single(chart => chart.Song.Name == "Skybound" && chart.Level == 20).Id, 950_000, PhoenixPlate.FairGame, false, Evening));
        var page = Open("/Account?open=rise");
        Assert.EndsWith("suggestions leave them out. It's on because you have a score on one of their doubles.", Flat(page.Find(".ac-pane .piu-setting")));
        Assert.Contains("RISE The Last Stand", Tiles(page));

        await Turn(page, false);

        Assert.DoesNotContain(Tiles(page), tile => tile.StartsWith("RISE"));
        Assert.Equal("* 1 R!SE Vol.1 chart isn't listed. It needs a linked RISE account.", Footnote(page));
        Assert.DoesNotContain("It's on because", page.Find(".ac-pane").TextContent);
        Assert.Equal("False", Settings[RiseLink.SettingKey]);
        Assert.False(Open("/Account?open=rise").Find(".ac-pane .piu-setting input[type=checkbox]").HasAttribute("data-on"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-018")]
    [InlineData(19.1, 18.2, "Singles 18, on your tier list")]
    [InlineData(17.0, 22.8, "Doubles 23, on your tier list")]
    [InlineData(1, 1, "Doubles 20, on your tier list")]
    public void TheFolderIsOnYourStrongerSideNearestYourLevel(double singles, double doubles, string heading)
    {
        _level = (singles, doubles);
        TheTwenties();

        Assert.Equal(heading, Heading(Open("/Account?open=rise")));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    public void AFolderWhoseRiseSongsAreAllPlayedGivesWayToOneTheSwitchChanges()
    {
        TheTwenties();
        foreach (var chart in _charts.Where(chart => chart.Level == 20 && chart.Song.Channel == Channel.RiseVol1)) _mine.Add(new RecordedPhoenixScore(chart.Id, 950_000, PhoenixPlate.FairGame, false, Evening));

        Assert.Equal("Doubles 23, on your tier list", Heading(Open("/Account?open=rise")));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    public void ANewPlayerSeesASampleFolder()
    {
        TheTwenties();
        _mine.Clear();
        _level = (0, 0);

        var page = Open("/Account?open=rise");

        Assert.Equal(("An example until you have scores", "Doubles 20, on your tier list"), (Flat(page.Find(".ac-example")), Heading(page)));
        Assert.Equal(new[] { "Amor Fati", "Beethoven Virus", "Cleaner", "Dement" }, Tiles(page));
    }
}
