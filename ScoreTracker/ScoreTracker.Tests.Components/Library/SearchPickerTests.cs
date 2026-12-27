using System.Collections.Concurrent;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SearchPickerTests : ComponentTestBase
{
    private static readonly Chart[] Charts =
    [
        SampleCharts.Odin, SampleCharts.Altale, SampleCharts.AltaleSingle, SampleCharts.Paradoxx, SampleCharts.ParadoxxLower, SampleCharts.Cleaner, SampleCharts.See,
        SampleCharts.StarCommand, SampleCharts.SolveMyHurt, SampleCharts.SolveMyHurtSingle, SampleCharts.Stager
    ];

    private readonly ConcurrentDictionary<string, TaskCompletionSource<IReadOnlyList<Found<Chart>>>> _asked = [];
    private readonly ConcurrentDictionary<string, CancellationToken> _tokens = [];
    private readonly List<Chart?> _told = [];

    public SearchPickerTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task AnOlderAnswerNeverReplacesANewerOneAndItsTokenIsCancelled()
    {
        var picker = DrawSlow();
        var older = TypeAsync(picker, "pa");
        var newer = TypeAsync(picker, "odin");

        Answer("odin");
        await newer;
        Assert.Equal(("Odin", "odin"), (Names(picker), FoundFor(picker)));
        Assert.True(_tokens["pa"].IsCancellationRequested);

        Answer("pa");
        await older;
        Assert.Equal(("Odin", "odin"), (Names(picker), FoundFor(picker)));
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task ThePageLooksForTheFirstHundredLettersAndTheAnswerIsToAllThatWasTyped()
    {
        var typed = string.Concat(Enumerable.Repeat("odin ", 30)).Trim();
        var picker = DrawSlow();
        var typing = TypeAsync(picker, typed);

        var asked = Assert.Single(_asked.Keys);
        _asked[asked].SetResult([Of(Charts[0])]);
        await typing;

        Assert.Equal((typed[..99], typed), (asked, FoundFor(picker)));
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task AnAnswerToFewerLettersIsShownWhileTheNextOneIsOnItsWayUnlessItIsEmpty()
    {
        var picker = DrawSlow();
        var first = TypeAsync(picker, "al");
        var second = TypeAsync(picker, "alt");
        var third = TypeAsync(picker, "altale d");

        Answer("al");
        await first;
        Assert.Equal(("Altale, Altale", "al"), (Names(picker), FoundFor(picker)));
        _asked["alt"].SetResult([]);
        await second;
        Assert.Equal(("Altale, Altale", "al"), (Names(picker), FoundFor(picker)));
        Answer("altale d");
        await third;
        Assert.Equal(("Altale", "altale d"), (Names(picker), FoundFor(picker)));
    }

    [Fact]
    public async Task APickIsToldOnceAndTheBoxKeepsItsNameAndItsPicture()
    {
        var picker = Draw(Keeping);
        await TypeAsync(picker, "odi");
        Assert.Empty(_told);

        await picker.Find(".hit").ClickAsync(new());

        Assert.Equal([SampleCharts.Odin], _told);
        Assert.Equal(("Odin", "Odin", ""), (TextIn(picker), picker.Find(".piu-picker").GetAttribute("data-picked"), FoundFor(picker)));
        Assert.NotEmpty(picker.FindAll(".pics > .piu-bubble"));
        Assert.NotEmpty(picker.FindAll(".pics > .piu-jacket"));
        await TypeAsync(picker, "Odin");
        await WriteAsync(picker, on: false);
        Assert.Single(_told);

        await WriteAsync(picker, on: true);
        await TypeAsync(picker, "Odi");
        Assert.Single(_told);
        await TypeAsync(picker, "");
        Assert.Equal([SampleCharts.Odin, null], _told);
        Assert.Null(picker.Find(".piu-picker").GetAttribute("data-picked"));
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task ThePagesAnswerToAPickChangesNothingAndNewsOfItsOwnIsPutInTheBox()
    {
        var picker = Draw(Keeping);
        await TypeAsync(picker, "odin");
        await picker.Find(".hit").ClickAsync(new());
        var puts = Puts(picker);
        picker.SetParametersAndRender(p => p.Add(s => s.Value, SampleCharts.Odin));
        Assert.Equal((puts, "Odin"), (Puts(picker), TextIn(picker)));

        picker.SetParametersAndRender(p => p.Add(s => s.Value, SampleCharts.See));
        Assert.NotEqual(puts, Puts(picker));
        Assert.Equal("See", TextIn(picker));

        await WriteAsync(picker, on: true);
        await TypeAsync(picker, "alt");
        picker.SetParametersAndRender(p => p.Add(s => s.Value, SampleCharts.Cleaner));
        Assert.Equal(("Altale, Altale", "alt"), (Names(picker), TextIn(picker)));
        await WriteAsync(picker, on: false);
        Assert.Equal(("Cleaner - SHORT CUT -", ""), (TextIn(picker), FoundFor(picker)));
        Assert.Equal([SampleCharts.Odin], _told);
    }

    [Fact]
    public async Task WithOnPickItActsAndEmptiesItself()
    {
        var picked = new List<Chart>();
        var picker = Draw(p => p.Add(s => s.OnPick, picked.Add));
        await TypeAsync(picker, "see");

        await picker.Find(".hit").ClickAsync(new());

        Assert.Equal([SampleCharts.See], picked);
        Assert.Equal(("", "", true), (TextIn(picker), FoundFor(picker), picker.Find(".piu-picker").HasAttribute("data-empties")));
        Assert.Empty(picker.Find(".pics").Children);

        await TypeAsync(picker, "see");
        await WriteAsync(picker, on: false);
        Assert.Single(picked);
        Assert.Equal("", Loose(picker));
    }

    [Fact]
    public async Task SeveralAreChipsEachWithAnXAndAPickedOneIsGreyInTheList()
    {
        IReadOnlySet<Chart> values = new HashSet<Chart> { SampleCharts.Odin };
        var picker = Draw(p => p.Add(s => s.Values, values).Add(s => s.ValuesChanged, more => values = more));
        Assert.Equal("Odin", Chips());
        Assert.Equal("Remove: Odin", picker.Find("[data-remove]").GetAttribute("aria-label"));

        await TypeAsync(picker, "s");
        await picker.FindAll(".hit").Single(row => row.GetAttribute("data-name") == "See").ClickAsync(new());
        picker.SetParametersAndRender(p => p.Add(s => s.Values, values));
        Assert.Equal(("Odin, See", ""), (Chips(), TextIn(picker)));

        await TypeAsync(picker, "see");
        var picked = picker.Find(".hit");
        Assert.Equal(("true", "Picked"), (picked.GetAttribute("aria-disabled"), picked.QuerySelector(".end")!.TextContent));
        await picked.ClickAsync(new());
        Assert.Equal(2, values.Count);

        await picker.Find("[data-remove]").ClickAsync(new());
        picker.SetParametersAndRender(p => p.Add(s => s.Values, values));
        Assert.Equal("See", Chips());
        return;

        string Chips() => string.Join(", ", picker.FindAll(".picks > .piu-chip").Select(chip => chip.TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task LeavingWithOneMatchTakesItAndSaysSoToAScreenReader()
    {
        var picker = Draw(Keeping);
        await WriteAsync(picker, on: true);
        await TypeAsync(picker, "odi");
        Assert.Empty(_told);

        await WriteAsync(picker, on: false);

        Assert.Equal([SampleCharts.Odin], _told);
        Assert.Equal(("Odin", "Odin"), (TextIn(picker), Loose(picker)));
        Assert.Single(picker.FindAll(".loose > .piu-hide"));
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData("alt", "2 fit. Pick one, or clear the box.")]
    [InlineData("gargoil", "Nothing fits. Try other letters, or clear the box.")]
    public async Task LeavingWithMoreOrNoneSaysSoAndKeepsTheLetters(string typed, string says)
    {
        var picker = Draw(Keeping);
        await WriteAsync(picker, on: true);
        await TypeAsync(picker, typed);
        Assert.Equal("", Loose(picker));

        await WriteAsync(picker, on: false);
        Assert.Equal((typed, says), (TextIn(picker), Loose(picker)));
        Assert.Empty(_told);

        await WriteAsync(picker, on: true);
        await TypeAsync(picker, "a");
        Assert.Equal("", Loose(picker));
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task LeavingBeforeTheAnswerWaitsForTheAnswerToWhatIsInTheBox()
    {
        var picker = DrawSlow(Keeping);
        await WriteAsync(picker, on: true);
        var older = TypeAsync(picker, "see");
        var newer = TypeAsync(picker, "odin");
        await WriteAsync(picker, on: false);

        Answer("see");
        await older;
        Assert.Equal((0, "odin"), (_told.Count, TextIn(picker)));
        Answer("odin");
        await newer;
        Assert.Equal([SampleCharts.Odin], _told);
        Assert.Equal("Odin", TextIn(picker));
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task ClearedWhileAnAnswerIsOnItsWayItStaysEmpty()
    {
        var picker = DrawSlow(Keeping);
        await WriteAsync(picker, on: true);
        var late = TypeAsync(picker, "odin");
        await TypeAsync(picker, "");
        await WriteAsync(picker, on: false);

        Answer("odin");
        await late;

        Assert.Equal(("", "", ""), (TextIn(picker), FoundFor(picker), Loose(picker)));
        Assert.Empty(_told);
        Assert.Empty(picker.FindAll(".hit"));
    }

    [Theory]
    [InlineData("odinx", "Try “odin”", "1 chart", "No chart called “odinx” in Phoenix 2")]
    [InlineData("altitude", "Try “alt”", "2 charts", "No chart called “altitude” in Phoenix 2")]
    [InlineData("zzzz", null, null, "No chart called “zzzz”")]
    public async Task NothingFoundSaysWhatWasLookedForAndOffersTheLongestBeginningThatFinds(string typed, string? offers, string? finds, string says)
    {
        var picker = Draw(_ => { });
        await TypeAsync(picker, typed);

        Assert.Equal(says, picker.Find(".hits > [role=status]").TextContent);
        Assert.Equal(offers, picker.FindAll(".hit .name").SingleOrDefault()?.TextContent);
        Assert.Equal(finds, picker.FindAll(".hit .end").SingleOrDefault()?.TextContent);
        Assert.Equal(offers?[5..^1], picker.FindAll(".hit").SingleOrDefault()?.GetAttribute("data-try"));
    }

    [Fact]
    public async Task ThePageCanSayItsOwnWordsWhenNothingMatches()
    {
        var picker = Draw(p => p.Add(s => s.Empty, "Nobody here is called {0}."));

        await TypeAsync(picker, "zz");

        Assert.Equal("Nobody here is called “zz”.", picker.Find(".hits > [role=status]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public async Task ASearchThatFailsSaysSoAndCanBeTriedAgain()
    {
        var works = false;
        var picker = RenderComponent<SearchPicker<Chart>>(p => p.Add(s => s.Label, "Chart").Add(s => s.Search, (words, _) => works ? Find(words) : throw new InvalidOperationException("no answer")));
        await WriteAsync(picker, on: true);
        await TypeAsync(picker, "odin");
        Assert.Equal(("The search didn’t answer", "Try again"), (picker.Find(".hits > [role=status]").TextContent, picker.Find(".hit").TextContent));

        works = true;
        await picker.Find("[data-again]").ClickAsync(new());

        Assert.Equal("Odin", Names(picker));
        Assert.True(picker.Find(".hits > [role=status]").HasAttribute("hidden"));
    }

    [Fact]
    public async Task AfterAQuarterOfASecondItIsWaitingAndGreyRowsStandThereUntilTheFirstAnswer()
    {
        var picker = DrawSlow();
        var first = TypeAsync(picker, "odin");
        Assert.False(IsBusy());
        picker.WaitForState(IsBusy, TimeSpan.FromSeconds(5));
        Assert.Equal(3, picker.FindAll(".hit[aria-hidden] .piu-skel:first-child").Count - 3);
        Assert.Empty(picker.FindAll("[role=option]"));

        Answer("odin");
        await first;
        Assert.False(IsBusy());
        Assert.Equal("Odin", Names(picker));
        var second = TypeAsync(picker, "alt");
        picker.WaitForState(IsBusy, TimeSpan.FromSeconds(5));
        Assert.Equal("Odin", Names(picker));
        Answer("alt");
        await second;
        return;

        bool IsBusy() => picker.Find(".piu-picker").HasAttribute("data-busy");
    }

    [Fact]
    public async Task UnderSeveralHeadingsOnlyTheFirstFewOfEachAreShownWithHowManyThereAre()
    {
        IReadOnlyList<Found<object>> all =
        [
            .. Enumerable.Range(1, 5).Select(at => new Found<object>($"player {at}", FoundKind.Player, $"Sam {at}") { Group = "Players" }),
            .. Charts.Where(chart => chart.Song.Name.ToString().StartsWith('S')).Select(chart => new Found<object>(chart, FoundKind.Chart, chart.Song.Name) { Mix = MixEnum.Phoenix2, Group = "Charts" }),
            new Found<object>("title", FoundKind.Title, "SCROOGE") { Group = "Titles", Note = "1,000 Doubles" }
        ];
        var picker = RenderComponent<SearchPicker<object>>(p => p.Add(s => s.Label, "Search the site").Add(s => s.OnPick, EventCallback.Factory.Create<object>(this, _ => { })).Add(s => s.Search, (_, _) => Task.FromResult(all)));

        await TypeAsync(picker, "s");

        Assert.Equal(["Players3 of 5", "Charts4 of 5", "Titles"], picker.FindAll(".list .piu-eyebrow").Select(heading => heading.TextContent));
        Assert.Equal([3, 4, 1], picker.FindAll(".list > [role=group]").Select(group => group.QuerySelectorAll("[role=option]").Length));
        Assert.Equal("1,000 Doubles", picker.FindAll(".hit")[^1].QuerySelector(".note")!.TextContent);
        Assert.Equal(Enumerable.Range(0, 8).Select(at => $"h-{at}"), picker.FindAll("[role=option]").Select(row => string.Join('-', row.Id!.Split('-')[^2..])));
    }

    [Fact]
    public async Task WhatWasPickedLatelyIsThereBeforeAnythingIsTypedAndGoesOnceSomethingIs()
    {
        var picker = Draw(p => p.Add(s => s.Recent, [Of(SampleCharts.Cleaner), Of(SampleCharts.Odin)]));
        Assert.Equal("Cleaner - SHORT CUT -, Odin", Names(picker));
        Assert.Equal("Recent", picker.Find(".list .piu-eyebrow").TextContent);
        Assert.False(picker.Find(".hit").HasAttribute("data-letters"));

        await TypeAsync(picker, "see");
        Assert.Equal("See", Names(picker));
        Assert.Equal("0-3", picker.Find(".hit").GetAttribute("data-letters"));
        await TypeAsync(picker, "");
        Assert.Equal("Cleaner - SHORT CUT -, Odin", Names(picker));
    }

    [Fact]
    public void WhatIsPickedHasItsNameAndPictureWithoutASearch()
    {
        Assert.Equal("Odin", TextIn(Draw(p => p.Add(s => s.Value, SampleCharts.Odin))));
        var player = RenderComponent<SearchPicker<PlayerCard>>(p => p.Add(s => s.Label, "Compare with").Add(s => s.Value, SamplePlayers.Haneul).Add(s => s.Search, (_, _) => Task.FromResult<IReadOnlyList<Found<PlayerCard>>>([])));
        Assert.Equal("Haneul", TextIn(player));
        Assert.Single(player.FindAll(".pics > .piu-face"));
        var known = RenderComponent<SearchPicker<int?>>(p => p.Add(s => s.Label, "Song").Add(s => s.Value, 7).Add(s => s.Recent, [new Found<int?>(7, FoundKind.Plain, "Seven")]).Add(s => s.Search, (_, _) => Task.FromResult<IReadOnlyList<Found<int?>>>([])));
        Assert.Equal("Seven", TextIn(known));
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public void NoPasswordManagerTakesItForALogin()
    {
        var box = Draw(p => p.Add(s => s.Placeholder, "Player’s name")).Find("input");

        Assert.Equal(("text", "combobox", "off", null), (box.GetAttribute("type"), box.GetAttribute("role"), box.GetAttribute("autocomplete"), box.GetAttribute("name")));
        Assert.StartsWith("search-", box.Id);
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public async Task AScreenReaderHearsWhatTheListIsOfAndWhatWasFound()
    {
        var picker = Draw(p => p.Add(s => s.Note, "On Phoenix 2.").Add(s => s.Error, "Pick the chart you played."));
        var box = picker.Find("input");
        Assert.Equal((picker.Find("[role=listbox]").Id, "Chart", "true"), (box.GetAttribute("aria-controls"), picker.Find("[role=listbox]").GetAttribute("aria-label"), box.GetAttribute("aria-invalid")));
        Assert.Equal(picker.Find(".label > label").GetAttribute("for"), box.Id);
        Assert.Contains("Pick the chart you played.", box.GetAttribute("aria-describedby")!.Split(' ').Select(id => picker.Find($"#{id}").TextContent.Trim()));

        await TypeAsync(picker, "odin");
        Assert.All(picker.FindAll("[role=option]"), row => Assert.Equal("false", row.GetAttribute("aria-selected")));
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task LettersThatWerentPickedAreGoneOnceTheyreTakenBack()
    {
        var chart = Charts[0];
        var picker = Draw(p =>
        {
            Keeping(p);
            p.Add(s => s.Value, chart);
        });
        await WriteAsync(picker, on: true);
        await TypeAsync(picker, "zzz");
        await WriteAsync(picker, on: false);
        Assert.Equal(("zzz", "Nothing fits. Try other letters, or clear the box."), (TextIn(picker), Loose(picker)));

        await picker.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { IsTakenBack = true });

        Assert.Equal((chart.Song.Name.ToString(), ""), (TextIn(picker), Loose(picker)));
        Assert.Empty(_told);
    }

    [Fact]
    public async Task WhatIsntFoundIsNamedWithTheMixOfWhatWasThereFromTheStart()
    {
        var picker = Draw(p => p.Add(s => s.Recent, Charts.Take(1).Select(Of).ToArray()));

        await TypeAsync(picker, "zzz");

        Assert.Equal("No chart called “zzz” in Phoenix 2", picker.Find(".none[role=status]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-007")]
    public async Task DiscardedInADialogItHoldsThePickItHadWhenTheDialogOpened()
    {
        var (had, picked) = (Charts[0], Charts[1]);
        var picker = Draw(p =>
        {
            Keeping(p);
            p.Add(s => s.Value, had).Add(s => s.Recent, Charts.Select(Of).ToArray());
        });
        Assert.Equal("1", PickOf(picker));
        await picker.Find($"[role=option][data-name=\"{picked.Song.Name}\"]").ClickAsync(new());
        Assert.Equal("2", PickOf(picker));

        await PutBackAsync(picker, 1);
        Assert.Equal((had.Song.Name.ToString(), "1"), (TextIn(picker), PickOf(picker)));
        await PutBackAsync(picker, 1);
        await PutBackAsync(picker, 0);

        Assert.Equal(("", "0"), (TextIn(picker), PickOf(picker)));
        Assert.Equal([picked, had, null], _told);
    }

    private static Task PutBackAsync(IRenderedFragment picker, int pick) => InTheBoxAsync(picker, box => box.TriggerEventAsync("onwriting", new WritingEventArgs { IsTakenBack = true, Pick = pick }));

    private static string? PickOf(IRenderedFragment picker) => picker.Find(".piu-picker").GetAttribute("data-pick");

    private static Found<Chart> Of(Chart chart) => new(chart, FoundKind.Chart, chart.Song.Name) { Mix = MixEnum.Phoenix2 };

    private static Task<IReadOnlyList<Found<Chart>>> Find(string words) => Task.FromResult(Closest.Among(Charts.Select(Of), words));

    private void Keeping(ComponentParameterCollectionBuilder<SearchPicker<Chart>> parameters) => parameters.Add(s => s.ValueChanged, EventCallback.Factory.Create<Chart?>(this, _told.Add));

    private IRenderedComponent<SearchPicker<Chart>> Draw(Action<ComponentParameterCollectionBuilder<SearchPicker<Chart>>> more) => RenderComponent<SearchPicker<Chart>>(p =>
    {
        p.Add(s => s.Label, "Chart").Add(s => s.Search, (words, _) => Find(words));
        more(p);
    });

    private IRenderedComponent<SearchPicker<Chart>> DrawSlow(Action<ComponentParameterCollectionBuilder<SearchPicker<Chart>>>? more = null) => RenderComponent<SearchPicker<Chart>>(p =>
    {
        p.Add(s => s.Label, "Chart").Add(s => s.Search, (words, cancel) =>
        {
            _tokens[words] = cancel;
            return _asked.GetOrAdd(words, _ => new TaskCompletionSource<IReadOnlyList<Found<Chart>>>()).Task;
        });
        more?.Invoke(p);
    });

    private void Answer(string words) => _asked[words].SetResult(Find(words).Result);

    private static Task InTheBoxAsync(IRenderedFragment picker, Func<AngleSharp.Dom.IElement, Task> does) => picker.InvokeAsync(() => does(picker.Find("input")));

    private static Task TypeAsync(IRenderedFragment picker, string text) => InTheBoxAsync(picker, box => box.ChangeAsync(new ChangeEventArgs { Value = text }));

    private static Task WriteAsync(IRenderedFragment picker, bool on) => InTheBoxAsync(picker, box => box.TriggerEventAsync("onwriting", new WritingEventArgs { On = on }));

    private static string Names(IRenderedFragment picker) => string.Join(", ", picker.FindAll("[role=option]").Select(row => row.GetAttribute("data-name")));

    private static string? TextIn(IRenderedFragment picker) => picker.Find("input").GetAttribute("value");

    private static string? Puts(IRenderedFragment picker) => picker.Find("input").GetAttribute("data-put");

    private static string FoundFor(IRenderedFragment picker) => picker.Find(".piu-picker").GetAttribute("data-found") ?? "";

    private static string Loose(IRenderedFragment picker) => picker.Find(".loose").TextContent.Trim();
}
