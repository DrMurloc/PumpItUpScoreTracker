using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartListOvertakingTests : ComponentTestBase
{
    private const string OnlyPassed = "passed = true";
    private const string PassedOnAnyOfThem = "passedOn <> none";
    private const string NewThere = "version = '1.03.0'";

    private static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(30);
    private static readonly ChartSearchResult Bee = A("Bee"), Moonlight = A("Moonlight");

    private readonly List<(GetChartListQuery Asked, TaskCompletionSource<ChartListPage> Answer)> _held = [];
    private readonly List<(GetMixNumbersQuery Asked, TaskCompletionSource<MixNumbers> Answer)> _counting = [];
    private readonly List<string> _sent = [];
    private readonly HashSet<Guid> _toDo = [];
    private readonly HashSet<Guid> _passed = [];
    private bool _holds;
    private bool _holdsTheNumbers;
    private int _asked;
    private int _counted;

    public ChartListOvertakingTests()
    {
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<ChartListPage> query, CancellationToken _) => AnswerAsync((GetChartListQuery)query));
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new PlayersCharts(_toDo.ToHashSet(), new HashSet<Guid>(), _passed.ToHashSet(), new HashSet<Guid>(), _passed.ToHashSet()));
        Mediator.Setup(m => m.Send(It.IsAny<GetMixNumbersQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<MixNumbers> query, CancellationToken _) => CountAsync((GetMixNumbersQuery)query));
        Mediator.Setup(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) => _toDo.Add(((SaveChartToListCommand)command).ChartId)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<RemoveChartFromListCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) => _toDo.Remove(((RemoveChartFromListCommand)command).ChartId)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest<ScoreSaveResult> command, CancellationToken _) => _passed.Add(((UpdatePhoenixBestAttemptCommand)command).ChartId)).ReturnsAsync(new ScoreSaveResult());
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Services.AddMemoryCache();
        Services.AddLogging();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        ComponentFactories.AddStub<ChartDetailsDialog>(given => $"<div data-details data-to-do=\"{given.Get(d => d.IsToDo)}\" data-place=\"{given.Get(d => d.OfficialPlace)}\" data-mix=\"{given.Get(d => d.Mix)}\">{given.Get(d => d.Chart).Song.Name}</div>");
        SetRendererInfo(new RendererInfo("Server", true));
    }

    private static ChartSearchResult A(string song) => new(new ChartBuilder().WithSongName(song).WithMix(MixEnum.Phoenix2).WithLevel(20).Build(), MixEnum.Phoenix, [], null, null, null, null, null, null, 0, 0, null);

    private Task<ChartListPage> AnswerAsync(GetChartListQuery asked)
    {
        _asked++;
        if (!_holds) return Task.FromResult(PageOf(asked));
        var answer = new TaskCompletionSource<ChartListPage>();
        _held.Add((asked, answer));
        return answer.Task;
    }

    private Task<MixNumbers> CountAsync(GetMixNumbersQuery asked)
    {
        _counted++;
        if (!_holdsTheNumbers) return Task.FromResult(NumbersOf(asked));
        var answer = new TaskCompletionSource<MixNumbers>();
        _counting.Add((asked, answer));
        return answer.Task;
    }

    private static MixNumbers NumbersOf(GetMixNumbersQuery asked) => new(new Dictionary<MixEnum, int> { [MixEnum.XX] = 1_000 + (asked.Text ?? "").Length + (string.IsNullOrEmpty(asked.Filter) ? 0 : 500) }, new Dictionary<MixEnum, int>());

    private static ChartListPage PageOf(GetChartListQuery asked)
    {
        var passed = asked.Mixes.Count > 1 ? PassedOnAnyOfThem : OnlyPassed;
        var isOn = asked.FilterIsFrom == null ? asked.Filter == passed : asked.Filter is OnlyPassed or PassedOnAnyOfThem;
        var isLost = asked is { FilterIsFrom: not null, Filter: NewThere } && asked.Mixes.SequenceEqual([MixEnum.Prex3]);
        var (filter, mix) = (isOn ? passed : isLost ? "" : asked.Filter ?? "", ChartListMixes.NewestOf(asked.Mixes));
        return new ChartListPage([Read(Bee, mix), Read(Moonlight, mix)], 48, asked.Page ?? 1)
        {
            Filter = filter, WrittenFilter = filter, Ids = [Bee.Chart.Id, Moonlight.Chart.Id],
            QuickFilters = [new ChartListQuickFilter(QuickFilterKind.Passed, isOn ? "" : passed, isOn, 1, [])], HasOtherQuickFiltersOn = isLost
        };
    }

    private static ChartSearchResult Read(ChartSearchResult chart, MixEnum on) => on == MixEnum.Phoenix2 ? chart : chart with { Chart = chart.Chart with { Mix = on } };

    private IRenderedComponent<LiveChartList> Open(string query = "")
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/Charts{query}");
        return RenderComponent<LiveChartList>(p => p.Add(live => live.Opens, Guid.NewGuid()));
    }

    private static Task Within(Func<Task> all) => Task.Run(all).WaitAsync(LongerThanItEverTakes);

    private static async Task Type(IRenderedComponent<LiveChartList> page, string words) => await page.InvokeAsync(() => { _ = page.FindComponent<SearchLine>().Instance.ValueChanged.InvokeAsync(words); });

    private static async Task Press(IRenderedComponent<LiveChartList> page) => await page.Find(".piu-quick input").ChangeAsync(new ChangeEventArgs { Value = !page.Find(".piu-quick input").HasAttribute("checked") });

    private static async Task LookAt(IRenderedComponent<LiveChartList> page, IReadOnlyList<MixEnum>? mixes) => await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnLook.InvokeAsync(mixes); });

    private static async Task Slide(IRenderedComponent<LiveChartList> page, bool isResting, MixEnum mix, CancellationToken until = default) => await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnSlide.InvokeAsync(new MixLook([mix], isResting, until)); });

    private static async Task TurnYou(IRenderedComponent<LiveChartList> page, bool isOn) => await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnYou.InvokeAsync(isOn); });

    private static string? Written(IRenderedFragment page) => page.Find("[data-cl-live]").GetAttribute("data-writes");

    private static MixEnum Looked(IRenderedFragment page) => page.FindComponent<MixBar>().Instance.Looked.Single();

    private static MixEnum ReadOn(IRenderedFragment page) => page.FindComponent<ChartListView>().Instance.List.Charts.Charts[0].Chart.Mix;

    private static int? NumberOnXx(IRenderedFragment page) => page.FindComponent<MixBar>().Instance.Counts.TryGetValue(MixEnum.XX, out var count) ? count : null;

    private static async Task TurnToDo(IRenderedComponent<LiveChartList> page) => await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnToDo.InvokeAsync(Bee.Chart); });

    private static async Task Save(IRenderedComponent<LiveChartList> page)
    {
        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnRecord.InvokeAsync(page.FindComponent<ChartListView>().Instance.List.Charts.Charts[0].Chart));
        await page.InvokeAsync(() => { _ = page.FindComponent<ScoreInPlace>().Instance.OnSave.InvokeAsync(new ScoreEntry(955_555, PhoenixPlate.SuperbGame)); });
    }

    private async Task LetAllGoAsync(IRenderedComponent<LiveChartList> page, bool newestFirst = true)
    {
        _holds = false;
        var all = newestFirst ? _held.AsEnumerable().Reverse().ToArray() : _held.ToArray();
        _held.Clear();
        foreach (var (asked, answer) in all) await page.InvokeAsync(() => answer.SetResult(PageOf(asked)));
    }

    private static string AddressOf(IRenderedFragment page) => Uri.UnescapeDataString(page.Find("[data-cl-live]").GetAttribute("data-address")!);

    private static void Rests(IRenderedFragment page, string address, string? border)
    {
        page.WaitForAssertion(() =>
        {
            Assert.Null(page.Find("[data-cl-live]").GetAttribute("aria-busy"));
            Assert.Equal(address, AddressOf(page));
            Assert.Equal(border, page.Find(".piu-chart").GetAttribute("data-state"));
        }, LongerThanItEverTakes);
    }

    public static TheoryData<string, string, bool> WhatOvertakesWhat()
    {
        var all = new TheoryData<string, string, bool>();
        foreach (var goesOn in new[] { "a word", "a sort", "a page", "Back" })
        foreach (var isSaved in new[] { "To Do", "a score" })
        foreach (var newestFirst in new[] { true, false })
            all.Add(goesOn, isSaved, newestFirst);
        return all;
    }

    [Theory]
    [Trait("Verifies", "CHLIST-004")]
    [Trait("Verifies", "CHLIST-012")]
    [MemberData(nameof(WhatOvertakesWhat))]
    public Task WhateverIsOnItsWayAPressAfterASaveIsAnsweredAndTheBorderIsTheNewOne(string goesOn, string isSaved, bool newestFirst) => Within(async () =>
    {
        var page = Open();
        _holds = true;

        if (goesOn == "a word") await Type(page, "bee");
        else await page.InvokeAsync(() => { _ = goesOn == "Back" ? page.Instance.Went("/Charts?Text=bee") : page.Instance.GoTo(goesOn == "a page" ? "/Charts?Page=2" : "/Charts?Sort=BPM"); });
        if (isSaved == "To Do") await TurnToDo(page);
        else await Save(page);
        page.WaitForState(() => _held.Count == 2, LongerThanItEverTakes);
        await Press(page);
        Assert.Equal("true", page.Find("[data-cl-live]").GetAttribute("aria-busy"));
        await LetAllGoAsync(page, newestFirst);

        Rests(page, goesOn switch { "a sort" => $"/Charts?Filter={OnlyPassed}&Sort=BPM", "a page" => $"/Charts?Filter={OnlyPassed}", _ => $"/Charts?Text=bee&Filter={OnlyPassed}" }, isSaved == "To Do" ? "todo" : "passed");
        Assert.Equal(4, _asked);
    });

    [Theory]
    [Trait("Verifies", "CHLIST-012")]
    [InlineData(true)]
    [InlineData(false)]
    public Task WhatsTypedBeforeASavedScoreIsReadAgainBringsItsBorderAlong(bool newestFirst) => Within(async () =>
    {
        var page = Open();
        _holds = true;

        await Save(page);
        page.WaitForState(() => _held.Count == 1, LongerThanItEverTakes);
        await Type(page, "b");
        await Type(page, "be");
        await LetAllGoAsync(page, newestFirst);

        Rests(page, "/Charts?Text=be", "passed");
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public Task ThePageThatWasTurnedStillBeginsAtItsTopWhenASaveIsReadOverIt() => Within(async () =>
    {
        var page = Open();
        _holds = true;

        await page.InvokeAsync(() => { _ = page.Instance.GoTo("/Charts?Page=2"); });
        await TurnToDo(page);
        page.WaitForState(() => _held.Count == 2, LongerThanItEverTakes);
        await LetAllGoAsync(page);

        Rests(page, "/Charts?Page=2", "todo");
        Assert.EndsWith(" page", page.Find("[data-cl-live]").GetAttribute("data-drawn"), StringComparison.Ordinal);
    });

    [Fact]
    public Task AQuestionNobodyWaitsForAnyMoreIsNotWorkedOut() => Within(async () =>
    {
        var page = Open("?Mixes=All");
        page.WaitForState(() => NumberOnXx(page) != null, LongerThanItEverTakes);
        (_asked, _counted) = (0, 0);

        await page.InvokeAsync(() =>
        {
            foreach (var words in new[] { "b", "be", "bee" }) _ = page.Instance.GoTo($"/Charts?Mixes=All&Text={words}");
        });

        Rests(page, "/Charts?Mixes=All&Text=bee", null);
        page.WaitForAssertion(() => Assert.Equal(1_003, NumberOnXx(page)), LongerThanItEverTakes);
        Assert.Equal((1, 1), (_asked, _counted));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public Task APressThatWaitsIsForgottenWhenSomebodyGoesBack() => Within(async () =>
    {
        var page = Open();
        _holds = true;

        await Type(page, "bee");
        await Press(page);
        await page.InvokeAsync(() => { _ = page.Instance.Went("/Charts"); });
        await LetAllGoAsync(page);

        Rests(page, "/Charts", null);
        Assert.Equal(3, _asked);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    public Task ToDoPressedTwiceAtOnceIsOffAgainAndSavedInThatOrder() => Within(async () =>
    {
        var first = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>())).Returns(async () => { _sent.Add("on"); await first.Task; _toDo.Add(Bee.Chart.Id); });
        Mediator.Setup(m => m.Send(It.IsAny<RemoveChartFromListCommand>(), It.IsAny<CancellationToken>())).Returns(() => { _sent.Add("off"); _toDo.Remove(Bee.Chart.Id); return Task.CompletedTask; });
        var page = Open();

        await TurnToDo(page);
        await TurnToDo(page);
        await Type(page, "bee");
        Assert.Equal(["on"], _sent);
        Assert.Null(page.Find(".piu-chart").GetAttribute("data-state"));
        await page.InvokeAsync(first.SetResult);

        page.WaitForState(() => _sent.Count == 2, LongerThanItEverTakes);
        Rests(page, "/Charts?Text=bee", null);
        Assert.Empty(_toDo);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    public Task ToDoTurnedInTheDetailsStandsWhenAnOlderAnswerComesAndIsReadOnceTheyClose() => Within(async () =>
    {
        var page = Open();
        _holds = true;

        await Type(page, "bee");
        await page.InvokeAsync(() => page.Instance.Open(Bee.Chart.Id, 0));
        await TurnToDo(page);
        await LetAllGoAsync(page);
        page.WaitForAssertion(() => Assert.Equal("True", page.Find("[data-details]").GetAttribute("data-to-do")), LongerThanItEverTakes);
        Assert.Equal(2, _asked);

        await page.InvokeAsync(() => { _ = page.Instance.Went("/Charts"); });
        Rests(page, "/Charts", "todo");
    });

    [Fact]
    public Task NothingGoesOnOnceThePageIsGone() => Within(async () =>
    {
        var page = Open();
        _holds = true;
        await Type(page, "bee");
        await TurnToDo(page);
        page.WaitForState(() => _held.Count == 2, LongerThanItEverTakes);
        await Press(page);
        var live = page.Instance;
        var asked = _asked;

        await page.InvokeAsync(async () => await live.DisposeAsync());
        await LetAllGoAsync(page);
        await page.InvokeAsync(() => live.GoTo("/Charts?Page=2"));
        await page.InvokeAsync(() => live.Went("/Charts"));

        Assert.Equal(asked, _asked);
    });

    [Fact]
    public Task AnAnswerThatFailsLeavesAPageThatStillAnswers() => Within(async () =>
    {
        var page = Open();
        _holds = true;
        var fails = page.InvokeAsync(() => page.Instance.GoTo("/Charts?Sort=BPM"));
        page.WaitForState(() => _held.Count == 1, LongerThanItEverTakes);
        await Press(page);
        _holds = false;

        await page.InvokeAsync(() => _held[0].Answer.SetException(new TimeoutException()));

        await Assert.ThrowsAsync<TimeoutException>(() => fails);
        Rests(page, $"/Charts?Filter={OnlyPassed}&Sort=BPM", null);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    public Task OfLooksPickedOneAfterTheOtherTheLastIsKept() => Within(async () =>
    {
        var first = new TaskCompletionSource();
        var kept = new List<string>();
        UiSettings.Setup(s => s.SetSetting("Density__Charts", It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns((string _, string look, CancellationToken _) =>
        {
            kept.Add(look);
            return kept.Count == 1 ? first.Task : Task.CompletedTask;
        });
        var page = Open();

        foreach (var look in new[] { UiDensity.Compact, UiDensity.Comfortable, UiDensity.Table }) await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.DensityChanged.InvokeAsync(look); });
        await page.InvokeAsync(first.SetResult);

        page.WaitForAssertion(() => Assert.Equal(["Compact", "Table"], kept), LongerThanItEverTakes);
        Assert.NotEmpty(page.FindAll(".piu-chartrow"));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    public Task AVisitorsPickIsntUndoneByTheLookTheirBrowserKeptBefore() => Within(async () =>
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        var before = new TaskCompletionSource<string?>();
        UiSettings.SetupSequence(s => s.GetSetting("Density__Charts", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync((string?)null).Returns(before.Task);
        var page = Open();

        await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.DensityChanged.InvokeAsync(UiDensity.Table); });
        await page.InvokeAsync(() => before.SetResult("Compact"));

        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".piu-chartrow")), LongerThanItEverTakes);
        Assert.Empty(page.FindAll(".piu-tile"));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public Task AListThatComesLateHasItsScriptToo() => Within(async () =>
    {
        _holds = true;
        var page = Open();
        Assert.Empty(page.FindAll("[data-cl-live]"));

        await LetAllGoAsync(page);

        page.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["import"]), LongerThanItEverTakes);
        Rests(page, "/Charts", null);
    });

    [Theory]
    [Trait("Verifies", "CHLIST-012")]
    [InlineData(false)]
    [InlineData(true)]
    public Task AScoreThatsStillBeingSavedLeavesTheNextFormOpenAndSaysWhenItCouldntBe(bool fails) => Within(async () =>
    {
        var saved = new TaskCompletionSource<ScoreSaveResult>();
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Returns(saved.Task);
        var page = Open();
        var form = page.FindComponent<RecordOnACard>();

        await Save(page);
        await page.InvokeAsync(() => form.Instance.OpenChanged.InvokeAsync(false));
        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnRecord.InvokeAsync(Moonlight.Chart));
        await page.InvokeAsync(() => { if (fails) saved.SetException(new TimeoutException()); else saved.SetResult(new ScoreSaveResult()); });

        page.WaitForState(() => fails || _asked == 2, LongerThanItEverTakes);
        Assert.Equal((true, "Moonlight"), (form.Instance.Open, form.Instance.Chart!.Song.Name.ToString()));
        Assert.DoesNotContain("There was an error", form.Markup, StringComparison.Ordinal);
        page.WaitForAssertion(() => Assert.Equal(fails, JSInterop.Invocations["PIU.toast"].Any(toast => $"{toast.Arguments[1]}".Contains("There was an error while recording the score", StringComparison.Ordinal))), LongerThanItEverTakes);
    });

    [Fact]
    [Trait("Verifies", "POPULAR-017")]
    public Task APlaceThatComesLateIsntSaidOfTheNextChart() => Within(async () =>
    {
        var places = new TaskCompletionSource<IReadOnlyList<OfficialPopularityRecord>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>())).Returns(places.Task);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var page = Open();

        await page.InvokeAsync(() => { _ = page.Instance.Open(Bee.Chart.Id, 0); });
        await page.InvokeAsync(() => { _ = page.Instance.Open(Moonlight.Chart.Id, 0); });
        await page.InvokeAsync(() => places.SetResult([new OfficialPopularityRecord(Bee.Chart.Id, 3, null, [])]));

        Assert.Equal(("Moonlight", ""), (page.Find("[data-details]").TextContent, page.Find("[data-details]").GetAttribute("data-place")));
    });

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(true)]
    [InlineData(false)]
    public Task TheListFollowsTheThumbAndLettingGoIsOneStepHoweverManyMixesItWentOver(bool newestFirst) => Within(async () =>
    {
        var page = Open("?Mixes=All&Page=2");
        _holds = true;

        foreach (var mix in new[] { MixEnum.XX, MixEnum.Prime, MixEnum.Fiesta }) await Slide(page, isResting: true, mix);
        Assert.Equal((MixEnum.Fiesta, null, "/Charts?Mixes=All&Page=2"), (Looked(page), Written(page), AddressOf(page)));
        await LetAllGoAsync(page, newestFirst);
        page.WaitForAssertion(() => Assert.Equal(MixEnum.Fiesta, ReadOn(page)), LongerThanItEverTakes);
        Assert.Equal((null, "/Charts?Mixes=All&Page=2"), (Written(page), AddressOf(page)));

        await Slide(page, isResting: false, MixEnum.Fiesta);

        Rests(page, "/Charts?Mixes=fiesta", null);
        Assert.Equal(("1 step", 4, MixEnum.Fiesta), (Written(page), _asked, Looked(page)));
    });

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData(true)]
    [InlineData(false)]
    public Task AThumbThatLetsGoBeforeTheAnswerIsThereGetsItAllTheSame(bool movedOn) => Within(async () =>
    {
        var page = Open($"?Mixes=All&Filter={PassedOnAnyOfThem}");
        var overtaken = new CancellationTokenSource();
        _holds = true;

        await Slide(page, isResting: true, MixEnum.XX, overtaken.Token);
        if (movedOn) await overtaken.CancelAsync();
        await Slide(page, isResting: false, movedOn ? MixEnum.Prime : MixEnum.XX);
        Assert.Equal(("1 step", $"/Charts?Mixes={(movedOn ? "prime" : "xx")}&Filter={PassedOnAnyOfThem}&FilterFrom=All"), (Written(page), AddressOf(page)));
        await LetAllGoAsync(page);

        Rests(page, $"/Charts?Mixes={(movedOn ? "prime" : "xx")}&Filter={OnlyPassed}", null);
        Assert.Equal(("1 step", movedOn ? 3 : 2), (Written(page), _asked));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public Task AThumbThatComesBackToWhereItBeganLeavesNoStepAndTheListAsItWas() => Within(async () =>
    {
        var page = Open("?Mixes=xx&Page=2");

        await Slide(page, isResting: true, MixEnum.Prime);
        await Slide(page, isResting: false, MixEnum.XX);

        Rests(page, "/Charts?Mixes=xx&Page=2", null);
        Assert.Equal((null, MixEnum.XX), (Written(page), ReadOn(page)));
    });

    public static TheoryData<string, bool> WhatComesAfterALook()
    {
        var all = new TheoryData<string, bool>();
        foreach (var next in new[] { "a word", "a sort", "You", "a quick filter", "home", "Back", "a score" })
        foreach (var newestFirst in new[] { true, false })
            all.Add(next, newestFirst);
        return all;
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-022")]
    [MemberData(nameof(WhatComesAfterALook))]
    public Task WhatComesWhileAllMixesAreOnTheirWayBuildsOnThemAndTheQuickFilterGoesAlong(string next, bool newestFirst) => Within(async () =>
    {
        var page = Open($"?Filter={OnlyPassed}");
        _holds = true;

        await LookAt(page, ChartListMixes.All);
        Assert.Equal(("1 step", "true"), (Written(page), page.Find(".mx-which button:last-child").GetAttribute("aria-pressed")));
        switch (next)
        {
            case "a word": await Type(page, "bee"); break;
            case "a sort": await page.InvokeAsync(() => { _ = page.Instance.GoTo(page.FindComponent<ChartListView>().Instance.Asked.SortedBy(ChartSearchSort.Bpm).Written); }); break;
            case "You": await TurnYou(page, isOn: true); break;
            case "a quick filter": await Press(page); break;
            case "home": await LookAt(page, null); break;
            case "Back": await page.InvokeAsync(() => { _ = page.Instance.Went($"/Charts?Filter={OnlyPassed}"); }); break;
            default: await Save(page); page.WaitForState(() => _held.Count == 2, LongerThanItEverTakes); break;
        }

        await LetAllGoAsync(page, newestFirst);

        Rests(page, next switch
        {
            "a word" => $"/Charts?Mixes=All&Text=bee&Filter={PassedOnAnyOfThem}",
            "a sort" => $"/Charts?Mixes=All&Filter={PassedOnAnyOfThem}&Sort=BPM",
            "You" => $"/Charts?Mixes=All&Filter={PassedOnAnyOfThem}&You=1",
            "a quick filter" => "/Charts?Mixes=All",
            "home" or "Back" => $"/Charts?Filter={OnlyPassed}",
            _ => $"/Charts?Mixes=All&Filter={PassedOnAnyOfThem}"
        }, next == "a score" ? "passed" : null);
        Assert.Equal(next is "home" or "Back" ? 0 : 1, page.FindAll(".piu-mixbar").Count);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public Task BackWhileTheThumbIsDownIsWhereItsNextMoveBegins() => Within(async () =>
    {
        var page = Open("?Mixes=All&Text=bee");

        await Slide(page, isResting: true, MixEnum.XX);
        await page.InvokeAsync(() => page.Instance.Went("/Charts?Mixes=prime"));
        Rests(page, "/Charts?Mixes=prime", null);
        Assert.Equal((null, MixEnum.Prime), (Written(page), Looked(page)));

        await Slide(page, isResting: false, MixEnum.Fiesta);
        Rests(page, "/Charts?Mixes=fiesta", null);
    });

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(true)]
    [InlineData(false)]
    public Task TheNumbersOfTheBarAndTheListNeverWaitForEachOtherAndTheLastOnesCount(bool newestFirst) => Within(async () =>
    {
        var page = Open("?Mixes=All");
        page.WaitForAssertion(() => Assert.Equal(1_000, NumberOnXx(page)), LongerThanItEverTakes);
        (_holds, _holdsTheNumbers) = (true, true);

        await Type(page, "b");
        page.WaitForState(() => _counting.Count == 1, LongerThanItEverTakes);
        await Type(page, "bee");
        page.WaitForState(() => _counting.Count == 2, LongerThanItEverTakes);
        foreach (var (asked, answer) in newestFirst ? _counting.AsEnumerable().Reverse().ToArray() : _counting.ToArray()) await page.InvokeAsync(() => answer.SetResult(NumbersOf(asked)));
        page.WaitForAssertion(() => Assert.Equal(1_003, NumberOnXx(page)), LongerThanItEverTakes);
        Assert.Equal("true", page.Find("[data-cl-live]").GetAttribute("aria-busy"));

        await LetAllGoAsync(page, newestFirst);
        await Type(page, "");
        Rests(page, "/Charts?Mixes=All", null);
        Assert.Equal(1_003, NumberOnXx(page));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    public Task TheNumbersAreAskedForOnceForASearchAgainAfterASaveAndNeverOnTheMixInViewAlone() => Within(async () =>
    {
        var page = Open($"?Filter={OnlyPassed}");
        await Type(page, "bee");
        Assert.Equal(0, _counted);

        await LookAt(page, ChartListMixes.All);
        foreach (var mix in new[] { MixEnum.XX, MixEnum.Prime }) await Slide(page, isResting: true, mix);
        await Slide(page, isResting: false, MixEnum.Prime);
        await TurnYou(page, isOn: true);
        Rests(page, $"/Charts?Mixes=prime&Text=bee&Filter={OnlyPassed}&You=1", null);
        Assert.Equal(1, _counted);

        await Save(page);
        page.WaitForAssertion(() => Assert.Equal(2, _counted), LongerThanItEverTakes);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    public Task UntilItsNumbersAreThereTheBarSaysSoAndItsThumbMovesAllTheSame() => Within(async () =>
    {
        _holdsTheNumbers = true;
        var page = Open("?Mixes=All");

        Assert.Equal("true", page.Find(".piu-mixbar").GetAttribute("aria-busy"));
        Assert.DoesNotContain("no data yet", page.Find(".piu-mixbar").OuterHtml, StringComparison.Ordinal);
        await Slide(page, isResting: false, MixEnum.XX);
        Rests(page, "/Charts?Mixes=xx", null);

        await page.InvokeAsync(() => _counting[^1].Answer.SetResult(NumbersOf(_counting[^1].Asked)));
        page.WaitForAssertion(() => Assert.Equal((null, 1_000), (page.Find(".piu-mixbar").GetAttribute("aria-busy"), NumberOnXx(page))), LongerThanItEverTakes);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    [Trait("Verifies", "CHLIST-020")]
    public Task ATapBelongsToTheListItWasOnThoughThatMovedOnMeanwhile() => Within(async () =>
    {
        var page = Open("?Mixes=xx");

        await Slide(page, isResting: false, MixEnum.Prime);
        Assert.True(await page.InvokeAsync(() => page.Instance.Open(Bee.Chart.Id, 0)));
        Assert.Equal((MixEnum.Prime, "XX"), (ReadOn(page), page.Find("[data-details]").GetAttribute("data-mix")));
        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnRecord.InvokeAsync(Bee.Chart with { Mix = MixEnum.XX }));
        Assert.Equal((true, MixEnum.XX), (page.FindComponent<RecordOnACard>().Instance.Open, page.FindComponent<RecordOnACard>().Instance.Chart!.Mix));

        await Slide(page, isResting: false, MixEnum.Fiesta);
        Assert.False(await page.InvokeAsync(() => page.Instance.Open(Bee.Chart.Id, 0)));
    });

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("where it rested")]
    [InlineData("before the list was there")]
    [InlineData("at once")]
    public Task WhereAQuickFilterCantGoAlongTheBarIsCountedAnewOnceTheThumbLetsGo(string letsGo) => Within(async () =>
    {
        var page = Open($"?Mixes=All&Filter={NewThere}");
        page.WaitForAssertion(() => Assert.Equal((1_500, 1), (NumberOnXx(page), _counted)), LongerThanItEverTakes);
        _holds = letsGo == "before the list was there";

        if (letsGo != "at once") await Slide(page, isResting: true, MixEnum.Prex3);
        Assert.Equal((1_500, 1), (NumberOnXx(page), _counted));
        await Slide(page, isResting: false, MixEnum.Prex3);
        await LetAllGoAsync(page);

        Rests(page, "/Charts?Mixes=the-prex-3", null);
        page.WaitForAssertion(() => Assert.Equal((1_000, 2), (NumberOnXx(page), _counted)), LongerThanItEverTakes);
    });

    [Fact]
    [Trait("Verifies", "CHLIST-022")]
    public Task AThumbThatOnlyRestedWhereAQuickFilterCantGoAlongStillHasItAndTheBarsNumbers() => Within(async () =>
    {
        var page = Open($"?Mixes=All&Filter={NewThere}");

        await Slide(page, isResting: true, MixEnum.Prex3);
        await Slide(page, isResting: false, MixEnum.XX);

        Rests(page, $"/Charts?Mixes=xx&Filter={NewThere}", null);
        Assert.Equal((1_500, 1), (NumberOnXx(page), _counted));
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-022")]
    public Task AStepLeftBeforeItsListWasThereIsReadWithItsQuickFilterByWhoeverComesBackToIt() => Within(async () =>
    {
        var page = Open($"?Filter={OnlyPassed}");
        _holds = true;

        await LookAt(page, ChartListMixes.All);
        var left = AddressOf(page);
        Assert.Equal(($"/Charts?Mixes=All&Filter={OnlyPassed}&FilterFrom=phoenix-2", "1 step"), (left, Written(page)));
        await page.InvokeAsync(() => { _ = page.Instance.Went($"/Charts?Filter={OnlyPassed}"); });
        await LetAllGoAsync(page);
        Rests(page, $"/Charts?Filter={OnlyPassed}", null);

        await page.InvokeAsync(() => page.Instance.Went(left));
        Rests(page, $"/Charts?Mixes=All&Filter={PassedOnAnyOfThem}", null);
        Assert.Equal((1_500, "1 step"), (NumberOnXx(page), Written(page)));
    });

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public Task ASlideTheConnectionCutOffIsLeftAndOneThatWasLetGoStandsWhicheverListComesLast(bool isLetGo, bool newestFirst) => Within(async () =>
    {
        var page = Open("?Mixes=xx&Page=2");
        _holds = true;

        await Slide(page, isResting: true, MixEnum.Prime);
        if (isLetGo) await Slide(page, isResting: false, MixEnum.Prime);
        await page.InvokeAsync(() => { _ = page.Instance.LeaveTheSlide(); });
        await LetAllGoAsync(page, newestFirst);

        Rests(page, isLetGo ? "/Charts?Mixes=prime" : "/Charts?Mixes=xx&Page=2", null);
        var mix = isLetGo ? MixEnum.Prime : MixEnum.XX;
        Assert.Equal((mix, mix, isLetGo ? "1 step" : null), (ReadOn(page), Looked(page), Written(page)));
    });
}
