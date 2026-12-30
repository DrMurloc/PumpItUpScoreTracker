using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SessionStoriesTests : LiveSessionsTestBase
{
    private const ChartType S = ChartType.Single;
    private const ChartType D = ChartType.Double;
    private const char NoBreak = '\u00a0';

    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private static string TextOf(IElement part) => Regex.Replace(part.TextContent, @"\s+", " ", RegexOptions.None, AMoment).Trim();

    private static string PartsOf(IElement row) => string.Join(' ', row.Descendants<IText>().Select(text => text.Data.Trim().Replace(NoBreak, ' ')).Where(text => text.Length > 0));

    private static async Task<IElement> PressAsync(IRenderedFragment page, string part, string words)
    {
        if (page.FindAll(".sn-built + .sn-after [data-sn-more]") is [var more]) await more.ClickAsync(new MouseEventArgs());
        await page.FindAll(part).First(each => TextOf(each).Contains(words, StringComparison.Ordinal)).ClickAsync(new MouseEventArgs());
        return StoryOf(page);
    }

    private static Task<IElement> CardAsync(IRenderedFragment page, string words) => PressAsync(page, ".sn-built > .piu-built", words);

    private static Task<IElement> TowerAsync(IRenderedFragment page, string name) => PressAsync(page, ".piu-skyline .tower", $"{name}:");

    private static Task<IElement> NumberAsync(IRenderedFragment page, string name) => PressAsync(page, ".sn-numbers > .sn-tile", name);

    private static IElement StoryOf(IRenderedFragment page) => page.Find("dialog[data-sn-story]");

    private static bool IsOpen(IRenderedFragment page) => StoryOf(page).GetAttribute("data-wish")!.StartsWith("open", StringComparison.Ordinal);

    private static string TitleOf(IElement story) => TextOf(story.QuerySelector(".head h2")!);

    private static string LeadOf(IElement story) => string.Join(" / ", story.QuerySelectorAll(".lead").Select(TextOf));

    private static string[] HeadingsOf(IElement story) => story.QuerySelectorAll("h3").Select(TextOf).ToArray();

    private static string[] Under(IElement story, string heading, string row) => story.QuerySelectorAll("section").Single(part => TextOf(part.QuerySelector("h3")!).StartsWith(heading, StringComparison.Ordinal)).QuerySelectorAll(row).Select(PartsOf).ToArray();

    private static string[] Sessions(IElement story, string heading = "The sessions that built it") => Under(story, heading, ".piu-listrow");

    private static string[] Charts(IElement story) => story.QuerySelectorAll(".piu-chartrow").Select(InShort).ToArray();

    private static string InShort(IElement row) => string.Join(" | ", new[] { row.QuerySelector(".name")!.FirstChild!.TextContent, TextOf(row.QuerySelector(".note")!), TextOf(row.QuerySelector(".end")!) });

    private void Climbs(params (DateTimeOffset Night, double From, double To, string[] Titles)[] nights)
    {
        foreach (var (at, from, to, titles) in nights)
        {
            var night = Nights.Night(at, Nights.New(D, 20));
            Doubles(night, from, to);
            Completed(night, titles);
        }
    }

    [Fact]
    [Trait("Verifies", "BUILTON-012")]
    public async Task EveryCardEveryTowerAndEveryNumberOpensItsOwnStoryAndAnotherPressAnother()
    {
        Nights.Night(At(8, 1), [.. Nights.New(S, 20, 5), .. Nights.New(D, 20, 5)]);
        var night = Nights.Night(At(8, 9), [.. Nights.New(S, 21), .. Nights.New(D, 19)]);
        Completed(night, "[D] ADVANCED LV.10");
        Doubles(night, 17_500, 17_710);
        Pumbility(night, 17_190, 17_210);
        Nights.Moved(night, MilestoneKind.SinglesCompetitiveGain, 20.1, 20.4);
        Nights.Moved(night, MilestoneKind.OfficialPumbilityRank, 714, 693, "PUMBILITY");
        var page = Live();
        var titles = new List<string>();

        foreach (var part in new[] { ".sn-built > .piu-built", ".piu-skyline .tower", ".sn-numbers > .sn-tile" })
            for (var at = 0; at < page.FindAll(part).Count; at++)
            {
                await page.FindAll(part)[at].ClickAsync(new MouseEventArgs());
                Assert.True(IsOpen(page));
                titles.Add(TitleOf(StoryOf(page)));
            }

        Assert.Equal(["The first Single 21", "[D] ADVANCED LV.10", "Single 20", "Single 21", "Double 19", "Double 20", "PUMBILITY", "Place in the world", "Singles level"], titles.Except(["DIAMOND LV.2"]));
        Assert.Equal("right", StoryOf(page).GetAttribute("data-side"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-012")]
    [Trait("Verifies", "BUILTON-014")]
    public async Task AStoryIsToldAsOfTheSessionShown()
    {
        Nights.Night(At(9, 1), Nights.New(D, 24, 20));
        var october = Nights.Night(At(10, 1), Nights.New(D, 24));
        Nights.Night(At(11, 1), Nights.New(D, 24, 19));

        var story = await TowerAsync(Live(session: october), "Double 24");

        Assert.StartsWith("21 of 40 charts passed.", LeadOf(story));
        Assert.Equal(["Session 2 Thu 1 Oct +1", "Session 1 Tue 1 Sep +20"], Sessions(story));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task ATitleTellsItsPoolWhoHoldsItHowLongEachRungTookAndWhichSessionsBuiltIt()
    {
        Climbs((At(9, 1), 0, 16_900, [.. PumbilityLadders.For(MixEnum.Phoenix2, PumbilityPool.Doubles).Where(rung => rung.CompletionRequired <= 16_800).Select(rung => rung.Name.ToString())]), (At(9, 14), 16_900, 17_100, ["[D] ADVANCED LV.8"]), (At(10, 2), 17_100, 17_410, ["[D] ADVANCED LV.9"]),
            (At(10, 20), 17_410, 17_410.5, []), (At(11, 25), 17_410.5, 17_707.3, ["[D] ADVANCED LV.10"]));
        Nights.TitleHolders["[D] ADVANCED LV.10"] = 91;

        var story = await CardAsync(Live(), "[D] ADVANCED LV.10");

        Assert.Equal("3 sessions added to it since 2 Oct. Next, EXPERT LV.1: 2%, 293 to go.", LeadOf(story));
        Assert.Equal(["Doubles PUMBILITY 17,707", "Held by 91 players here"], story.QuerySelectorAll(".piu-factrows .fact").Select(PartsOf));
        Assert.Equal(["ADVANCED LV.10 54 days", "ADVANCED LV.9 18 days", "ADVANCED LV.8 13 days", "ADVANCED LV.7 and 16 rungs below 1 Sep"], Under(story, "How long each rung took", "li"));
        Assert.Equal(["Session 5 Wed 25 Nov +296", "Session 4 Tue 20 Oct +0.50", "Session 3 Fri 2 Oct +310"], Sessions(story));
        Assert.Equal("The sessions that built it 3", HeadingsOf(story)[^1]);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task ATitleInTheMakingCountsOnAndTitlesOfOneSessionStandTogether()
    {
        Climbs((At(10, 12), 15_000, 17_410, ["[D] ADVANCED LV.7", "[D] ADVANCED LV.8", "[D] ADVANCED LV.9"]), (At(11, 25), 17_410, 17_602, []));
        var making = await CardAsync(Live(), "[D] ADVANCED LV.10");

        Assert.Equal("Doubles PUMBILITY is 17,602, +192. 98 to go.", LeadOf(making));
        Assert.Equal("ADVANCED LV.10 44 days so far", Under(making, "How long each rung took", "li")[0]);

        var several = await CardAsync(Live(session: Nights.History.Sessions[0].Group.SessionId), "[D] ADVANCED LV.9");

        Assert.Contains("Also completed [D] ADVANCED LV.7, [D] ADVANCED LV.8", PartsOf(several));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task OtherTitlesAreListedWithWhoHoldsThem()
    {
        Nights.Night(At(8, 1), Passes(5));
        Completed(Nights.Night(At(8, 9), Passes(1)), "SCROOGE", "DULKI FOLLOWER");
        Nights.TitleHolders["DULKI FOLLOWER"] = 23;

        var story = await CardAsync(Live(), "2 titles");

        Assert.Equal("The rarest one is held by 1 player here.", LeadOf(story));
        Assert.Equal(["SCROOGE Held by 1 player here", "DULKI FOLLOWER Held by 23 players here"], story.QuerySelectorAll(".piu-listrow").Select(PartsOf));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task TheFirstOfALevelStandsBesideTheFirstOfTheLevelBelow()
    {
        Nights.Night(At(7, 25), New(Chart(S, 24, "QUATTUORUX")).Scoring(887_192));
        Nights.Night(At(10, 7), New(Chart(S, 25, "Dead End")).Scoring(965_779));

        var story = await CardAsync(Live(), "The first Single 25");

        Assert.Equal("Dead End. 74 days after the first S24.", LeadOf(story));
        Assert.Equal(["QUATTUORUX | Sat 25 Jul | ASG887,192", "Dead End | Wed 7 Oct | AAA+SG965,779"], Charts(story));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    [Trait("Verifies", "BUILTON-014")]
    public async Task TheThirdOfAFolderTellsTheFolderAndItsFirstOnes()
    {
        var (one, two, three, open) = (Chart(D, 24, "Digitalis"), Chart(D, 24, "OVERNIGHT FLOWER"), Chart(D, 24, "Eagle Strike"), Chart(D, 24, "Mahika"));
        Nights.Night(At(10, 2), New(one));
        Nights.Night(At(11, 16), New(two));
        Nights.Night(At(11, 25), New(three), Fail(open));
        Debut(three, 3);
        Nights.Fill(D, 24, 139);

        var story = await CardAsync(Live(), "The 3rd Double 24");

        Assert.Equal("3 of 139 charts passed. The first was Digitalis, on 2 Oct. 25 more for 20%.", LeadOf(story));
        Assert.Equal(["The first ones", "Still open", "The sessions that built it 3"], HeadingsOf(story));
        Assert.Equal(["Digitalis | Fri 2 Oct", "OVERNIGHT FLOWER | Mon 16 Nov", "Eagle Strike | Wed 25 Nov", "Mahika | First play"], Charts(story).Select(row => row[..row.LastIndexOf(" | ", StringComparison.Ordinal)]));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task ABetterGradeShowsEachFoldersWayAndThatItCanDrop()
    {
        Nights.Night(At(8, 1), Nights.New(D, 21, 5));
        Folders(Nights.Night(At(8, 5), Nights.New(D, 21, 5)), "D21|20|AA|0|");
        Folders(Nights.Night(At(8, 9), Nights.New(D, 21)), "D21|20|AA+||AA");

        var story = await CardAsync(Live(), "D21 held at AA+");

        Assert.Contains("It can drop when a folder reaches the next part.", LeadOf(story));
        Assert.Equal("Double 21, 20% of it at AA+", Assert.Single(HeadingsOf(story)));
        Assert.Equal(["5 Aug", "9 Aug"], story.QuerySelectorAll(".sn-grades small").Select(TextOf));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task AChartPassedOnTheFifthPlayListsAllFiveWithTheirDaysAndHowFarTheyGot()
    {
        var chart = Chart(S, 21, "Altale");
        var judged = new JudgementCounts(225, 0, 0, 0, 0, 225);
        Play Stopped(int notes) => Fail(chart).Told(row => row with { IsStageBroken = true, Score = null, JudgedNotes = notes, Judgements = judged });
        Nights.Night(At(8, 1), Nights.New(S, 21, 2));
        Nights.Night(At(10, 1, 18, 30), Stopped(225), Stopped(450));
        Nights.Night(At(11, 1), Fail(chart).Scoring(902_416), Fail(chart).Scoring(911_000));
        Nights.Night(At(11, 9), New(chart).Scoring(969_025), new Play(chart.Id, ScoreEventClassification.Played).Scoring(960_000));
        var page = Live();

        var story = await CardAsync(page, "Altale");

        Assert.Equal(("Altale S21", "S21, passed on the 5th try. 39 days after the first try."), (TitleOf(story), LeadOf(story)));
        Assert.Equal(["Thu 1 Oct 6:30 pm Stage break · 25% in P 225 Gr 0 Go 0 B 0 M 0 ×225", "Thu 1 Oct 6:31 pm Stage break · 50% in P 225 Gr 0 Go 0 B 0 M 0 ×225", "Sun 1 Nov 8:00 pm A+ 902,416 Broken", "Sun 1 Nov 8:01 pm A+ 911,000 Broken", "Mon 9 Nov 8:00 pm AAA+ SG 969,025"],
            Under(story, "Every try", "li"));

        await story.QuerySelectorAll(".piu-btn").Single(button => TextOf(button) == "Open the chart").ClickAsync(new MouseEventArgs());
        Assert.False(IsOpen(page));
        Assert.Equal((true, chart), (OfStories(page).Get(dialog => dialog.Visible), OfStories(page).Get(dialog => dialog.Chart)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task AChartStillOpenSaysHowOftenItWasTriedSinceWhen()
    {
        var chart = Chart(D, 27, "ERRORCODE: 0");
        Nights.Night(At(8, 6), [.. Nights.New(D, 20, 3), Fail(chart)]);
        Nights.Night(At(9, 29), Fail(chart), Fail(chart));

        var story = await CardAsync(Live(), "ERRORCODE: 0");

        Assert.Equal("D27, still open. 3 tries since 6 Aug.", LeadOf(story));
        Assert.Equal(3, Under(story, "Every try", "li").Length);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task ScoresTellWhatTheyBeatAndByHowMuch()
    {
        var (past, higher, plate) = (Chart(D, 22, "Cannon X.1"), Chart(D, 21, "Curiosity Overdrive"), Chart(D, 20, "Cygnus"));
        PhoenixBests[past.Id] = 931_247;
        Nights.Night(At(9, 14), New(higher).Scoring(976_638), New(plate).Scoring(980_000));
        Nights.Night(At(11, 16), New(past).Scoring(956_824), Better(higher).Scoring(984_950, 976_638), Better(plate).Scoring(980_000, 980_000));
        var page = Live();

        var phoenix = await CardAsync(page, "past the Phoenix best");
        Assert.Equal("The first scores on Phoenix 2 to beat what was played on Phoenix.", LeadOf(phoenix));
        Assert.Equal(["Cannon X.1 | 931,247 on Phoenix | +25,577"], Charts(phoenix));

        var better = await CardAsync(page, "2 better scores");
        Assert.Equal(["Curiosity Overdrive | 976,638 → 984,950, first passed on 14 Sep | +8,312", "Cygnus | The same score with a better plate, first passed on 14 Sep | Plate"], Charts(better));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task AQuietSessionsChartListsEveryBestFromTheFirstPassOn()
    {
        var chart = Chart(S, 17, "Falling Stars");
        Nights.Night(At(10, 30), New(chart).Scoring(957_622));
        Nights.Night(At(10, 31), Better(chart).Scoring(963_610, 957_622));
        Nights.Night(At(11, 28), Better(chart).Scoring(964_100, 963_610));

        var story = await CardAsync(Live(), "Falling Stars");

        Assert.Equal("S17, first passed with 957,622, better 2 times since. 5,900 to S (next grade).", LeadOf(story));
        Assert.Equal(["Sat 28 Nov, up 490", "Sat 31 Oct, up 5,988", "Fri 30 Oct"], story.QuerySelectorAll(".piu-chartrow .note").Select(TextOf));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task ACardForTheRestOfAKindListsEachOfThem()
    {
        var beaten = Enumerable.Range(0, 6).Select(at => Chart(S, 10 + at, $"Beaten {at}")).ToArray();
        var levels = Enumerable.Range(10, 5).ToArray();
        Nights.Night(At(8, 1), [.. beaten.Select(Fail), .. Nights.New(S, 20, 3)]);
        var night = Nights.Night(At(8, 9), beaten.Select(New).ToArray());
        Folders(night, levels.Select(level => $"S{level}|20|AA|0|").ToArray());
        var page = Live();

        var fails = await CardAsync(page, "3 more passed after a fail");
        Assert.Equal("Each was first tried in an earlier session.", LeadOf(fails));
        Assert.Equal(["Beaten 2 | Try 2", "Beaten 1 | Try 2", "Beaten 0 | Try 2"], Charts(fails).Select(row => row[..row.LastIndexOf(" | ", StringComparison.Ordinal)]));

        var folders = await CardAsync(page, "2 more folders moved up");
        Assert.Equal(["Single 13 1 of 1 passed 20%", "Single 14 1 of 1 passed 20%"], folders.QuerySelectorAll(".piu-listrow").Select(row => PartsOf(row.QuerySelector(".line")!)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-014")]
    public async Task ATowerTellsHowManyOfItsFolderWhatIsMissingAndWhatWasNew()
    {
        Nights.Night(At(8, 1), Nights.New(D, 20, 49));
        Nights.Night(At(8, 9), Nights.New(D, 20, 8));
        Nights.Night(At(8, 20), Nights.New(D, 20, 3));
        Nights.Fill(D, 20, 142);

        var story = await TowerAsync(Live(session: Nights.History.Sessions[1].Group.SessionId), "Double 20");

        Assert.Equal("57 of 142 charts passed. The first was A Song, on 1 Aug. 29 more for 60%.", LeadOf(story));
        Assert.Equal(["New in this session 8", "The sessions that built it 2"], HeadingsOf(story));
        Assert.Equal(new[] { "50th", "51st", "52nd", "53rd", "54th", "55th", "56th", "57th" }.Select(place => $"{place} D20. First play"), story.QuerySelectorAll(".piu-chartrow .note").Select(TextOf).Order());
        Assert.Contains("57", TextOf(story.QuerySelector(".piu-folderbar")!));
        Assert.Contains("40%, 57 charts", TextOf(story.QuerySelector(".piu-climb")!));
    }

    [Theory]
    [Trait("Verifies", "BUILTON-014")]
    [InlineData(true, "44 more for 40%.", "20%, 42 charts")]
    [InlineData(false, "1 more for 20%.", "20%, 43 charts")]
    public async Task ATierWithACardOfTheSessionCountsAsReachedAlsoWhereTheFolderHasGrownSince(bool isTheSession, string ahead, string line)
    {
        Nights.Night(At(8, 1), Nights.New(S, 18, 40));
        Folders(Nights.Night(At(8, 9), Nights.New(S, 18, 2)), "S18|20|AA|0|");
        Nights.Night(At(8, 10), Fail(Nights.Chart(S, 18)));
        Nights.Fill(S, 18, 214);
        var page = Live(session: Nights.History.Sessions[isTheSession ? 1 : 2].Group.SessionId);

        var tower = await TowerAsync(page, "Single 18");

        Assert.Equal($"42 of 214 charts passed. The first was A Song, on 1 Aug. {ahead}", LeadOf(tower));
        Assert.Contains(line, TextOf(tower.QuerySelector(".piu-climb")!));
        if (isTheSession) Assert.Equal(LeadOf(tower), LeadOf(await CardAsync(page, "S18 is 20% passed")));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-012")]
    [Trait("Verifies", "BUILTON-013")]
    public async Task ALevelOfPumbilityOpensTheStoryOfPumbility()
    {
        Pumbility(Nights.Night(At(8, 1), Nights.New(D, 20)), 17_000, 17_190);
        Pumbility(Nights.Night(At(8, 9), Nights.New(D, 20)), 17_190, 17_440);
        var page = Live();

        var story = await CardAsync(page, "DIAMOND LV.3");

        Assert.Equal((true, "DIAMOND LV.3", "17,440, from 17,190. DIAMOND LV.3, 160 to DIAMOND LV.4."), (IsOpen(page), TitleOf(story), LeadOf(story)));
        Assert.Equal(["Session 2 Sun 9 Aug +250", "Session 1 Sat 1 Aug +190"], Sessions(story));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task AFirstOfALevelThatIsOlderThanTheFirstOfTheLevelBelowCountsNoDays()
    {
        Nights.Night(At(9, 1), New(Chart(D, 16, "Known")));
        var night = At(12, 28);
        Nights.Night(night, New(Chart(D, 20, "Never reached")).On(night, At(1, 5)));

        Assert.Equal("Never reached.", LeadOf(await CardAsync(Live(), "The first Double 20")));
    }

    [Theory]
    [Trait("Verifies", "LANG-010")]
    [InlineData("fr-FR", "4 oct.")]
    [InlineData("pt-BR", "4 de out.")]
    public async Task ADateThatEndsInAFullStopEndsItsSentenceInEveryPlace(string language, string day)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        var chart = Chart(D, 27, "ERRORCODE: 0");
        Climbs((At(9, 1), 17_000, 17_110, ["[D] ADVANCED LV.7"]), (At(10, 4), 17_110, 17_210, ["[D] ADVANCED LV.8"]));
        var builtIt = Nights.History.Sessions[^1].Group.SessionId!.Value;
        Pumbility(builtIt, 17_100, 17_190);
        Nights.Moved(builtIt, MilestoneKind.OfficialPumbilityRank, 714, 693, OfficialPumbilityBoardNames.Combined);
        var night = At(10, 1);
        Nights.Night(night, [.. Enumerable.Range(1, 3).Select(evening => New(Nights.Chart(D, 20)).On(night, At(10, evening))), Fail(chart).On(night, At(10, 4, 21))]);
        var moved = Nights.Night(At(10, 9), Fail(chart), Fail(chart));
        Doubles(moved, 17_210, 17_480);
        Completed(moved, "[D] ADVANCED LV.9");
        Nights.Today = Stats(17_190, doubles: 1, place: 693, boardOf: new DateTimeOffset(2026, 10, 4, 3, 0, 0, TimeSpan.Zero));
        var page = Live();

        Assert.StartsWith($"2 sessions added to it since {day} Next, ", LeadOf(await CardAsync(page, "[D] ADVANCED LV.9")), StringComparison.Ordinal);
        Assert.Equal($"D27, still open. 3 tries since {day}", LeadOf(await CardAsync(page, "ERRORCODE: 0")));
        Assert.EndsWith($"It last moved on {day}", LeadOf(await NumberAsync(page, "PUMBILITY")), StringComparison.Ordinal);
        Assert.Contains($"against the board of {day} Everybody", LeadOf(await NumberAsync(page, "World")), StringComparison.Ordinal);
        Assert.Contains($"{day} Official import", TextOf(Live(session: Nights.History.Sessions[2].Group.SessionId).Find(".sn-plays")), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "LANG-010")]
    public void ATimeThatEndsInAFullStopEndsItsSentenceToo()
    {
        Nights.Night(At(8, 1), Nights.New(S, 15));
        March = new MoMOnRamp(null, null, new MoMSessionCandidate(Guid.NewGuid(), ChartType.Single, 40, TimeSpan.FromMinutes(80), TimeSpan.FromMinutes(25), At(8, 1), At(8, 1, 21), 0));

        var clockWithFullStops = new CultureInfo("es-MX") { DateTimeFormat = { ShortTimePattern = "h:mm tt", PMDesignator = "p.m." } };

        var said = In(clockWithFullStops, () => TextOf(Live().Find("[data-sn-live]")));

        Assert.Contains("8:00 p.m. Official import", said, StringComparison.Ordinal);
        Assert.Contains("9:00 p.m. 40 charts", said, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-014")]
    public async Task SeveralFoldersAreToldAsOneWithoutTheBarAndNothingPassedSaysSo()
    {
        var tried = Chart(S, 21, "Love Witch");
        Nights.Night(At(8, 1), [New(Chart(S, 5, "Easy")), .. Nights.New(S, 6, 2), .. Nights.New(S, 20, 3), Fail(tried)]);
        Nights.Fill(S, 5, 10);
        Nights.Fill(S, 6, 12);
        var page = Live();

        var low = await TowerAsync(page, "Singles up to 6");
        Assert.Equal("3 of 22 charts passed. The first was Easy S5, on 1 Aug.", LeadOf(low));
        Assert.Empty(low.QuerySelectorAll(".piu-folderbar"));

        var none = await TowerAsync(page, "Single 21");
        Assert.Equal("Nothing passed here yet.", LeadOf(none));
        Assert.Equal(["Tried in this session"], HeadingsOf(none));
        Assert.StartsWith("Love Witch | First play", Assert.Single(Charts(none)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    public async Task PumbilityTellsItsLevelThePlaysThatAddedAndHowLongEachGemTook()
    {
        var added = Nights.New(S, 21, 3);
        Pumbility(Nights.Night(At(9, 3), Nights.New(D, 20)), 0, 16_900);
        Completed(Nights.Night(At(9, 6), Nights.New(D, 20)), "[P.B] DIAMOND");
        Pumbility(Nights.History.Sessions[^1].Group.SessionId!.Value, 16_900, 17_020);
        Pumbility(Nights.Night(At(10, 23), Nights.New(D, 20)), 17_020, 17_717.6);
        Pumbility(Nights.Night(At(11, 25), [.. added, .. Nights.New(S, 21)]), 17_717.6, 17_740.4);
        foreach (var (play, at) in added.Select((play, at) => (play, at)))
            Nights.Earned(Nights.Charts.Single(chart => chart.Id == play.Chart), HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 5 + at, PumbilityGain: 7.38 + at));

        var story = await NumberAsync(Live(), "PUMBILITY");

        Assert.Equal("17,740, from 17,718. DIAMOND LV.4 since 23 Oct, 60 to DIAMOND LV.5.", LeadOf(story));
        Assert.Contains("[P.B] RED BERYL 72% → 74%, 17,740 of 18,000 rating", PartsOf(story.QuerySelector(".piu-factrows")!));
        Assert.Equal(["960,000, #7 of the fifty | +9.3", "960,000, #6 of the fifty | +8.3", "960,000, #5 of the fifty | +7.3"], Charts(story).Select(row => row["A Song | ".Length..]));
        Assert.Equal(["DIAMOND 3 days", "PLATINUM and 3 rungs below 3 Sep"], Under(story, "How long each rung took", "li"));
        Assert.Equal(["Session 4 Wed 25 Nov +22", "Session 3 Fri 23 Oct +697", "Session 2 Sun 6 Sep +120", "Session 1 Thu 3 Sep +16,900"], Sessions(story));
        Assert.Equal(3, story.QuerySelectorAll(".piu-climb .cols > i").Length);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    public async Task ANumberThatStoodStillSaysWhenItLastMoved()
    {
        Pumbility(Nights.Night(At(11, 16), Nights.New(D, 20)), 17_590, 17_710);
        Nights.Night(At(11, 17), Nights.New(D, 20));

        Assert.Equal("17,710. DIAMOND LV.4 since 16 Nov, 90 to DIAMOND LV.5. It last moved on 16 Nov.", LeadOf(await NumberAsync(Live(), "PUMBILITY")));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    public async Task ALevelTellsWhatItIsMadeOfAndAPlaceWhichBoardItWasWorkedOutAgainst()
    {
        var (first, second) = (Nights.Night(At(11, 16), Nights.New(S, 20)), Nights.Night(At(11, 25), Nights.New(S, 21)));
        Nights.Moved(first, MilestoneKind.SinglesCompetitiveGain, 20.9, 21.04);
        Nights.Moved(second, MilestoneKind.SinglesCompetitiveGain, 21.04, 21.07);
        Nights.Moved(first, MilestoneKind.OfficialPumbilityRank, 721, 713, OfficialPumbilityBoardNames.Singles);
        Nights.Moved(second, MilestoneKind.OfficialPumbilityRank, 713, 693, OfficialPumbilityBoardNames.Singles);
        Nights.Earned(Nights.Charts[1], HighlightFlags.OfficialBoardPlacement, new HighlightDetail(OfficialAsOf: new DateTimeOffset(2026, 11, 22, 3, 0, 0, TimeSpan.Zero)));
        var page = Live();

        var level = await NumberAsync(page, "Singles level");
        Assert.Equal("Past 21 since 16 Nov. It’s the average of the fifty best Singles passes, each counted by its level and score.", LeadOf(level));
        Assert.Equal(["Session 2 Wed 25 Nov +0.03", "Session 1 Mon 16 Nov +0.14"], Sessions(level));

        var place = await NumberAsync(page, "World");
        Assert.Equal("~#693 on the game’s own Singles PUMBILITY board, worked out against the board of 22 Nov. Everybody on it moves, so a place can fall between two sessions.", LeadOf(place));
        Assert.Equal(["Session 2 Wed 25 Nov, board of 22 Nov ~#693", "Session 1 Mon 16 Nov ~#713"], Sessions(place, "After each session"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    [Trait("Verifies", "SESSION-008")]
    public async Task WhileItIsBeingWorkedOutANumberTellsOfTheSessionBefore()
    {
        Pumbility(Nights.Night(At(7, 12), Nights.New(D, 20)), 17_590, 17_710);
        var newest = Nights.Night(At(7, 13), Nights.New(D, 20));
        var now = new DateTimeOffset(2026, 7, 13, 0, 0, 0, TimeSpan.Zero);
        Stored.Add(new ScoreSessionRecord(newest, Reno, MixEnum.Phoenix2, "officialImport", null, null, now.AddMinutes(-3), now.AddMinutes(-2), 1, 1, 0));
        var page = Live();

        var pumbility = await NumberAsync(page, "PUMBILITY");
        Assert.Equal("17,710, from 17,590. DIAMOND LV.4, 90 to DIAMOND LV.5.", LeadOf(pumbility));
        Assert.Equal(["Session 1 Sun 12 Jul +120"], Sessions(pumbility));

        Assert.Equal(["First play"], (await TowerAsync(page, "Double 20")).QuerySelectorAll(".piu-chartrow .note").Select(TextOf));
    }

    private Chart[] EnteredWeekly(DateTimeOffset night, params (string Song, int Level, int Place, int Now, bool IsRunning)[] charts)
    {
        var entered = charts.Select(each => Chart(D, each.Level, each.Song)).ToArray();
        Nights.Night(night, entered.Select(chart => New(chart).Scoring(946_298)).ToArray());
        foreach (var (chart, told) in entered.Zip(charts)) Nights.Placed(chart, night.AddHours(1), told.Place, told.Now, players: 41, isRunning: told.IsRunning, score: 946_298);
        return entered;
    }

    [Fact]
    [Trait("Verifies", "BUILTON-021")]
    public async Task WeeklyChartsTellEachPlaceWhereItEndedAndTheWeeksBefore()
    {
        EnteredWeekly(At(10, 6), ("October", 20, 2, 2, false));
        EnteredWeekly(At(11, 17), ("One", 20, 1, 1, false), ("Two", 21, 4, 5, false));
        EnteredWeekly(At(11, 25), ("Burn Out", 23, 1, 3, false), ("Hi Bi", 21, 2, 2, true), ("INFINITY", 19, 1, 1, true));

        var story = await CardAsync(Live(), "1st on 2 of 3 Weekly Charts");

        Assert.Equal("Each week has one chart for every level from 10 up, and a score on one enters its board by itself.", LeadOf(story));
        Assert.Equal(["Burn Out | 946,298. Ended 3rd of 41 | 1st", "INFINITY | 946,298. Now 1st of 41 | 1st", "Hi Bi | 946,298. Now 2nd of 41 | 2nd"], Charts(story));
        Assert.Equal([true, true, false], story.QuerySelectorAll(".piu-chartrow .sn-gave").Select(place => place.HasAttribute("data-first")));
        Assert.Equal(["Leaderboards: Week of 16 Nov 2 charts, 1st on 1", "Leaderboards: Week of 5 Oct 1 chart"], Under(story, "The weeks before", ".piu-listrow"));
        Assert.Equal(["Leaderboards: Week of 5 Oct", "Charts entered, 1st places bright", "23 Nov"], story.QuerySelectorAll(".ends > span").Select(TextOf));
        Assert.Equal(8, story.QuerySelectorAll(".piu-climb .cols > i").Length);
        Assert.Equal("/WeeklyCharts", story.QuerySelector("a[href]")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-021")]
    public async Task OnlyTheTwelveWeeksBeforeAreListed()
    {
        for (var week = 0; week < 15; week++) EnteredWeekly(At(8, 3).AddDays(week * 7), ($"Week {week}", 20, 3, 3, false));

        var story = await CardAsync(Live(), "3rd on a Weekly Chart");

        Assert.Equal((12, "Leaderboards: Week of 2 Nov 1 chart", "Leaderboards: Week of 17 Aug 1 chart"), (Under(story, "The weeks before", ".piu-listrow").Length, Under(story, "The weeks before", ".piu-listrow")[0], Under(story, "The weeks before", ".piu-listrow")[^1]));
    }

    [Theory]
    [Trait("Verifies", "BUILTON-021")]
    [InlineData(false, "One chart a day for everybody. A score on it enters by itself.")]
    [InlineData(true, "One chart a day for everybody. On this one the lowest pass wins. A score on it enters by itself.")]
    public async Task TheDailyStepListsEveryOneSoFar(bool isLimbo, string lead)
    {
        var (first, second, later) = (Chart(D, 18, "INVASION"), Chart(D, 21, "Earendel"), Chart(D, 19, "Overblow"));
        foreach (var (chart, day) in new[] { (first, 11), (second, 13), (later, 17) }) Nights.Night(At(11, day), New(chart).Scoring(990_170));
        Nights.OnTheDay(first, At(11, 11), 1, 1, score: 990_170);
        Nights.OnTheDay(second, At(11, 13), 2, 3, isLimbo, score: 720_000);
        Nights.OnTheDay(later, At(11, 17), 1, 1);

        var story = await CardAsync(Live(session: Nights.History.Sessions[1].Group.SessionId), "Daily Step");

        Assert.Equal(lead, LeadOf(story));
        Assert.Equal(["Every one so far"], HeadingsOf(story));
        Assert.Equal(["Earendel | Fri 13 Nov, 720,000 | 2nd of 3", "INVASION | Wed 11 Nov, 990,170 | 1st of 1"], Charts(story));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-021")]
    [Trait("Verifies", "HARDMODE-017")]
    public async Task HardmodeTellsItsThreeLaddersWhatAddedToThemAndWhichSessions()
    {
        Settings[HardmodeOptIn.SettingKey] = "true";
        var (xeroize, poseidon) = (Chart(D, 18, "Xeroize"), Chart(D, 16, "Poseidon"));
        Nights.Moved(Nights.Night(At(9, 17), Nights.New(D, 20)), MilestoneKind.HardmodePumbilityGain, 0, 4_100);
        var night = Nights.Night(At(11, 16), New(poseidon).Scoring(997_094), New(xeroize).Scoring(999_239), Nights.New(D, 20)[0]);
        Nights.Moved(night, MilestoneKind.HardmodePumbilityGain, 4_000, 4_700, "80|390");
        Nights.Moved(night, MilestoneKind.HardmodePumbilityGain, 4_700, 5_000, "73|383");
        Nights.Moved(night, MilestoneKind.HardmodeDoublesPumbilityGain, 4_900, 5_331);
        Nights.Earned(poseidon, HighlightFlags.HardmodeTop50, new HighlightDetail(HardmodeRank: 24, HardmodeGain: 318.4));
        Nights.Earned(xeroize, HighlightFlags.HardmodeTop50, new HighlightDetail(HardmodeRank: 12, HardmodeGain: 333.9));

        var story = await CardAsync(Live(), "[P.B] BRONZE");

        Assert.StartsWith("PUMBILITY once more, over the charts almost nobody holds in a top 50.", LeadOf(story), StringComparison.Ordinal);
        Assert.Equal(["Hardmode PUMBILITY 5,000", "Place here 73rd of 383"], story.QuerySelectorAll(".piu-factrows .fact").Select(PartsOf));
        Assert.Equal(["[P.B] BRONZE 5,000 of 10,000 rating, 40% → 50%", "[D] INTERMEDIATE LV.2 5,331 of 6,000 rating, 0% → 33%"], story.QuerySelectorAll(".piu-progress > .line").Select(PartsOf));
        Assert.Contains("These ladders are priced against Hardmode charts only. What is Hardmode?", TextOf(story), StringComparison.Ordinal);
        Assert.Equal("/Pumbility/Hardmode", story.QuerySelector("a[href]")!.GetAttribute("href"));
        Assert.Equal(["Xeroize | 999,239, #12 of the fifty | +333", "Poseidon | 997,094, #24 of the fifty | +318"], Charts(story));
        Assert.Equal(["Session 2 Mon 16 Nov +1,000", "Session 1 Thu 17 Sep +4,100"], Sessions(story));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-016")]
    public async Task ASessionInAStoryIsShownAndTheOneBeforeSessionsWereKeptCannotBePressed()
    {
        Nights.BeforeSessions(At(7, 1), Nights.New(D, 20, 2));
        var ids = Enumerable.Range(1, 20).Select(day => Nights.Night(At(8, day), Nights.New(D, 20))).ToArray();
        var page = Live();
        var story = await TowerAsync(page, "Double 20");
        var rows = story.QuerySelectorAll(".piu-list > .piu-listrow");

        Assert.Equal((21, "Session 20 Thu 20 Aug +1", "Before sessions were kept Wed 1 Jul +2"), (rows.Length, PartsOf(rows[0]), PartsOf(rows[^1])));
        Assert.Equal(20, story.QuerySelectorAll(".piu-list button").Length);
        Assert.Null(rows[^1].QuerySelector("button"));

        await rows[6].QuerySelector("button")!.ClickAsync(new MouseEventArgs());

        Assert.False(IsOpen(page));
        Assert.StartsWith("Session 14, ", page.Find("h1").TextContent);
        Assert.Equal($"/Player/{Reno}/Sessions?session={ids[13]}", JSInterop.Invocations["history.replaceState"][^1].Arguments[2]);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    [Trait("Verifies", "SESSION-018")]
    [Trait("Verifies", "DETAILS-023")]
    public async Task AChartOpensOverTheStoryWithTheOthersOfItsListAndTheStoryIsThereAgainOnceItIsClosed()
    {
        Nights.Night(At(8, 1), Nights.New(D, 20, 2));
        var page = Live();
        var story = await TowerAsync(page, "Double 20");

        await story.QuerySelector(".piu-chartrow .name")!.ClickAsync(new MouseEventArgs());
        Assert.False(IsOpen(page));
        Assert.Equal((true, MixEnum.Phoenix2, Reno), (OfStories(page).Get(dialog => dialog.Visible), OfStories(page).Get(dialog => dialog.Mix), OfStories(page).Get(dialog => dialog.BoardSubject)));
        Assert.Equal(story.QuerySelectorAll(".piu-chartrow .name").Select(name => name.FirstChild!.TextContent), OfStories(page).Get(dialog => dialog.List)!().Select(each => each.Chart.Song.Name.ToString()));

        await page.InvokeAsync(() => OfStories(page).Get(dialog => dialog.VisibleChanged).InvokeAsync(false));
        Assert.True(IsOpen(page));
    }

    [Fact]
    [Trait("Verifies", "SESSION-016")]
    public async Task OnlyPeersOfEarlierPlaysAreAskedForAndEveryScoreHasItsColor()
    {
        var (first, second) = (Chart(D, 24, "Digitalis"), Chart(D, 24, "OVERNIGHT FLOWER"));
        Nights.Night(At(10, 2), New(first).Scoring(948_171));
        Nights.Night(At(11, 16), New(second).Scoring(954_731));
        Debut(second, 2);
        foreach (var score in new[] { new ScoreOnChart(first.Id, 948_171), new ScoreOnChart(second.Id, 954_731) }) Standings[score] = Fourth(Source(PeerSourceKind.CompetitiveLevel));
        var page = Live();
        Mediator.Invocations.Clear();

        var story = await CardAsync(page, "The 2nd Double 24");

        Assert.All(story.QuerySelectorAll(".piu-chartrow .piu-score"), score => Assert.Contains("--score:", score.GetAttribute("style")));
        var asked = Assert.Single(Mediator.Invocations.Select(call => call.Arguments[0]).OfType<IBaseRequest>());
        Assert.Equal([new ScoreOnChart(first.Id, 948_171)], Assert.IsType<GetPeerStandingsForScoresQuery>(asked).Scores);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task OnPhoenixNotEverySessionBehindATitleIsKnownSoNothingIsSaidOfHowMany()
    {
        Nights = new SkylineNights(MixEnum.Phoenix);
        var titles = TitleLists.For(MixEnum.Phoenix)!.BuildList().OfType<PhoenixDifficultyTitle>().GroupBy(title => (int)title.Level).First(level => level.Count() > 1).OrderBy(title => title.CompletionRequired).Select(title => title.Name.ToString()).ToArray();
        Completed(Nights.Night(At(8, 1), Nights.New(D, 20)), titles[..^1]);
        Completed(Nights.Night(At(8, 9), Nights.New(D, 20)), titles[^1]);

        var story = await CardAsync(Live(), titles[^1]);

        Assert.Equal("", LeadOf(story));
        Assert.Equal(["How long each rung took", "Sessions that added to it"], HeadingsOf(story));
        Assert.Equal(["Held by"], story.QuerySelectorAll("dt").Select(TextOf));
        Assert.Equal(["Session 2 Sun 9 Aug", "Session 1 Sat 1 Aug"], Sessions(story, "Sessions that added to it"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task OnPhoenixASessionThatCompletedATitleIsListedWithoutAnAmountBecauseNobodyKeptIt()
    {
        Nights = new SkylineNights(MixEnum.Phoenix);
        Completed(Nights.Night(At(7, 12), Nights.New(D, 20)), "Advanced Lv. 7");
        Completed(Nights.Night(At(7, 28), Nights.New(D, 20)), "Advanced Lv. 8");
        Nights.Moved(Nights.Night(At(8, 9), Nights.New(D, 20)), MilestoneKind.TitleProgress, .14, .2, "22|38500|52500", "Advanced Lv. 9");
        Nights.Moved(Nights.Night(At(8, 10), Nights.New(D, 20)), MilestoneKind.TitleProgress, .2, .4, "22|42000|52500", "Advanced Lv. 9");
        var page = Live();

        Assert.Equal(["Session 4 Mon 10 Aug +3,500", "Session 3 Sun 9 Aug +1,050", "Session 2 Tue 28 Jul"], Sessions(await CardAsync(page, "Advanced Lv. 9"), "Sessions that added to it"));
        Assert.Equal(["Session 2 Tue 28 Jul", "Session 1 Sun 12 Jul"], Sessions(await CardAsync(Live(session: Nights.History.Sessions[1].Group.SessionId), "Advanced Lv. 8"), "Sessions that added to it"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    public async Task OnRiseALevelTellsOfHalfDoubles()
    {
        Nights = new SkylineNights(MixEnum.Rise);
        Nights.Moved(Nights.Night(At(8, 1), Nights.New(ChartType.HalfDouble, 20)), MilestoneKind.DoublesCompetitiveGain, 1, 21.4);

        var story = await NumberAsync(Live(), "Half-Doubles level");

        Assert.Equal(("Half-Doubles level", "It’s the average of the fifty best Half-Doubles passes, each counted by its level and score."), (TitleOf(story), LeadOf(story)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    [Trait("Verifies", "SESSION-027")]
    public async Task AfterEachSessionABoardIsNamedOnlyWhereThePlaceWasWorkedOutAgainstIt()
    {
        var boards = new[] { (At(11, 16), Taken(15)), (At(11, 18), Taken(15)), (At(11, 25), Taken(22)) };
        foreach (var (night, board) in boards)
        {
            var session = Nights.Night(night, Nights.New(D, 20));
            Nights.Earned(Nights.Charts[^1], HighlightFlags.OfficialBoardPlacement, new HighlightDetail(OfficialAsOf: board));
            if (night == boards[0].Item1) Nights.Moved(session, MilestoneKind.OfficialPumbilityRank, 721, 710, OfficialPumbilityBoardNames.Doubles);
        }

        Nights.Today = Stats(placeOnDoubles: 714, boardOf: Taken(23));
        var page = Live();

        Assert.Equal("Doubles board, 23 Nov", TextOf(page.Find("[data-number=World] small")));
        var story = await NumberAsync(page, "World");
        Assert.StartsWith("~#714 on the game’s own Doubles PUMBILITY board, worked out against the board of 23 Nov.", LeadOf(story));
        Assert.Equal(["Session 3 Wed 25 Nov, board of 23 Nov ~#714", "Session 2 Wed 18 Nov ~#710", "Session 1 Mon 16 Nov, board of 15 Nov ~#710"], Sessions(story, "After each session"));

        var older = Live(session: Nights.History.Sessions[1].Group.SessionId);
        Assert.Equal("Doubles board", TextOf(older.Find("[data-number=World] small")));

        static DateTimeOffset Taken(int day) => new(2026, 11, day, 3, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-014")]
    [Trait("Verifies", "SESSION-032")]
    public async Task OnAnOldMixAFolderHasNoGradesAndNoTiers()
    {
        Nights = new SkylineNights(MixEnum.XX);
        Nights.BeforeSessions(At(8, 1), Nights.New(S, 15, 3));
        Nights.Fill(S, 15, 20);

        var story = await TowerAsync(Live(), "Single 15");

        Assert.Equal("3 of 20 charts passed. The first was A Song, on 1 Aug.", LeadOf(story));
        Assert.Empty(story.QuerySelectorAll(".piu-folderbar"));
        Assert.Equal(["New in this session 3", "The sessions that built it 1"], HeadingsOf(story));
    }

    private static CapturedParameterView<ChartDetailsDialog> OfStories(IRenderedFragment page) => page.FindComponents<Stub<ChartDetailsDialog>>()[^1].Instance.Parameters;
}
