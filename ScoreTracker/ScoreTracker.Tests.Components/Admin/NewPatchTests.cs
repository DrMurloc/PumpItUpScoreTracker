using System.Linq;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Domain.Records;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Admin.Parts;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class NewPatchTests : AdminTestBase
{
    private const string TheRun = "Look for a new patch";

    private static readonly PatchGatheringRecord Begun = new(Now);

    private static readonly PatchGatheringRecord Gathered = Begun with
    {
        Step = PatchStep.Agreement, Notice = new NoticeInNumbers("1.05.0", 10, 10, 90), Videos = new VideosInNumbers(66, 90, 90), Boards = new BoardsInNumbers(10, 10), Catalog = new CatalogInNumbers(8, 2, 0, 0), Disagreements = 1
    };

    private IRenderedFragment Open() => Open<PartPage>("/Admin/Charts", ("Part", "Charts"));

    private static AngleSharp.Dom.IElement Panel(IRenderedFragment page) => page.Find("#do-new-patch");

    private static AngleSharp.Dom.IElement TheButton(IRenderedFragment page) => Panel(page).QuerySelectorAll(".act button").Single();

    private static (string State, string Words)[] Steps(IRenderedFragment page) => Panel(page).QuerySelectorAll(".piu-ticksteps > li").Select(step => (step.GetAttribute("data-state")!, Words(step.QuerySelector("div")!))).ToArray();

    private static PatchSongRecord Song(string name, string charts, PatchStanding standing = PatchStanding.New, params PatchDisagreement[] disagreements)
    {
        return new PatchSongRecord(name, standing, charts.Split(' ').Select(chart => new PatchChartRecord(Chart(chart), "video", "SUNNY", null)).ToArray(), disagreements)
        {
            Artist = "Example (예시)", Category = "XROSS", Channel = Channel.Xross, Bpm = Bpm.From(175), Type = SongType.Arcade, KoreanName = "예시", Length = TimeSpan.FromSeconds(120), Jacket = new Uri("https://piugame.com/data/song_img2/aaaa.png")
        };
    }

    private static UpdateChart Chart(string written) => new(written[0] switch { 'S' => ChartType.Single, 'D' => ChartType.Double, _ => ChartType.CoOp }, int.Parse(written[1..]));

    private void GivenAPlan(params PatchSongRecord[] songs) => Patch = Patch with { Gathering = Gathered, Plan = new PatchPlanRecord("1.05.0", new DateOnly(2027, 1, 27), songs, []) };

    private string Said(params PatchDisagreement[] disagreements)
    {
        GivenAPlan(Song("Skyfall", "S17", disagreements: disagreements));
        return string.Join(" | ", Panel(Open()).QuerySelectorAll(".told > p").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "ADMIN-007")]
    public void ItStandsFirstOnChartsAndSaysWhatCameInLast()
    {
        var page = Open();

        Assert.Equal(["New patch", "By hand", "By itself"], page.FindAll(".ad-two > div .piu-panel h2").Select(Words));
        Assert.Equal("1.04.0 is in 23 December: 10 songs, 90 charts.", Words(Panel(page).QuerySelector(".words")!));
        Assert.Equal("Look for the next one", Words(TheButton(page)));
        Assert.Empty(Steps(page));
        Assert.Empty(Open<PartPage>("/Admin/Ratings", ("Part", "Ratings")).FindAll("#do-new-patch"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "PATCH-002")]
    public async Task ThePressIsOneOfTheRunLogAndItsButtonIsOffWhileItRuns()
    {
        var page = Open();

        await TheButton(page).ClickAsync(new MouseEventArgs());

        Assert.Equal((TheRun, new GatherPatchCommand()), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));
        await TheButton(page).ClickAsync(new MouseEventArgs());
        Assert.Single(Pressed);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-008")]
    [Trait("Verifies", "ADMIN-020")]
    public void TheBoxFindsItAndItsAddressMarksIt()
    {
        var find = new AllThatCanBeFound([], [], [], Now).Find("new patch")!.All[0];

        Assert.Equal(("Look for a new patch", "/Admin/Charts?do=new-patch"), (find.Name, find.Href));
        Assert.Equal("do-new-patch", Open<PartPage>(find.Href!, ("Part", "Charts")).Find("[data-flash]").Id);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task WithoutAKeyTheButtonIsOffAndSaysSo()
    {
        Patch = Patch with { HasKey = false };

        var page = Open();

        Assert.True(TheButton(page).HasAttribute("disabled") || TheButton(page).GetAttribute("aria-disabled") == "true");
        Assert.Contains("The site has no key for YouTube (YouTube:ApiKey).", Words(Panel(page).QuerySelector(".act")!));
        await TheButton(page).ClickAsync(new MouseEventArgs());
        Assert.Empty(Pressed);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task TheButtonIsOffWhileTheWeeklyImportRunsAndOnAgainAfterIt()
    {
        var import = Run(AdminParts.ReadsTheBoards, Now) with { EndedAt = null, Outcome = null };
        GivenRun(import);
        var page = Open();
        Assert.Contains("Sunday’s read of the boards is running", Words(Panel(page).QuerySelector(".act")!));

        await HearAsync(Run(AdminParts.ReadsTheBoards, Now, id: import.Id));

        Assert.Equal("Look for the next one", Words(Panel(page).QuerySelector(".act")!));
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public void WithNothingNewerItSaysSoInOneStep()
    {
        Patch = Patch with { Gathering = Begun with { Nothing = new NothingNewer("1.04.0", []) } };
        Assert.Equal([("done", "Read PIUGAME’s notices Nothing newer than 1.04.0")], Steps(Open()));

        Patch = Patch with { Gathering = Begun with { Nothing = new NothingNewer("1.04.0", ["1.04.1"]) } };
        Assert.Equal("Read PIUGAME’s notices Nothing newer than 1.04.0 with a song in it. 1.04.1 only changes what’s there", Steps(Open()).Single().Words);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task APageOpenedInTheMiddleHasTheStepsSoFarAndTicksOffTheRest()
    {
        Patch = Patch with { Gathering = Begun with { Step = PatchStep.Boards, Notice = new NoticeInNumbers("1.02.0", 21, 6, 52), Videos = new VideosInNumbers(125, 172, 171) } };
        var page = Open();

        Assert.Equal(
        [
            ("done", "Read PIUGAME’s notice 1.02.0: 21 songs, 6 of them with their charts"), ("done", "Find the videos on YouTube 125 videos, and all but one of 172 charts have exactly one"), ("running", "Take names and jackets from PIUGAME"),
            ("waiting", "Look for them in the catalog"), ("waiting", "Settle what doesn’t agree")
        ], Steps(page));
        Assert.Contains("You can leave, this goes on.", Words(Panel(page)));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));

        Patch = Patch with { Gathering = Gathered };
        await Hub.PublishAsync(UiTopics.NewPatch, new PatchGatheringChangedEvent());

        Assert.Equal(["1.05.0: 10 songs, 90 charts", "66 videos, and every chart has exactly one", "10 jackets, 10 Korean names", "8 are new. 2 came from RISE and join their charts", "1 thing doesn’t agree"],
            Panel(page).QuerySelectorAll(".piu-ticksteps small").Select(Words));
        Assert.Null(TheButton(page).GetAttribute("aria-busy"));
        Assert.Contains("Looked 10:00 AM.", Words(Panel(page)));
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public void AStepThatFailedSaysWhyTheOnesAfterItNeverBeganAndThePressIsOfferedAgain()
    {
        Patch = Patch with { Gathering = Begun with { Step = PatchStep.Videos, Notice = new NoticeInNumbers("1.05.0", 10, 10, 90), StoppedBy = "YouTube answered 403, quotaExceeded.\n   at Example()" } };
        GivenRun(Run(TheRun, Now, RunOutcome.Crashed, RunKind.Press, "YouTube answered 403, quotaExceeded."));

        var page = Open();

        Assert.Equal(["done", "failed", "waiting", "waiting", "waiting"], Steps(page).Select(step => step.State));
        Assert.Equal("Find the videos on YouTube YouTube answered 403, quotaExceeded.", Steps(page)[1].Words);
        Assert.False(TheButton(page).HasAttribute("disabled"));
        Assert.Empty(Panel(page).QuerySelectorAll(".piu-workrun"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public void ARestartInTheMiddleIsSaidAsWhatItWas()
    {
        GivenRun(Run(TheRun, Now.AddHours(-1), RunOutcome.CutShort, RunKind.Press));

        Assert.Contains("A restart cut it off.", Words(Panel(Open())));
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    public void TheGatheredUpdateIsShownWithEverySong()
    {
        GivenAPlan(Song("Onslaught", "S14 D27") with { Bpm = Bpm.From(82.8571m, 145) }, Song("Save Yourself", "S4 C2", PatchStanding.Joins), Song("Until Defined", "S12") with { Jacket = null, Channel = null, Category = "EDM", Artist = null, Bpm = null }, Song("In Before", "S1", PatchStanding.IsIn));

        var panel = Panel(Open());

        Assert.Equal("1.05.0 is out 27 January: 3 songs, 5 charts. They’re gathered here, and nothing is added yet.", Words(panel.QuerySelector(".words")!));
        Assert.Equal(["Onslaught Example (예시) · Xross · 82.86 to 145 BPM", "Save Yourself Example (예시) · Xross · 175 BPM · from RISE", "Until Defined no artist · no channel for “EDM” · no BPM"], panel.QuerySelectorAll(".ad-songs .words").Select(Words));
        Assert.Equal(["Single 14, Double 27", "Single 4, Co-op, 2 players", "Single 12"], panel.QuerySelectorAll(".ad-songs .balls").Select(balls => string.Join(", ", balls.QuerySelectorAll("img").Select(ball => ball.GetAttribute("alt")))));
        Assert.Equal(2, panel.QuerySelectorAll(".ad-songs img.piu-jacket[src='https://piugame.com/data/song_img2/aaaa.png']").Length);
        Assert.Empty(panel.QuerySelectorAll(".told"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-008")]
    public void WhatDoesNotAgreeIsSaidInWordsWithWhatEachSourceSays()
    {
        PatchVideoRecord video = new("id", "Skyfall (스카이폴) S19");

        Assert.Equal("Skyfall The notice says 129 BPM. All eight videos say 119.", Said(new TwoSpeeds("129", [("119", 8)])));
        Assert.Equal("Skyfall Its videos don’t agree on the BPM. Of its videos, seven say 175 and one says 157.", Said(new TwoSpeeds(null, [("175", 7), ("157", 1)])));
        Assert.Equal("Skyfall CO-OP x2 has no official video.", Said(new NotOneVideo(Chart("C2"), [])));
        Assert.Equal("Skyfall S17, S20 and D22 have no official video. Its Korean name, 스카이폴, is also that of Starfall.", Said(new NotOneVideo(Chart("S17"), []), new NotOneVideo(Chart("S20"), []), new KoreanNameTaken("스카이폴", ["Starfall"]), new NotOneVideo(Chart("D22"), [])));
        Assert.Equal("Skyfall S17 has two videos: “Skyfall (스카이폴) S19” and “Skyfall (스카이폴) S19”.", Said(new NotOneVideo(Chart("S17"), [video, video])));
        Assert.Equal("Skyfall A video shows S19, which the notice doesn’t list: “Skyfall (스카이폴) S19”.", Said(new VideoOfNoChart(video, Chart("S19"))));
        Assert.Equal("Skyfall PIUGAME’s boards have D21, and the update doesn’t. The update has D20, and PIUGAME’s boards don’t.", Said(new OtherChartsOnTheBoards([Chart("D21")], [Chart("D20")])));
        Assert.Equal("Skyfall It isn’t on PIUGAME’s boards, so it has no jacket and no Korean name.", Said(new NotOneBoardSong([])));
        Assert.Equal("Skyfall The catalog has Skyfall 2 by the same artist. It may be the same song.", Said(new SomethingLikeIt(["Skyfall 2"])));
        Assert.Equal("Skyfall The catalog has it already, on Phoenix, XX, Prime 2 and 1 more.", Said(new OnOtherMixes([MixEnum.Prime, MixEnum.XX, MixEnum.Prime2, MixEnum.Phoenix])));
        Assert.Equal("Skyfall S17 is more than one level from the RISE single it may come from: S19.", Said(new PairLeftOpen(Chart("S17"), [19])));
        Assert.Equal("Skyfall The catalog has “SKYFALL” from RISE, by Somebody Else. It may be another song.", Said(new SameNameByAnother("SKYFALL", "Somebody Else")));
        Assert.Equal("Skyfall RISE also has S7 and S17, which no chart of the update comes from.", Said(new RiseSinglesLeft([7, 17])));
        Assert.Equal("Skyfall No video says who made S17 and D20.", Said(new NothingSays(PatchDetail.StepArtist, [Chart("S17"), Chart("D20")])));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void WhatFitsNoSongStandsThereWithoutOne()
    {
        GivenAPlan(Song("Skyfall", "S17"));
        Patch = Patch with { Plan = Patch.Plan! with { Loose = [new SongsMissing(11, 10), new VideosOfNoSong("Beethoven Virus", [new PatchVideoRecord("id", "title"), new PatchVideoRecord("id", "title")], [Chart("S16"), Chart("D20")])] } };

        Assert.Equal(["The notice says 11 songs, and 10 could be read.", "Two videos show “Beethoven Virus”, which the notice doesn’t name and Phoenix 2 doesn’t have: S16 and D20."], Panel(Open()).QuerySelectorAll(".told > p").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-008")]
    public void AnUpdateNoSongOfWhichCouldBeReadSaysThatAndNotThatEverythingIsThere()
    {
        Patch = Patch with
        {
            Gathering = Gathered with { Notice = new NoticeInNumbers("1.05.0", 0, 0, 0), Videos = new VideosInNumbers(0, 0, 0) }, Plan = new PatchPlanRecord("1.05.0", new DateOnly(2027, 1, 27), [], [new NoticeUnread("1) Title : Skyfall")])
        };

        var panel = Panel(Open());

        Assert.Equal("1.05.0 is out 27 January. No song of it could be read.", Words(panel.QuerySelector(".words")!));
        Assert.Equal(["1.05.0: 0 songs, 0 charts", "0 videos"], panel.QuerySelectorAll(".piu-ticksteps small").Take(2).Select(Words));
        Assert.Equal("The notice says “1) Title : Skyfall”, which can’t be read.", Words(panel.QuerySelector(".told > p")!));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void EveryKindOfDisagreementHasItsWords()
    {
        PatchDisagreement[] all =
        [
            new NotOneVideo(Chart("S1"), []), new VideoOfNoChart(new PatchVideoRecord("id", "title"), null), new VideosOfNoSong("One", [new PatchVideoRecord("id", "title")], []), new OtherChartsOnTheBoards([], [Chart("D20")]), new NotOneBoardSong(["One", "Two"]), new TwoSpeeds("1", [("2", 1)]),
            new NothingSays(PatchDetail.KoreanName, []), new KoreanNameTaken("예시", ["One"]), new SomethingLikeIt(["One"]), new SeveralInTheCatalog(["One", "one"]), new OtherChartsOnPhoenix2([], [Chart("D20")]), new OnOtherMixes([]), new PairLeftOpen(Chart("S1"), [3]), new SameNameByAnother("One", "Somebody Else"), new RiseSinglesLeft([3]), new NoticeUnread("S2O"), new SongsMissing(2, 1)
        ];

        Assert.Equal(typeof(PatchDisagreement).Assembly.GetTypes().Where(type => type.BaseType == typeof(PatchDisagreement)).Select(type => type.Name).Order(), all.Select(each => each.GetType().Name).Order());
        Assert.All(all, each => Assert.EndsWith(".", new[] { each }.InWords()));
        Assert.All(Enum.GetValues<PatchDetail>(), what => Assert.EndsWith(".", new PatchDisagreement[] { new NothingSays(what, [Chart("S1")]) }.InWords()));
    }
}
