using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Domain.Patches;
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
    private const string TheLook = "Look for a new patch";
    private const string ThePress = "Bring in a new patch";

    private static readonly DateOnly Day = new(2027, 1, 27);

    private static readonly PatchGatheringRecord Looked = new(Now);

    private static readonly PatchGatheringRecord BroughtIn = new PatchGatheringRecord(Now) { Version = "1.05.0" } with
    {
        Step = PatchStep.Adding, Notice = new NoticeInNumbers("1.05.0", 10, 10, 90), Videos = new VideosInNumbers(66, 90, 90), Boards = new BoardsInNumbers(10, 10), Catalog = new CatalogInNumbers(8, 2, 0, 0), Settled = new SettledInNumbers(1, 0), Added = new AddedInNumbers(10, 90, 0, 0)
    };

    private readonly List<AddPatchSongCommand> _added = [];

    public NewPatchTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<AddPatchSongCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<PatchSongAnswer> add, CancellationToken _) =>
        {
            _added.Add((AddPatchSongCommand)add);
            return Answer();
        });
    }

    private Func<PatchSongAnswer> Answer { get; set; } = () => new PatchSongAnswer(true);

    private IRenderedFragment Open() => Open<PartPage>("/Admin/Charts", ("Part", "Charts"));

    private static AngleSharp.Dom.IElement Panel(IRenderedFragment page) => page.Find("#do-new-patch");

    private static AngleSharp.Dom.IElement TheButton(IRenderedFragment page) => Panel(page).QuerySelectorAll(".act button").Single();

    private static new (string State, string Words)[] Steps(IRenderedFragment page) => Panel(page).QuerySelectorAll(".piu-ticksteps > li").Select(step => (step.GetAttribute("data-state")!, Words(step.QuerySelector("div")!))).ToArray();

    private static string[] Told(IRenderedFragment page) => Panel(page).QuerySelectorAll(".told > p").Select(Words).ToArray();

    private static PatchSongRecord Song(string name, string charts, PatchStanding standing = PatchStanding.New, params PatchDisagreement[] disagreements)
    {
        return new PatchSongRecord(name, standing, charts.Split(' ').Select(chart => new PatchChartRecord(Chart(chart), "video", "SUNNY", null)).ToArray(), disagreements)
        {
            Artist = "Example (예시)", Category = "XROSS", Channel = Channel.Xross, Bpm = Bpm.From(175), Type = SongType.Arcade, KoreanName = "예시", Length = TimeSpan.FromSeconds(120), Jacket = new Uri("https://piugame.com/data/song_img2/aaaa.png")
        };
    }

    private static UpdateChart Chart(string written) => written[0] == 'H' ? new UpdateChart(ChartType.HalfDouble, int.Parse(written[2..])) : new UpdateChart(written[0] switch { 'S' => ChartType.Single, 'D' => ChartType.Double, _ => ChartType.CoOp }, int.Parse(written[1..]));

    private void GivenAPatch(params PatchSongRecord[] songs) => Patch = Patch with { Plan = new PatchPlanRecord("1.05.0", Day, songs, []) };

    private void GivenASongWaits(PatchSongRecord song, string version = "1.05.0", params PatchQuestion[] questions) => Patch = Patch with { Waiting = [.. Patch.Waiting, new WaitingSongRecord(version, song, questions)] };

    private string Said(params PatchDisagreement[] disagreements)
    {
        Patch = Patch with { Waiting = [] };
        GivenASongWaits(Song("Skyfall", "S17", disagreements: disagreements));
        return Words(Panel(Open()).QuerySelector(".held p")!);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "ADMIN-007")]
    public void ItStandsFirstOnChartsAndSaysWhatCameInLast()
    {
        var page = Open();

        Assert.Equal(["New patch", "Its step charts", "By hand", "By itself"], page.FindAll(".ad-two > div .piu-panel h2").Select(Words));
        Assert.Equal("1.04.0 is in 23 December: 10 songs, 90 charts.", Words(Panel(page).QuerySelector(".words")!));
        Assert.Equal("Look for the next one", Words(TheButton(page)));
        Assert.Empty(Steps(page));
        Assert.Empty(Open<PartPage>("/Admin/Ratings", ("Part", "Ratings")).FindAll("#do-new-patch"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "PATCH-002")]
    public async Task LookingIsAPressOfTheRunLogAndItsButtonIsOffWhileItRuns()
    {
        var page = Open();

        await TheButton(page).ClickAsync(new MouseEventArgs());

        Assert.Equal((TheLook, new LookForPatchCommand()), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));
        await TheButton(page).ClickAsync(new MouseEventArgs());
        Assert.Single(Pressed);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "ADMIN-005")]
    [Trait("Verifies", "ADMIN-009")]
    public async Task AnUpdateThatIsOutIsOfferedSaysThatItCannotBeUndoneAndGoesInWithOnePress()
    {
        Patch = Patch with { Found = new PatchFoundRecord("1.05.0", Day, 10) };
        var page = Open();

        Assert.StartsWith("1.05.0 is out 27 January. Its songs, charts, videos, Korean names and jackets come in with one press. What doesn’t agree is settled or left for you, and nothing goes in half.", Words(Panel(page).QuerySelector(".words")!));
        Assert.Equal(["Some minutes", "Tells nobody", "Costs money", "Can’t be undone", "Safe to press again"], Panel(page).QuerySelectorAll(".ad-facts > li").Select(Words));
        Assert.Equal("Bring in 1.05.0", Words(TheButton(page)));

        await TheButton(page).ClickAsync(new MouseEventArgs());

        Assert.Equal((ThePress, new BringInPatchCommand("1.05.0")), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));
        Assert.Equal("1.05.0 is out: 10 songs", await WaitsAsync());
    }

    private async Task<string> WaitsAsync() => string.Join(", ", (await WhatIsKnown.ReadAsync(Mediator.Object, AdminParts.Charts)).In(AdminParts.Charts, new AdminRuns(Runs), Now).Select(waiting => waiting.Words));

    [Fact]
    [Trait("Verifies", "ADMIN-008")]
    [Trait("Verifies", "ADMIN-020")]
    public void TheBoxFindsBothAndTheirAddressesMarkThePanel()
    {
        var finds = new AllThatCanBeFound([], [], [], Now).Find("new patch")!.All.Take(2).ToArray();

        Assert.Equal([("Look for a new patch", "/Admin/Charts?do=new-patch"), ("Bring in a new patch", "/Admin/Charts?do=bring-in")], finds.Select(find => (find.Name, find.Href!)));
        Assert.All(finds, find => Assert.Equal("do-new-patch", Open<PartPage>(find.Href!, ("Part", "Charts")).Find("[data-flash]").Id));
    }

    [Theory]
    [Trait("Verifies", "PATCH-001")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WithoutAKeyTheButtonIsOffAndSaysSo(bool isOut)
    {
        Patch = Patch with { HasKey = false, Found = isOut ? new PatchFoundRecord("1.05.0", Day, 10) : null };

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
        Patch = Patch with { Gathering = Looked with { Nothing = new NothingNewer("1.04.0", []) } };
        Assert.Equal([("done", "Read PIUGAME’s notices Nothing newer than 1.04.0")], Steps(Open()));
        Assert.Contains("Looked 10:00 AM.", Words(Panel(Open())));

        Patch = Patch with { Gathering = Looked with { Nothing = new NothingNewer("1.04.0", ["1.04.1"]) } };
        Assert.Equal("Read PIUGAME’s notices Nothing newer than 1.04.0 with a song in it. 1.04.1 only changes what’s there", Steps(Open()).Single().Words);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task APageOpenedInTheMiddleHasTheStepsSoFarAndTicksOffTheRest()
    {
        Patch = Patch with { Gathering = BroughtIn with { Version = "1.02.0", Step = PatchStep.Boards, Notice = new NoticeInNumbers("1.02.0", 21, 6, 52), Videos = new VideosInNumbers(125, 172, 171), Boards = null, Catalog = null, Settled = null, Added = null } };
        var page = Open();

        Assert.Equal(
        [
            ("done", "Read PIUGAME’s notice 1.02.0: 21 songs, 6 of them with their charts"), ("done", "Find the videos on YouTube 125 videos, and all but one of 172 charts have exactly one"), ("running", "Take names and jackets from PIUGAME"),
            ("waiting", "Look for them in the catalog"), ("waiting", "Settle what doesn’t agree"), ("waiting", "Add them")
        ], Steps(page));
        Assert.Contains("You can leave, this goes on.", Words(Panel(page)));
        Assert.Equal(("Bring in 1.02.0", "true"), (Words(TheButton(page)), TheButton(page).GetAttribute("aria-busy")));

        Patch = Patch with { Gathering = BroughtIn };
        GivenAPatch(Song("Skyfall", "S17 D20") with { IsAdded = true });
        await Hub.PublishAsync(UiTopics.NewPatch, new PatchGatheringChangedEvent());

        Assert.Equal(["1.05.0: 10 songs, 90 charts", "66 videos, and every chart has exactly one", "10 jackets, 10 Korean names", "8 are new. 2 came from RISE and join their charts", "1 thing settled", "10 songs and 90 charts are in"],
            Panel(page).QuerySelectorAll(".piu-ticksteps small").Select(Words));
        Assert.Null(TheButton(page).GetAttribute("aria-busy"));
        Assert.DoesNotContain("You can leave", Words(Panel(page)));
    }

    [Theory]
    [Trait("Verifies", "PATCH-002")]
    [InlineData(0, 0, 0, 0, "Nothing was missing")]
    [InlineData(20, 164, 0, 1, "20 songs are in, 1 waits")]
    [InlineData(1, 8, 0, 2, "1 song is in, 2 wait")]
    [InlineData(10, 90, 3, 0, "10 songs and 90 charts are in, and RISE MIX has 3 more half-doubles")]
    [InlineData(0, 0, 1, 0, "RISE MIX has 1 more half-double")]
    [InlineData(0, 0, 0, 2, "Nothing was added, 2 wait")]
    public void TheLastStepSaysWhatIsInAndWhatWaits(int songs, int charts, int halfDoubles, int waiting, string says)
    {
        Patch = Patch with { Gathering = BroughtIn with { Settled = new SettledInNumbers(2, 1), Added = new AddedInNumbers(songs, charts, halfDoubles, waiting) } };

        Assert.Equal(["Settle what doesn’t agree 2 things settled, 1 left for you", $"Add them {says}"], Steps(Open()).TakeLast(2).Select(step => step.Words));
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public void AStepThatFailedSaysWhyTheOnesAfterItNeverBeganAndThePressIsOfferedAgain()
    {
        Patch = Patch with { Found = new PatchFoundRecord("1.05.0", Day, 10), Gathering = new PatchGatheringRecord(Now) { Version = "1.05.0", Step = PatchStep.Videos, Notice = new NoticeInNumbers("1.05.0", 10, 10, 90), StoppedBy = "YouTube answered 403, quotaExceeded.\n   at Example()" } };
        GivenRun(Run(ThePress, Now, RunOutcome.Crashed, RunKind.Press, "YouTube answered 403, quotaExceeded."));

        var page = Open();

        Assert.Equal(["done", "failed", "waiting", "waiting", "waiting", "waiting"], Steps(page).Select(step => step.State));
        Assert.Equal("Find the videos on YouTube YouTube answered 403, quotaExceeded.", Steps(page)[1].Words);
        Assert.Equal("Bring in 1.05.0", Words(TheButton(page)));
        Assert.False(TheButton(page).HasAttribute("disabled"));
        Assert.Empty(Panel(page).QuerySelectorAll(".piu-workrun"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    [Trait("Verifies", "PATCH-009")]
    public async Task ARestartInTheMiddleIsSaidAsWhatItWasAndThePressIsOfferedAgain()
    {
        GivenRun(Run(ThePress, Now.AddHours(-1), RunOutcome.CutShort, RunKind.Press));
        GivenAPatch(Song("Skyfall", "S17 D20") with { IsAdded = true }, Song("Starfall", "S4"));

        var page = Open();

        Assert.Contains("A restart cut it off.", Words(Panel(page)));
        Assert.Equal("1.05.0 is only partly in 27 January: 1 of 2 songs, 2 of 3 charts.", Words(Panel(page).QuerySelector(".words")!));
        await TheButton(page).ClickAsync(new MouseEventArgs());
        Assert.Equal(new BringInPatchCommand("1.05.0"), Pressed.Single().Messages.Single());
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    public void WhatCameInIsShownWithEverySong()
    {
        GivenAPatch(Song("Onslaught", "S14 D27") with { Bpm = Bpm.From(82.8571m, 145), IsAdded = true }, Song("Save Yourself", "S4 C2", PatchStanding.Joins) with { IsAdded = true, Charts = [new PatchChartRecord(Chart("S4"), "video", "SUNNY", Guid.NewGuid()), new PatchChartRecord(Chart("C2"), "video", "SUNNY", null)] },
            Song("Until Defined", "S12") with { Jacket = null, Channel = null, Category = "EDM", Artist = null, Bpm = null, IsAdded = true }, Song("Conflict", "HD18 HD21", PatchStanding.OfRiseMix) with { HalfDoubles = [], IsAdded = true });

        var panel = Panel(Open());

        Assert.Equal("1.05.0 is in 27 January: 3 songs, 5 charts.", Words(panel.QuerySelector(".words")!));
        Assert.Equal(["Onslaught Example (예시) · Xross · 82.86 to 145 BPM", "Save Yourself Example (예시) · Xross · 175 BPM · from RISE", "Until Defined no artist · no channel for “EDM” · no BPM", "Conflict Example (예시) · RISE MIX, as ghost charts"], panel.QuerySelectorAll(".ad-songs .words").Select(Words));
        Assert.Equal(["Single 14, Double 27", "Single 4, Co-op, 2 players", "Single 12", "Half-Double 18, Half-Double 21"], panel.QuerySelectorAll(".ad-songs .balls").Select(balls => string.Join(", ", balls.QuerySelectorAll("img").Select(ball => ball.GetAttribute("alt")))));
        Assert.Equal(3, panel.QuerySelectorAll(".ad-songs img.piu-jacket[src='https://piugame.com/data/song_img2/aaaa.png']").Length);
        Assert.Empty(panel.QuerySelectorAll(".told"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task AnUpdateThatIsInCanBeBroughtInAgainForWhatCameLater()
    {
        GivenAPatch(Song("Skyfall", "S17") with { IsAdded = true });
        var page = Open();
        Assert.Equal("Look for the next one", Words(TheButton(page)));
        var again = Panel(page).QuerySelector(".again")!;
        Assert.Equal("Some videos go up days after an update. Another press adds what’s missing and leaves the rest as it is. Bring in 1.05.0 again", Words(again));

        await again.QuerySelector("button")!.ClickAsync(new MouseEventArgs());

        Assert.Equal((ThePress, new BringInPatchCommand("1.05.0")), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    [Trait("Verifies", "PATCH-011")]
    public void WhatWasSettledIsToldWithBothSidesAndTheReason()
    {
        var speeds = new TwoSpeeds("129", [("119", 8)]);
        var video = new PatchVideoRecord("id", "Skyfall (스카이폴) D20");
        GivenAPatch(Song("BUBBLE GUM", "S1") with { IsAdded = true, Settled = [new PatchSettlement(new PatchQuestion("bpm", speeds, ["129", "119"]), "119", "The notice repeats the BPM of the song above it")] },
            Song("Skyfall", "D20 C2") with { IsAdded = true, KeepsPiuGamesJacket = true, Settled = [new PatchSettlement(new PatchQuestion("video of D20", new NotOneVideo(Chart("D20"), [video, video]), ["id", ""]), "id", null), new PatchSettlement(new PatchQuestion("video of CO-OP x2", new NotOneVideo(Chart("C2"), []), null), "", null)] },
            Song("Starfall", "S4", PatchStanding.IsIn, new OtherChartsOnPhoenix2([Chart("S5")], [Chart("S4")])));
        Patch = Patch with { Plan = Patch.Plan! with { Loose = [new SongsMissing(4, 3)] } };

        Assert.Equal(
        [
            "BUBBLE GUM The notice says 129 BPM. All eight videos say 119. It went in with 119. Claude’s reason: The notice repeats the BPM of the song above it.",
            "Skyfall D20 has two videos: “Skyfall (스카이폴) D20” and “Skyfall (스카이폴) D20”. D20 went in with “Skyfall (스카이폴) D20”.", "Skyfall CO-OP x2 has no official video. CO-OP x2 went in without a video.",
            "Starfall Phoenix 2 has it already, with other charts. The catalog has S5, and the update doesn’t. The update has S4, and the catalog doesn’t.", "Skyfall Its jacket couldn’t be copied, so PIUGAME’s own is shown.", "The notice says 4 songs, and 3 could be read."
        ], Told(Open()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    [Trait("Verifies", "ADMIN-005")]
    public async Task ASongThatWaitsSaysWhatIsMissingAndGoesInWithAVideoOrWithoutOne()
    {
        var none = new NotOneVideo(Chart("C2"), []);
        var waits = Song("Until Defined", "S12 C2", disagreements: none);
        GivenAPatch(Song("Skyfall", "S17") with { IsAdded = true }, waits);
        GivenASongWaits(waits, questions: new PatchQuestion("video of CO-OP x2", none, null, true));
        var page = Open();

        var held = Panel(page).QuerySelector(".held")!;
        Assert.Equal("1.05.0 is in 27 January: 1 of 2 songs, 1 of 3 charts.", Words(Panel(page).QuerySelector(".words")!));
        Assert.Equal(("Until Defined waits for you", "CO-OP x2 has no official video. Everything else about the song agrees.", "Single 12, Co-op, 2 players"), (Words(held.QuerySelector(".words > b")!), Words(held.QuerySelector("p")!), string.Join(", ", held.QuerySelectorAll(".balls img").Select(ball => ball.GetAttribute("alt")))));
        Assert.Contains("Without an address it goes in with no video for that chart.", Words(held));
        Assert.Equal("1 song of 1.05.0 waits for you", await WaitsAsync());

        await held.QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = "my cat" });
        await Panel(page).QuerySelector(".held .acts button")!.ClickAsync(new MouseEventArgs());
        Assert.Empty(_added);
        Assert.Contains("That’s no video of YouTube’s", Words(Panel(page).QuerySelector(".held")!));

        await Panel(page).QuerySelector(".held input")!.ChangeAsync(new ChangeEventArgs { Value = "https://youtu.be/0fqo90LSbrE?t=3" });
        Answer = () =>
        {
            Patch = Patch with { Waiting = [], Plan = Patch.Plan! with { Songs = Patch.Plan.Songs.Select(song => song with { IsAdded = true }).ToArray() } };
            return new PatchSongAnswer(true);
        };
        await Panel(page).QuerySelector(".held .acts button")!.ClickAsync(new MouseEventArgs());

        Assert.Equal(("1.05.0", waits, "0fqo90LSbrE"), (Assert.Single(_added).Version, _added[0].AsShown, _added[0].Answers["video of CO-OP x2"]));
        Assert.Empty(Panel(page).QuerySelectorAll(".held"));
        Assert.Equal("Until Defined is in. All of 1.05.0 is.", Words(Panel(page).QuerySelector(".okd")!));
        Assert.Equal("1.05.0 is in 27 January: 2 songs, 3 charts.", Words(Panel(page).QuerySelector(".words")!));
        Assert.Equal(0, News.AtAGlance().Parts.Single(part => part.Name == "Charts").Waiting);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-010")]
    [Trait("Verifies", "ADMIN-005")]
    public async Task ASongTheNoticeListsNoChartsForShowsThemSaysWhyAndGoesInWithOnePress()
    {
        var waits = Song("The Last Stand", "S5 S12 D20", disagreements: new ChartsFromVideosAlone());
        GivenAPatch(Song("Skyfall", "S17") with { IsAdded = true }, waits);
        GivenASongWaits(waits);
        var page = Open();

        var held = Panel(page).QuerySelector(".held")!;
        Assert.Equal("The Last Stand waits for you 1.05.0 · Example (예시) · Xross · 175 BPM The notice lists no charts for it, and these are the ones its videos show so far. Add the song", Words(held));
        Assert.Equal("Single 5, Single 12, Double 20", string.Join(", ", held.QuerySelectorAll(".balls img").Select(ball => ball.GetAttribute("alt"))));
        Assert.Equal("1 song of 1.05.0 waits for you", await WaitsAsync());
        Assert.Equal("Bring in 1.05.0 again", Words(Panel(page).QuerySelector(".again button")!));

        await held.QuerySelector(".acts button")!.ClickAsync(new MouseEventArgs());

        Assert.Equal(("1.05.0", waits, 0), (Assert.Single(_added).Version, _added[0].AsShown, _added[0].Answers.Count));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task AChoiceIsPickedAndWhatWasNotPickedIsAskedForAgain()
    {
        var speeds = new TwoSpeeds("129", [("119", 8)]);
        GivenASongWaits(Song("BUBBLE GUM", "S1", disagreements: [speeds, new NothingSays(PatchDetail.Length, [])]), "1.04.0", new PatchQuestion("bpm", speeds, ["129", "119"]), new PatchQuestion("length", new NothingSays(PatchDetail.Length, []), null));
        Answer = () => new PatchSongAnswer(false) { Wrong = ["bpm", "length"] };
        var page = Open();
        Assert.Equal(["129, as the notice says", "119, as its videos say"], page.FindAll(".held .piu-check").Select(Words));

        await page.Find(".held .acts button").ClickAsync(new MouseEventArgs());
        Assert.Contains("Pick one", Words(page.Find(".held")));
        Assert.Contains("This is missing", Words(page.Find(".held")));

        Answer = () => new PatchSongAnswer(false) { Why = "Something about it has changed since you opened this page." };
        await page.FindAll(".held input[type=radio]")[1].ChangeAsync(new ChangeEventArgs { Value = "1" });
        await page.Find(".held .acts button").ClickAsync(new MouseEventArgs());

        Assert.Equal("119", _added[^1].Answers["bpm"]);
        Assert.Contains("Something about it has changed since you opened this page.", Words(page.Find(".held .why[role=alert]")));
    }

    [Fact]
    [Trait("Verifies", "PATCH-012")]
    public void HalfDoublesThatWaitSaySo()
    {
        var missing = new NotOnRise(Chart("HD20"), [Chart("HD21")]);
        GivenASongWaits(Song("Conflict", "HD18", PatchStanding.OfRiseMix, missing) with { HalfDoubles = [18, 20] }, questions: new PatchQuestion("half-double of HD20", missing, ["HD21"]));

        var held = Words(Open().Find(".held"));

        Assert.StartsWith("Conflict’s half-doubles wait for you", held);
        Assert.Contains("RISE has no HD20 of it. It has HD21.", held);
        Assert.Contains("Which one is HD20?", held);
        Assert.EndsWith("Add the half-doubles", held);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-008")]
    public void AnUpdateNoSongOfWhichCouldBeReadSaysThatAndNotThatEverythingIsThere()
    {
        Patch = Patch with
        {
            Gathering = BroughtIn with { Notice = new NoticeInNumbers("1.05.0", 0, 0, 0), Videos = new VideosInNumbers(0, 0, 0), Settled = new SettledInNumbers(0, 1), Added = new AddedInNumbers(0, 0, 0, 0) }, Plan = new PatchPlanRecord("1.05.0", Day, [], [new NoticeUnread("1) Title : Skyfall")])
        };

        var page = Open();

        Assert.Equal("1.05.0 is out 27 January. No song of it could be read.", Words(Panel(page).QuerySelector(".words")!));
        Assert.Equal(["1.05.0: 0 songs, 0 charts", "0 videos"], Panel(page).QuerySelectorAll(".piu-ticksteps small").Take(2).Select(Words));
        Assert.Equal(["The notice says “1) Title : Skyfall”, which can’t be read."], Told(page));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-008")]
    public void WhatDoesNotAgreeIsSaidInWordsWithWhatEachSourceSays()
    {
        PatchVideoRecord video = new("id", "Skyfall (스카이폴) S19");

        Assert.Equal("The notice says 129 BPM. All eight videos say 119.", Said(new TwoSpeeds("129", [("119", 8)])));
        Assert.Equal("Its videos don’t agree on the BPM. Of its videos, seven say 175 and one says 157.", Said(new TwoSpeeds(null, [("175", 7), ("157", 1)])));
        Assert.Equal("CO-OP x2 has no official video.", Said(new NotOneVideo(Chart("C2"), [])));
        Assert.Equal("S17, S20 and D22 have no official video. Its Korean name, 스카이폴, is also that of Starfall.", Said(new NotOneVideo(Chart("S17"), []), new NotOneVideo(Chart("S20"), []), new KoreanNameTaken("스카이폴", ["Starfall"]), new NotOneVideo(Chart("D22"), [])));
        Assert.Equal("S17 has two videos: “Skyfall (스카이폴) S19” and “Skyfall (스카이폴) S19”.", Said(new NotOneVideo(Chart("S17"), [video, video])));
        Assert.Equal("A video shows S19, which the notice doesn’t list: “Skyfall (스카이폴) S19”.", Said(new VideoOfNoChart(video, Chart("S19"))));
        Assert.Equal("PIUGAME’s boards have D21, and the update doesn’t. The update has D20, and PIUGAME’s boards don’t.", Said(new OtherChartsOnTheBoards([Chart("D21")], [Chart("D20")])));
        Assert.Equal("It isn’t on PIUGAME’s boards, so it has no jacket and no Korean name.", Said(new NotOneBoardSong([])));
        Assert.Equal("The catalog has Skyfall 2 by the same artist. It may be the same song.", Said(new SomethingLikeIt(["Skyfall 2"])));
        Assert.Equal("The catalog has it already, on Phoenix, XX, Prime 2 and 1 more.", Said(new OnOtherMixes([MixEnum.Prime, MixEnum.XX, MixEnum.Prime2, MixEnum.Phoenix])));
        Assert.Equal("S17 is more than one level from the RISE single it may come from: S19.", Said(new PairLeftOpen(Chart("S17"), [19])));
        Assert.Equal("The catalog has “SKYFALL” from RISE, by Somebody Else. It may be another song.", Said(new SameNameByAnother("SKYFALL", "Somebody Else")));
        Assert.Equal("RISE also has S7 and S17, which no chart of the update comes from.", Said(new RiseSinglesLeft([7, 17])));
        Assert.Equal("Neither the notice nor a video names a chart of it. PIUGAME’s boards have S21 and D22.", Said(new NothingSays(PatchDetail.Charts, [Chart("S21"), Chart("D22")])));
        Assert.Equal("No video says who made S17 and D20.", Said(new NothingSays(PatchDetail.StepArtist, [Chart("S17"), Chart("D20")])));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void WhatFitsNoSongStandsThereWithoutOne()
    {
        GivenAPatch(Song("Skyfall", "S17"));
        Patch = Patch with { Plan = Patch.Plan! with { Loose = [new SongsMissing(11, 10), new VideosOfNoSong("Beethoven Virus", [new PatchVideoRecord("id", "title"), new PatchVideoRecord("id", "title")], [Chart("S16"), Chart("D20")])] } };

        Assert.Equal(["The notice says 11 songs, and 10 could be read.", "Two videos show “Beethoven Virus”, which the notice doesn’t name and Phoenix 2 doesn’t have: S16 and D20."], Panel(Open()).QuerySelectorAll(".told > p").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void EveryKindOfDisagreementHasItsWords()
    {
        PatchDisagreement[] all =
        [
            new NotOneVideo(Chart("S1"), []), new VideoOfNoChart(new PatchVideoRecord("id", "title"), null), new ChartsFromVideosAlone(), new VideosOfNoSong("One", [new PatchVideoRecord("id", "title")], []), new OtherChartsOnTheBoards([], [Chart("D20")]), new NotOneBoardSong(["One", "Two"]), new TwoSpeeds("1", [("2", 1)]),
            new NothingSays(PatchDetail.KoreanName, []), new KoreanNameTaken("예시", ["One"]), new SomethingLikeIt(["One"]), new SeveralInTheCatalog(["One", "one"]), new OtherChartsOnPhoenix2([], [Chart("D20")]), new OnOtherMixes([]), new PairLeftOpen(Chart("S1"), [3]), new SameNameByAnother("One", "Somebody Else"), new RiseSinglesLeft([3]), new NoticeUnread("S2O"), new SongsMissing(2, 1),
            new NotOnRise(Chart("HD18"), [Chart("HD17")]), new ChangedSince(Enum.GetValues<PatchFact>().Select(what => new PatchChange(what, Chart("S1"), "one", "another")).ToArray()), new NotWritten("No room for it")
        ];

        Assert.Equal(typeof(PatchDisagreement).Assembly.GetTypes().Where(type => type.BaseType == typeof(PatchDisagreement)).Select(type => type.Name).Order(), all.Select(each => each.GetType().Name).Order());
        Assert.All(all, each => Assert.EndsWith(".", new[] { each }.InWords()));
        Assert.All(Enum.GetValues<PatchDetail>(), what => Assert.EndsWith(".", new PatchDisagreement[] { new NothingSays(what, [Chart("S1")]) }.InWords()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    [Trait("Verifies", "PATCH-010")]
    public void EveryQuestionAndEveryAnswerHasItsWords()
    {
        var video = new PatchVideoRecord("id", "title");
        PatchDisagreement[] asked =
        [
            new NotOneVideo(Chart("S1"), []), new NotOneVideo(Chart("S1"), [video]), new VideoOfNoChart(video, null), new VideoOfNoChart(video, Chart("S2")), new OtherChartsOnTheBoards([Chart("D21")], []), new NotOneBoardSong([]), new TwoSpeeds("1", [("2", 1)]), new KoreanNameTaken("예시", ["One"]), new SomethingLikeIt(["One"]),
            new SeveralInTheCatalog(["One", "one"]), new OnOtherMixes([]), new PairLeftOpen(Chart("S1"), [3]), new SameNameByAnother("One", "Somebody Else"), new RiseSinglesLeft([3]), new NoticeUnread("S2O"), new NotOnRise(Chart("HD18"), [Chart("HD17")]), new NotOnRise(null, []), .. Enum.GetValues<PatchDetail>().Select(what => new NothingSays(what, [Chart("S1")]))
        ];

        var questions = asked.SelectMany(about => PatchQuestions.Of(Song("Skyfall", "S1", disagreements: about) with { Charts = [new PatchChartRecord(Chart("S1"), null, null, null)] })).ToArray();

        Assert.Equal(asked.Length + 1, questions.Length);
        Assert.All(questions, question => Assert.NotEmpty(PatchWords.LabelOf(question)));
        foreach (var question in questions)
        foreach (var choice in question.Choices ?? ["typed"])
        {
            if (question.Choices != null) Assert.NotEmpty(PatchWords.WordsFor(question, choice));
            Assert.EndsWith(".", new PatchSettlement(question, choice, null) { Video = video }.InWords(true));
        }
    }
}
