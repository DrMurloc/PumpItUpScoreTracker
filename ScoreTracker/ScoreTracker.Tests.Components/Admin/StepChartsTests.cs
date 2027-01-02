using System.Linq;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Pages.Admin.Parts;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class StepChartsTests : AdminTestBase
{
    private const string TheLook = "Look for step files";
    private const string ThePress = "Work out step charts";

    private static readonly StepFilesRecord SevenSongs = new("1.03.0", 7, 60, []);
    private static readonly StepChartWorkRecord AtWork = new(Now.AddMinutes(-12), SevenSongs) { OnGitHub = new Uri("https://github.com/example/actions/runs/77") };

    private IRenderedFragment Open(string address = "/Admin/Charts") => Open<PartPage>(address, ("Part", "Charts"));

    private static AngleSharp.Dom.IElement Panel(IRenderedFragment page) => page.Find("#do-step-charts");

    private static AngleSharp.Dom.IElement TheButton(IRenderedFragment page) => Panel(page).QuerySelectorAll(".act button").Single();

    private static string Head(IRenderedFragment page) => Words(Panel(page).QuerySelector(".words")!);

    private static (string State, string Words)[] Ticks(IRenderedFragment page) => Panel(page).QuerySelectorAll(".piu-ticksteps > li").Select(step => (step.GetAttribute("data-state")!, Words(step.QuerySelector("div")!))).ToArray();

    [Theory]
    [Trait("Verifies", "STEPREL-001")]
    [InlineData(0, 0, 90, "1.04.0 has none yet Players publish them. The last patches took two to three weeks.")]
    [InlineData(7, 60, 0, "1.04.0 has its step charts 7 songs, 60 charts.")]
    [InlineData(7, 60, 3, "1.04.0 has its step charts 7 songs, 60 charts. 3 charts have none.")]
    public async Task ItSaysWhatTheNewestUpdateHasAndOffersToLook(int songs, int charts, int without, string says)
    {
        Steps = Steps with { Update = new StepChartsInBrief("1.04.0", songs, charts, without) };
        var page = Open();

        Assert.Equal((says, TheLook), (Head(page), Words(TheButton(page))));
        Assert.Empty(Ticks(page));

        await TheButton(page).ClickAsync(new MouseEventArgs());

        Assert.Equal((TheLook, new LookForStepFilesCommand()), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-001")]
    [Trait("Verifies", "STEPREL-003")]
    public async Task NewStepFilesAreOfferedToBeWorkedOut()
    {
        Steps = Steps with { Found = SevenSongs };
        var page = Open();

        Assert.Equal("1.03.0’s step files are published 7 songs, 60 charts, by The Resistance. Working them out takes about an hour. You can leave.", Head(page));
        Assert.Equal("Work them out", Words(TheButton(page)));

        await TheButton(page).ClickAsync(new MouseEventArgs());

        Assert.Equal((ThePress, new WorkOutStepChartsCommand()), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-001")]
    public void SongsTheCatalogDoesntHaveAreNamedInsteadOfCountingTheirCharts()
    {
        Steps = Steps with { Found = new StepFilesRecord("1.05.0", 3, 11, ["Foo", "Bar"]) };
        Assert.StartsWith("1.05.0’s step files are published 3 songs, by The Resistance. The catalog doesn’t have Foo and Bar, so nothing says how many charts there are.", Head(Open()));

        Steps = Steps with { Found = new StepFilesRecord(null, 1, 0, ["Foo"]) };
        Assert.StartsWith("New step files are published 1 song, by The Resistance.", Head(Open()));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task WithoutATokenOnlyWorkThemOutIsOffAndSaysSo()
    {
        Steps = Steps with { HasToken = false };
        Assert.False(TheButton(Open()).HasAttribute("disabled"));

        Steps = Steps with { Found = SevenSongs };
        var page = Open();

        Assert.Contains("The site has no token for GitHub (StepFiles:GitHubToken).", Words(Panel(page).QuerySelector(".act")!));
        await TheButton(page).ClickAsync(new MouseEventArgs());
        Assert.Empty(Pressed);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public void ALookThatFoundNothingSaysWhatTheLastUpdateWas()
    {
        Steps = Steps with { Look = new StepFilesLookRecord(Now) { Nothing = new NoNewStepFiles("1.03.0", new DateOnly(2026, 12, 15)) } };
        Assert.Equal([("done", "Look at The Resistance’s files Nothing newer than 1.03.0, from 15 December")], Ticks(Open()));

        Steps = Steps with { Look = new StepFilesLookRecord(Now) { StoppedBy = "GitHub didn’t answer in time." } };
        Assert.Equal([("failed", "Look at The Resistance’s files GitHub didn’t answer in time.")], Ticks(Open()));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task ThePressTicksItsStepsOffWithItsClockAndItsPageOnGitHub()
    {
        GivenRun(Run(ThePress, Now, kind: RunKind.Press) with { EndedAt = null, Outcome = null, BeganAt = Now.AddMinutes(-12) });
        Steps = Steps with { Found = SevenSongs, Work = AtWork with { Step = StepChartStep.Comparison } };
        var page = Open();

        Assert.Equal([("done", "Take the new step files 7 songs, 60 charts"), ("done", "Work out feet, skills and lookalikes Done on GitHub"), ("running", "Compare with the release before"), ("waiting", "Load it")], Ticks(page));
        Assert.Equal("true", TheButton(page).GetAttribute("aria-busy"));
        Assert.Contains("You can leave. /Admin says what became of it.", Words(Panel(page)));
        Assert.Contains("usually about an hour", Words(Panel(page)));
        Assert.Equal(("https://github.com/example/actions/runs/77", "_blank"), (Panel(page).QuerySelector("a[href*=github]")!.GetAttribute("href"), Panel(page).QuerySelector("a[href*=github]")!.GetAttribute("target")));

        Steps = new StepChartsRecord(new StepChartsInBrief("1.03.0", 7, 60, 0), true) { Work = AtWork with { Step = StepChartStep.Loading, IsLoaded = true, Release = new ReleaseInNumbers(7, 60, 4751, 60, 4691) } };
        await Hub.PublishAsync(UiTopics.StepCharts, new StepChartsChangedEvent());

        Assert.Equal(["7 songs, 60 charts", "Done on GitHub, over all 4,751 charts", "The other 4,691 charts are unchanged, none is missing", "1.03.0 has its step charts, badges and skills"], Panel(page).QuerySelectorAll(".piu-ticksteps small").Select(Words));
        Assert.Equal("1.03.0 has its step charts 7 songs, 60 charts.", Head(page));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-001")]
    public async Task ItNamesTheUpdateThatJustCameInWithoutAnotherVisit()
    {
        Steps = new StepChartsRecord(new StepChartsInBrief("1.03.0", 0, 0, 0), true);
        var page = Open();
        Assert.StartsWith("1.03.0 has none yet", Head(page));

        Steps = new StepChartsRecord(new StepChartsInBrief("1.04.0", 0, 0, 90), true);
        await Hub.PublishAsync(UiTopics.NewPatch, new PatchGatheringChangedEvent());

        Assert.StartsWith("1.04.0 has none yet", Head(page));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-001")]
    public void ARefusedReleaseStandsBesideTheRestWithWhyAndTheWayInByHand()
    {
        Steps = Steps with { Refused = new RefusedRelease(10927, "The zip can’t be read: <b>an outside text</b>") };

        var page = Open();

        Assert.Equal(("1.04.0 has none yet Players publish them. The last patches took two to three weeks.", TheLook), (Head(page), Words(TheButton(page))));
        var (line, byHand) = (Panel(page).QuerySelector(".again > p")!, Panel(page).QuerySelector(".again > a")!);
        Assert.Equal("Release 010927 wasn’t loaded, and it isn’t tried again. The zip can’t be read: <b>an outside text</b>", line.TextContent);
        Assert.Equal(("Load step charts from a file", "/Admin/PiuCenter"), (Words(byHand), byHand.GetAttribute("href")));
        Assert.Empty(page.FindAll(".ad-news, #do-step-charts [data-tone=danger], #do-step-charts [data-tone=caution]"));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public void RepairedChartsAreCountedAsWhatTheyAre()
    {
        Steps = Steps with { Work = AtWork with { Step = StepChartStep.Loading, IsLoaded = true, Release = new ReleaseInNumbers(7, 60, 4751, 60, 4689) } };

        Assert.Contains("4,689 of the other 4,691 charts are unchanged, none is missing", Ticks(Open())[2].Words);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public void WorkThatFailedSaysSoLeadsToGitHubAndIsOfferedAgain()
    {
        Steps = Steps with { Found = SevenSongs, Work = AtWork with { Step = StepChartStep.Analysis, StoppedBy = "“Get the pipeline ready” failed on GitHub." } };
        var page = Open();

        Assert.Equal(("failed", "Work out feet, skills and lookalikes “Get the pipeline ready” failed on GitHub."), Ticks(page)[1]);
        Assert.NotNull(Panel(page).QuerySelector("a[href*=github]"));
        Assert.Equal(("Work them out", null), (Words(TheButton(page)), TheButton(page).GetAttribute("aria-busy")));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task APressFromBeforeARestartCanBePressedAgain()
    {
        GivenRun(Run(ThePress, Now.AddHours(-2), RunOutcome.Crashed, RunKind.Press, "“Get the pipeline ready” failed on GitHub.\nhttps://github.com/example/actions/runs/77"));
        var page = Open();

        Assert.Contains("“Get the pipeline ready” failed on GitHub", Words(Panel(page)));
        await Panel(page).QuerySelectorAll(".wide button").Single(button => Words(button) == "Press it again").ClickAsync(new MouseEventArgs());

        Assert.Equal(new WorkOutStepChartsCommand(), Pressed.Single().Messages.Single());
    }

    [Theory]
    [Trait("Verifies", "STEPREL-003")]
    [InlineData(-10, true)]
    [InlineData(10, false)]
    public void ARestartCutsThePressOffAndGitHubGoesOnUntilTheJobLooksAgain(int jobBeganAfter, bool isSaid)
    {
        GivenRun(Run(ThePress, Now.AddHours(-1), RunOutcome.CutShort, RunKind.Press));
        GivenRun(Run("load-step-chart-release", Now.AddHours(-1).AddMinutes(jobBeganAfter), seconds: 2));
        var page = Open();

        Assert.Equal(isSaid, Words(Panel(page)).Contains("A restart cut the last press off. Nothing to do: GitHub goes on without the site, and what it makes loads by itself, at 20 minutes past the hour."));
        Assert.Equal(isSaid, page.FindAll(".ad-news").Count > 0);
        Assert.Equal(isSaid, News.AtAGlance().InOneLine?.Contains("Work out step charts") == true);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-007")]
    [Trait("Verifies", "ADMIN-008")]
    public void TheBoxFindsBothButtonsAndTheirAddressesMarkThePanel()
    {
        var finds = new AllThatCanBeFound([], [], [], Now).Find("step charts")!.All;

        Assert.All(new[] { ("Look for step files", "step-files"), ("Work out step charts", "step-charts") }, button =>
        {
            Assert.Contains(finds.Concat(new AllThatCanBeFound([], [], [], Now).Find("step files")!.All), find => (find.Name, find.Href) == (button.Item1, $"/Admin/Charts?do={button.Item2}"));
            Assert.Equal("do-step-charts", Open($"/Admin/Charts?do={button.Item2}").Find("[data-flash]").Id);
        });
    }
}
