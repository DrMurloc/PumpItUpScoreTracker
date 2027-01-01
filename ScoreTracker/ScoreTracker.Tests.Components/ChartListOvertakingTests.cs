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

    private static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(30);
    private static readonly ChartSearchResult Bee = A("Bee"), Moonlight = A("Moonlight");

    private readonly List<(GetChartListQuery Asked, TaskCompletionSource<ChartListPage> Answer)> _held = [];
    private readonly List<string> _sent = [];
    private readonly HashSet<Guid> _toDo = [];
    private readonly HashSet<Guid> _passed = [];
    private bool _holds;
    private int _asked;

    public ChartListOvertakingTests()
    {
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<ChartListPage> query, CancellationToken _) => AnswerAsync((GetChartListQuery)query));
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new PlayersCharts(_toDo.ToHashSet(), new HashSet<Guid>(), _passed.ToHashSet(), new HashSet<Guid>(), _passed.ToHashSet()));
        Mediator.Setup(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) => _toDo.Add(((SaveChartToListCommand)command).ChartId)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<RemoveChartFromListCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) => _toDo.Remove(((RemoveChartFromListCommand)command).ChartId)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest<ScoreSaveResult> command, CancellationToken _) => _passed.Add(((UpdatePhoenixBestAttemptCommand)command).ChartId)).ReturnsAsync(new ScoreSaveResult());
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Services.AddMemoryCache();
        Services.AddLogging();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        ComponentFactories.AddStub<ChartDetailsDialog>(given => $"<div data-details data-to-do=\"{given.Get(d => d.IsToDo)}\" data-place=\"{given.Get(d => d.OfficialPlace)}\">{given.Get(d => d.Chart).Song.Name}</div>");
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

    private static ChartListPage PageOf(GetChartListQuery asked) => new([Bee, Moonlight], 48, asked.Page ?? 1)
    {
        Filter = asked.Filter ?? "", WrittenFilter = asked.Filter ?? "", Ids = [Bee.Chart.Id, Moonlight.Chart.Id],
        QuickFilters = [new ChartListQuickFilter(QuickFilterKind.Passed, asked.Filter == OnlyPassed ? "" : OnlyPassed, asked.Filter == OnlyPassed, 1, [])]
    };

    private IRenderedComponent<LiveChartList> Open()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts");
        return RenderComponent<LiveChartList>(p => p.Add(live => live.Opens, Guid.NewGuid()));
    }

    private static Task Within(Func<Task> all) => Task.Run(all).WaitAsync(LongerThanItEverTakes);

    private static async Task Type(IRenderedComponent<LiveChartList> page, string words) => await page.InvokeAsync(() => { _ = page.FindComponent<SearchLine>().Instance.ValueChanged.InvokeAsync(words); });

    private static async Task Press(IRenderedComponent<LiveChartList> page) => await page.Find(".piu-quick input").ChangeAsync(new ChangeEventArgs { Value = true });

    private static async Task TurnToDo(IRenderedComponent<LiveChartList> page) => await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnToDo.InvokeAsync(Bee.Chart); });

    private static async Task Save(IRenderedComponent<LiveChartList> page)
    {
        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnRecord.InvokeAsync(Bee.Chart));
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
}
