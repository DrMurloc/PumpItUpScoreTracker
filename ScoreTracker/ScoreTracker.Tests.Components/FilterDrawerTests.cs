using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Components.ChartList;
using Xunit;
using Page = Bunit.IRenderedComponent<ScoreTracker.Web.Components.ChartList.FilterDrawer>;

namespace ScoreTracker.Tests.Components;

public sealed class FilterDrawerTests : ComponentTestBase
{
    private static readonly string[] OpenParts = ["Level", "Your scores on Phoenix 2", "Skills", "Song Artist", "Step Artist", "Song type", "Channel"];
    private static readonly string[] AboutThePlayer = ["Your scores on other mixes", "Grade, plate and lists"];
    private static readonly string[] FoldedParts = ["How hard it is", "Speed and length", "Through the mixes"];

    private readonly AMixToFilter _charts = new AMixToFilter()
        .With("Slam S20", chart => chart.WithArtist("SLAM").WithChannel(Channel.KPop).WithBpm(150, 150).WithAddedIn("1.00.0"), ["Twists"], best: AMixToFilter.Pass("AA", 950_000))
        .With("Slam S21", chart => chart.WithArtist("SLAM").WithChannel(Channel.KPop).WithBpm(150, 150).WithAddedIn("1.03.0"), ["Runs"])
        .With("Bee S21", chart => chart.WithArtist("BanYa").WithSongType(SongType.Remix).WithBpm(180, 180).WithAddedIn("1.01.0"), ["Twists"])
        .With("Bee D22", chart => chart.WithArtist("BanYa").WithSongType(SongType.Remix).WithBpm(180, 180).WithAddedIn("1.02.0"), ["Drills"])
        .With("Odin D22", chart => chart.WithArtist("Yahpp").WithBpm(200, 200).WithAddedIn("1.00.0"), ["Drills"]);

    private readonly List<GetFilterOptionsQuery> _asked = [];
    private readonly List<string> _told = [];

    public FilterDrawerTests()
    {
        this.RenderInteractive();
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _charts.Answers(Mediator);
        Mediator.Setup(m => m.Send(It.IsAny<GetFilterOptionsQuery>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<FilterAsOptions> asked, CancellationToken _) => AnswerAsync((GetFilterOptionsQuery)asked));
    }

    private static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(30);

    private Func<Task> Meanwhile { get; set; } = () => Task.CompletedTask;

    private TaskCompletionSource HoldTheAnswers()
    {
        var held = new TaskCompletionSource();
        Meanwhile = () => held.Task;
        return held;
    }

    private TaskCompletionSource HoldTheFieldsAnswers()
    {
        var held = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<GetPqlHelpQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<PqlHelp> asked, CancellationToken _) =>
        {
            await held.Task;
            return _charts.Help("", isSignedIn: ((GetPqlHelpQuery)asked).UserId != null, how: _ => (GetPqlHelpQuery)asked);
        });
        return held;
    }

    private static Task WriteAsync(Page drawer, string text, int number = 1, bool leaves = false) => drawer.Find(".fd-pql .piu-filterfield").TriggerEventAsync("onfilterasked", new FilterAskedEventArgs
        { Put = 1, Number = number, Text = text, Caret = leaves ? null : text.Length, Leaves = leaves });

    private static string? InTheField(Page drawer) => drawer.Find(".fd-pql .piu-filterfield").GetAttribute("data-stands");

    private static Task Within(Func<Task> all) => Task.Run(all).WaitAsync(LongerThanItEverTakes);

    private async Task<FilterAsOptions> AnswerAsync(GetFilterOptionsQuery asked)
    {
        _asked.Add(asked);
        await Meanwhile();
        return _charts.Options("", how: _ => asked);
    }

    private async Task<Page> OpenAsync(string filter = "", bool isSignedIn = true, string? typed = null)
    {
        var drawer = RenderComponent<FilterDrawer>(with => with.Add(d => d.Id, "filters").Add(d => d.Mixes, [MixEnum.Phoenix2]).Add(d => d.UserId, isSignedIn ? Guid.NewGuid() : null)
            .Add(d => d.Filter, filter).Add(d => d.PlainSearch, typed).Add(d => d.FilterChanged, _told.Add));
        await TurnAsync(drawer, isOpen: true);
        return drawer;
    }

    private static Task TurnAsync(Page drawer, bool isOpen) => drawer.Find("dialog#filters").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = "filters", Open = isOpen });

    private static AngleSharp.Dom.IElement Chip(Page drawer, string words) => drawer.FindAll(".fd-options .piu-chip").First(chip => Read(chip).StartsWith(words, StringComparison.Ordinal));

    private static Task PressAsync(Page drawer, string words)
    {
        var chip = Chip(drawer, words);
        return chip.QuerySelector("input") is { } box
            ? box.ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = !box.HasAttribute("data-on") })
            : chip.ClickAsync(new MouseEventArgs());
    }

    private static Task UnfoldAsync(Page drawer, FilterPart part) => drawer.Find($"details[data-field={part}]").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = $"{part}", Open = true });

    private static Task TurnToAsync(Page drawer, string side) => drawer.FindAll(".head .piu-seg label").Single(label => Read(label) == side).QuerySelector("input")!.ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = side });

    private static string Read(AngleSharp.Dom.IElement element) => string.Join(' ', element.Descendents<AngleSharp.Dom.IText>().SelectMany(text => text.Data.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));

    private static string Foot(Page drawer) => Read(drawer.Find(".foot > [data-kind=primary]"));

    private static string[] On(Page drawer) => drawer.FindAll(".fd-options .piu-chip:has([data-on]), .fd-options .piu-chip[aria-pressed=true]").Select(Read).ToArray();

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    [Trait("Verifies", "CHLIST-017")]
    public async Task OptionsHasItsPartsInOrderEachChoiceWithItsNumberAndTheFootSaysHowManyThereAre()
    {
        var drawer = await OpenAsync("level = S21");

        Assert.Equal(OpenParts, drawer.FindAll(".fd-part > h3").Select(Read));
        Assert.Equal(AboutThePlayer.Concat(FoldedParts), drawer.FindAll(".fd-fold > summary").Select(Read));
        Assert.Equal(["Passed 0", "Not passed 2", "Broken 0", "Not played 2"], drawer.FindAll("[data-field=YourScores] .piu-chip").Select(Read));
        Assert.Equal(["Arcade 1", "Short Cut 0", "Full Song 0", "Remix 1"], drawer.FindAll("[data-field=SongType] .piu-chip").Select(Read));
        Assert.Equal(["K-Pop 1"], drawer.FindAll("[data-field=Channel] .piu-chip").Select(Read));
        Assert.Equal("Show 2 charts", Foot(drawer));
        Assert.Empty(_told);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public async Task SignedOutThereIsNothingAboutThePlayer()
    {
        var drawer = await OpenAsync(isSignedIn: false);

        Assert.Empty(drawer.FindAll("[data-field=YourScores]"));
        Assert.Equal(FoldedParts, drawer.FindAll(".fd-fold > summary").Select(Read));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task WhatIsPressedStandsInPqlAndWhatIsWrittenThereIsLitInOptions()
    {
        var drawer = await OpenAsync("level between S20-S22");

        await PressAsync(drawer, "Not passed");
        Assert.Equal(["level between S20-S22 and passed = false"], _told);
        await TurnToAsync(drawer, "PQL");

        var field = drawer.Find(".fd-pql .piu-filterfield");
        Assert.Equal("level between S20-S22 and passed = false", field.GetAttribute("data-stands"));
        Assert.Equal("Reads: S20 to S22, Not passed", Read(drawer.Find(".fd-pql > .fd-says")));

        await field.TriggerEventAsync("onfilterasked", new FilterAskedEventArgs { Put = 1, Number = 1, Text = "songType = 'Remix' and pas", Caret = 26 });
        Assert.Equal(("songType = 'Remix'", "Show 2 charts"), (_told[^1], Foot(drawer)));
        await TurnToAsync(drawer, "Options");

        Assert.Equal(["Remix 2"], On(drawer));
        Assert.Equal(2, _told.Count);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task TurningFromOneSideToTheOtherChangesNothing()
    {
        var drawer = await OpenAsync("level != S20 and songtype is remix");

        await TurnToAsync(drawer, "PQL");
        await TurnToAsync(drawer, "Options");

        Assert.Empty(_told);
        await PressAsync(drawer, "Twists");
        Assert.Equal(["level != S20 and songtype is remix and skill = 'Twists'"], _told);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData("(level = S21 or level = D22) and bpm >= 200 and (songType = 'Remix' or skill <> 'Runs')", "Also on, and only in PQL: Song type: Remix or Skill: not Runs")]
    [InlineData("bpm between 173-181 and song contains 'bee'", "Also on, and only in PQL: BPM 173 to 181, “bee”")]
    [InlineData("level = S21 and pas", "The filter isn’t finished. Finish it in PQL")]
    public async Task WhatOptionsHasNoButtonForIsSaidInWordsThatLeadToPql(string filter, string says)
    {
        var drawer = await OpenAsync(filter);

        Assert.Equal(says, Read(drawer.Find(".fd-beyond")));

        await drawer.Find(".fd-beyond > button").ClickAsync(new MouseEventArgs());

        Assert.Equal(filter, drawer.Find(".fd-pql .piu-filterfield").GetAttribute("data-stands"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task ThreeQuickPressesAllCountAndOnlyTheLastAnswerIsDrawn()
    {
        var drawer = await OpenAsync("bpm <> 200");
        var waits = new TaskCompletionSource();
        Meanwhile = () => waits.Task;

        foreach (var words in new[] { "Remix", "Twists", "Arcade" }) await PressAsync(drawer, words);
        Assert.Equal("Show 4 charts", Foot(drawer));
        Assert.Empty(_told);
        waits.SetResult();

        drawer.WaitForAssertion(() => Assert.Equal(["bpm <> 200 and songType in ('Remix', 'Arcade') and skill = 'Twists'"], _told));
        Assert.Equal(["Twists 2", "Arcade 1", "Remix 1"], On(drawer));
        Assert.Equal("Show 2 charts", Foot(drawer));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public async Task APartThatIsFoldedIsntAskedAboutAndSaysWhatIsPickedInIt()
    {
        var drawer = await OpenAsync("bpm >= 200 and version in ('1.00.0', '1.03.0')");

        Assert.DoesNotContain(FilterPart.SpeedAndLength, _asked[^1].Open);
        Assert.Equal(["Your scores on other mixes", "Grade, plate and lists", "How hard it is", "Speed and length BPM 200 and up", "Through the mixes Added in 1.00.0 or 1.03.0"],
            drawer.FindAll(".fd-fold > summary").Select(Read));
        Assert.Empty(drawer.FindAll("details[data-field=SpeedAndLength] .piu-chip"));

        await UnfoldAsync(drawer, FilterPart.SpeedAndLength);

        Assert.Contains(FilterPart.SpeedAndLength, _asked[^1].Open);
        Assert.Equal("200 and up 1", On(drawer).Single());
        await PressAsync(drawer, "180 to 200");
        Assert.Equal("bpm between 180-200 and version in ('1.00.0', '1.03.0')", _told[^1]);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public async Task UpToAnUpdateIsOnePickAndTheUpdatesAreTheSameCondition()
    {
        var drawer = await OpenAsync("level >= D22");
        await UnfoldAsync(drawer, FilterPart.ThroughTheMixes);
        Assert.Equal(["Any update", "v1.03.0 (2)", "v1.02.0 (2)", "v1.01.0 (1)", "v1.00.0 (1)"], drawer.FindAll(".fd-upto option").Select(Read));

        await drawer.Find(".fd-upto select").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "v1.01.0" });
        Assert.Equal("level >= D22 and version <= '1.01.0'", _told[^1]);

        await PressAsync(drawer, "v1.02.0");
        Assert.Equal("level >= D22 and version = '1.02.0'", _told[^1]);

        await drawer.Find(".fd-upto select").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "v1.01.0" });
        await drawer.Find(".fd-upto select").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "" });
        Assert.Equal("level >= D22", _told[^1]);
    }

    [Fact]
    public async Task AStrokeOnTheMapWritesItsLevels()
    {
        var drawer = await OpenAsync("songType = 'Remix'");

        await drawer.Find(".piu-levelmap").TriggerEventAsync("onlevelspicked", new LevelsPickedEventArgs { Number = 1, To = "s21" });

        Assert.Equal(["level = S21 and songType = 'Remix'"], _told);
        Assert.Equal("S21", drawer.Find(".piu-levelmap").GetAttribute("data-holds"), ignoreCase: true);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public async Task ANameThatIsTypedIsLookedForAmongTheChartsAndForgottenOnceTheDrawerIsShut()
    {
        var drawer = await OpenAsync();
        Assert.Equal(["BanYa 2", "MAX 2", "Yahpp 1"], drawer.FindAll("[data-field=SongArtist] .piu-chip").Select(Read));

        await drawer.Find("[data-field=SongArtist] input[type=search]").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "slam" });
        Assert.Equal(["MAX 2"], drawer.FindAll("[data-field=SongArtist] .piu-chip").Select(Read));
        await PressAsync(drawer, "MAX");
        Assert.Equal(["artist = 'MAX'"], _told);

        await drawer.Find("[data-field=SongArtist] input[type=search]").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "nobody" });
        Assert.Equal(["MAX 2"], drawer.FindAll("[data-field=SongArtist] .piu-chip").Select(Read));

        await TurnAsync(drawer, isOpen: false);
        await TurnAsync(drawer, isOpen: true);
        Assert.Equal("", _asked[^1].SongArtist);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task ClearAllTakesTheFilterAndLeavesWhatIsTypedInTheSearch()
    {
        var drawer = await OpenAsync("songType = 'Remix' and (level = S21 or passed = true)", typed: "s21");

        await drawer.Find(".foot > [data-kind=quiet]").ClickAsync(new MouseEventArgs());

        Assert.Equal([""], _told);
        Assert.Equal(("", "s21"), (_asked[^1].Filter, _asked[^1].PlainSearch));
        Assert.True(drawer.Find(".foot > [data-kind=quiet]").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task TheListHearsOfAPressBeforeItHearsThatTheDrawerIsShut()
    {
        var heard = new List<string>();
        var waits = new TaskCompletionSource();
        var drawer = RenderComponent<FilterDrawer>(with => with.Add(d => d.Id, "filters").Add(d => d.Mixes, [MixEnum.Phoenix2]).Add(d => d.UserId, null)
            .Add(d => d.FilterChanged, heard.Add).Add(d => d.OpenChanged, isOpen => heard.Add(isOpen ? "open" : "shut")));
        await TurnAsync(drawer, isOpen: true);
        Meanwhile = () => waits.Task;

        await PressAsync(drawer, "Remix");
        var shut = TurnAsync(drawer, isOpen: false);
        waits.SetResult();
        await shut;

        Assert.Equal(["open", "songType = 'Remix'", "shut"], heard);
    }

    [Fact]
    public async Task ALastStrokeThatIsAnsweredOnceTheDrawerIsShutStillReachesTheList()
    {
        var drawer = await OpenAsync("level = S21");
        await TurnToAsync(drawer, "PQL");
        var field = drawer.Find(".fd-pql .piu-filterfield");

        var shut = TurnAsync(drawer, isOpen: false);
        await field.TriggerEventAsync("onfilterasked", new FilterAskedEventArgs { Put = 1, Number = 1, Text = "level = S21 and passed = false", Caret = 30 });
        await shut;

        Assert.Equal(["level = S21 and passed = false"], _told);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task AStrokeThatIsStillBeingAnsweredIsHeardBeforeTheDrawerSaysItIsShut()
    {
        var heard = new List<string>();
        var waits = new TaskCompletionSource();
        var drawer = RenderComponent<FilterDrawer>(with => with.Add(d => d.Id, "filters").Add(d => d.Mixes, [MixEnum.Phoenix2]).Add(d => d.UserId, null)
            .Add(d => d.FilterChanged, heard.Add).Add(d => d.OpenChanged, isOpen => heard.Add(isOpen ? "open" : "shut")));
        await TurnAsync(drawer, isOpen: true);
        await TurnToAsync(drawer, "PQL");
        Mediator.Setup(m => m.Send(It.IsAny<GetPqlHelpQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<PqlHelp> asked, CancellationToken _) =>
        {
            await waits.Task;
            return _charts.Help("", isSignedIn: false, how: _ => (GetPqlHelpQuery)asked);
        });

        var stroke = drawer.Find(".fd-pql .piu-filterfield").TriggerEventAsync("onfilterasked", new FilterAskedEventArgs { Put = 1, Number = 1, Text = "level = S21", Caret = 11 });
        var shut = TurnAsync(drawer, isOpen: false);
        waits.SetResult();
        await Task.WhenAll(stroke, shut);

        Assert.Equal(["open", "level = S21", "shut"], heard);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task AnUntouchedFilterNobodyCanReadShowsNoChartsInPqlAsInOptions()
    {
        var drawer = await OpenAsync("level =");
        Assert.Equal("Show 0 charts", Foot(drawer));

        await TurnToAsync(drawer, "PQL");
        Assert.Equal("Show 0 charts", Foot(drawer));
        Assert.Empty(_told);

        await WriteAsync(drawer, "mkae = 5");
        Assert.Equal(("", "Show 5 charts"), (_told[^1], Foot(drawer)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task ATextThatIsTooLongLeavesTheWholeListAndTheFootCountsIt()
    {
        var drawer = await OpenAsync("level = S21", typed: "slam");
        await TurnToAsync(drawer, "PQL");

        await WriteAsync(drawer, $"song = '{new string('a', 1_000)}'");

        drawer.WaitForAssertion(() => Assert.Equal(("", "Show 5 charts"), (_told[^1], Foot(drawer))));
        Assert.Equal(("", "slam"), (_asked[^1].Filter, _asked[^1].PlainSearch));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task APressThatIsStillBeingAnsweredStandsInPqlOnceItIsTurnedTo() => Within(async () =>
    {
        const string written = "bpm >= 180 and songType = 'Remix'";
        var drawer = await OpenAsync("bpm >= 180");
        var held = HoldTheAnswers();

        await PressAsync(drawer, "Remix");
        var turned = TurnToAsync(drawer, "PQL");
        await drawer.InvokeAsync(held.SetResult);
        await turned;

        drawer.WaitForAssertion(() => Assert.Equal(written, InTheField(drawer)));
        Assert.Equal([written], _told);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task WhoTurnsToPqlAndBackBeforeThePressIsAnsweredStaysInOptions() => Within(async () =>
    {
        var drawer = await OpenAsync("bpm >= 180");
        var held = HoldTheAnswers();

        await PressAsync(drawer, "Remix");
        var (there, back) = (TurnToAsync(drawer, "PQL"), TurnToAsync(drawer, "Options"));
        await drawer.InvokeAsync(held.SetResult);
        await Task.WhenAll(there, back);

        drawer.WaitForAssertion(() => Assert.Equal(["bpm >= 180 and songType = 'Remix'"], _told));
        Assert.Empty(drawer.FindAll(".fd-pql"));
        Assert.False(drawer.Find(".fd-options").HasAttribute("hidden"));
    });

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(false)]
    [InlineData(true)]
    public Task WhatIsWrittenAndStillBeingAnsweredStandsInOptionsOnceItIsTurnedTo(bool isAskedAgainOnLeaving) => Within(async () =>
    {
        const string written = "level = D22 and bpm >= 180";
        var drawer = await OpenAsync("level = D22");
        await TurnToAsync(drawer, "PQL");
        var held = HoldTheFieldsAnswers();

        var stroke = WriteAsync(drawer, written);
        var turned = TurnToAsync(drawer, "Options");
        var left = isAskedAgainOnLeaving ? WriteAsync(drawer, written, number: 2, leaves: true) : Task.CompletedTask;
        await drawer.InvokeAsync(held.SetResult);
        await Task.WhenAll(stroke, turned, left);

        drawer.WaitForAssertion(() => Assert.Empty(drawer.FindAll(".fd-pql")));
        Assert.Equal([written], _told);
        Assert.Equal(written, _asked[^1].Filter);
        await TurnToAsync(drawer, "PQL");
        Assert.Equal(written, InTheField(drawer));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task WhatIsWrittenBeforeTheDrawersFirstAnswerIsThereStays() => Within(async () =>
    {
        const string written = "level = D22 and bpm >= 200";
        var drawer = await OpenAsync("level = D22");
        await TurnAsync(drawer, isOpen: false);
        var held = HoldTheAnswers();

        await drawer.InvokeAsync(drawer.Instance.TurnToPqlAsync);
        var opened = TurnAsync(drawer, isOpen: true);
        await WriteAsync(drawer, written);
        Assert.Equal("Show 1 chart", Foot(drawer));
        await drawer.InvokeAsync(held.SetResult);
        await opened;

        Assert.Equal([written], _told);
        Assert.Equal("Show 1 chart", Foot(drawer));
        await TurnToAsync(drawer, "Options");
        Assert.Equal(written, _asked[^1].Filter);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task ClearAllAlsoClearsThePressThatIsStillBeingAnswered() => Within(async () =>
    {
        var drawer = await OpenAsync("bpm >= 180");
        var held = HoldTheAnswers();

        await PressAsync(drawer, "Remix");
        var cleared = drawer.Find(".foot > [data-kind=quiet]").ClickAsync(new MouseEventArgs());
        await drawer.InvokeAsync(held.SetResult);
        await cleared;

        drawer.WaitForAssertion(() => Assert.Equal([""], _told));
        Assert.Equal(("", "Show 5 charts"), (_asked[^1].Filter, Foot(drawer)));
        Assert.Empty(On(drawer));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task ClearAllInPqlAlsoClearsTheStrokeThatIsStillBeingAnswered() => Within(async () =>
    {
        var drawer = await OpenAsync("level = D22");
        await TurnToAsync(drawer, "PQL");
        var held = HoldTheFieldsAnswers();

        var stroke = WriteAsync(drawer, "level = D22 and bpm >= 180");
        var cleared = drawer.Find(".foot > [data-kind=quiet]").ClickAsync(new MouseEventArgs());
        await drawer.InvokeAsync(held.SetResult);
        await Task.WhenAll(stroke, cleared);

        drawer.WaitForAssertion(() => Assert.Equal(("", "", "Show 5 charts"), (_told[^1], InTheField(drawer), Foot(drawer))));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task WhateverWaitsEndsWhenTheDrawerIsShutAndThePageGoes() => Within(async () =>
    {
        var drawer = await OpenAsync("bpm >= 180");
        var held = HoldTheAnswers();
        await PressAsync(drawer, "Remix");

        var waiting = WhateverWaits(drawer);
        DisposeComponents();
        held.SetResult();

        await Task.WhenAll(waiting);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public Task WhateverWaitsEndsThoughAnAnswerFails() => Within(async () =>
    {
        var drawer = await OpenAsync("bpm >= 180");
        var held = HoldTheAnswers();
        await PressAsync(drawer, "Remix");

        var waiting = WhateverWaits(drawer);
        Meanwhile = () => Task.CompletedTask;
        held.SetException(new InvalidOperationException("No answer"));

        await Task.WhenAll(waiting.Select(each => Task.WhenAny(each)));
    });

    private static Task[] WhateverWaits(Page drawer) => [TurnToAsync(drawer, "PQL"), drawer.Find(".foot > [data-kind=quiet]").ClickAsync(new MouseEventArgs()), TurnAsync(drawer, isOpen: false)];
}
