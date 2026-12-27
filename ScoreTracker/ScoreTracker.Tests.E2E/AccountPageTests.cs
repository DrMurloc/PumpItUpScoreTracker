using System.Text;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Services.Localization;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountPageTests : IAsyncLifetime
{
    private const int StatementsForTheList = 13;

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    public AccountPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    private ILocator Sheet => _page.Locator("#account-setting");

    private ILocator OpenRow => _page.Locator(".ac-list [data-open]");

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await _fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await _fixture.Seed.SeedUserAsync("NIGHTJAR");
        _browser = await _fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private Task Fold() => _page.SetViewportSizeAsync(411, 960);

    private Task Unfold() => _page.SetViewportSizeAsync(750, 740);

    private async Task OpenAsync(string address = "/Account")
    {
        await _page.GotoAsync(address);
        await Expect(_page.Locator("[data-row=theme] .note")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await _page.EvaluateAsync("() => { window.isTheSamePage = true; }");
    }

    private Task PressAsync(string row) => _page.Locator($"[data-row={row}] .title").ClickAsync();

    private Task IsSheet(bool isOne = true) => Expect(_page.Locator("#account-setting:modal")).ToHaveCountAsync(isOne ? 1 : 0);

    private Task IsAt(string address) => Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + address);

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task OnANarrowPageASettingIsASheetWithItsAddressAndBackClosesIt()
    {
        await Fold();
        await _page.GotoAsync("/About");
        await OpenAsync();
        await Expect(Sheet).ToBeHiddenAsync();

        await PressAsync("theme");
        await IsSheet();
        await IsAt("/Account?open=theme");
        await _page.GoBackAsync();

        await IsSheet(false);
        await IsAt("/Account");
        await Expect(_page.Locator("[data-row=theme] .title")).ToBeFocusedAsync();
        await PressAsync("language");
        await IsAt("/Account?open=language");
        await Sheet.GetByLabel("Close").ClickAsync();
        await IsSheet(false);
        await IsAt("/Account");
        await Expect(OpenRow).ToHaveCountAsync(0);
        Assert.True(await _page.EvaluateAsync<bool>("() => window.isTheSamePage === true"));

        await _page.GoBackAsync();
        await IsAt("/About");
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task APhoneUnfoldedAndFoldedWithASettingOpenKeepsItAndEverythingInIt()
    {
        await Fold();
        await _page.GotoAsync("/About");
        await OpenAsync();
        await PressAsync("api");
        await IsSheet();
        await _page.EvaluateAsync("() => { document.querySelector('.ac-pane').isTheSameOne = true; }");

        await Unfold();
        await IsSheet(false);
        await Expect(Sheet).ToBeVisibleAsync();
        await Expect(OpenRow).ToHaveAttributeAsync("data-row", "api");
        await IsAt("/Account?open=api");
        var (list, setting) = (await _page.Locator(".ac-list").BoundingBoxAsync(), await Sheet.BoundingBoxAsync());
        Assert.True(list!.X + list.Width < setting!.X, "the setting stands beside the list");

        await Fold();
        await IsSheet();
        await IsAt("/Account?open=api");
        Assert.True(await _page.EvaluateAsync<bool>("() => document.querySelector('.ac-pane').isTheSameOne === true"));

        await Unfold();
        await IsSheet(false);
        await _page.GoBackAsync();
        await IsAt("/About");
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task OnAWidePageTheFirstSettingStandsBesideTheListAndFoldsAwayWhenNobodyAskedForIt()
    {
        await Unfold();
        await OpenAsync("/Account?open=nonsense");
        await Expect(OpenRow).ToHaveAttributeAsync("data-row", "name");

        await Fold();
        await Expect(OpenRow).ToHaveCountAsync(0);
        await Expect(Sheet).ToBeHiddenAsync();

        await Unfold();
        await Expect(OpenRow).ToHaveAttributeAsync("data-row", "name");
        await PressAsync("language");
        await IsAt("/Account?open=language");
        Assert.True(await _page.EvaluateAsync<bool>("() => window.isTheSamePage === true"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    public async Task AnAddressOpensItsSheetAndTheListLiesUnderIt()
    {
        await Fold();
        await _page.GotoAsync("/About");
        await OpenAsync("/Account?open=API");
        await IsSheet();
        await IsAt("/Account?open=api");

        await _page.GoBackAsync();

        await IsSheet(false);
        await IsAt("/Account");
        await _page.GoBackAsync();
        await IsAt("/About");
    }

    [Fact]
    [Trait("Verifies", "THEME-003")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task SiteColorsDressThePageAtOnceAndUndoGoesBackToBeforeTheFirstPick()
    {
        await OpenAsync("/Account?open=theme");
        var before = await Worn();

        await Colors("XX").ClickAsync();
        await Expect(_page.Locator("body")).ToHaveClassAsync("theme-xx");
        await Colors("Rise").ClickAsync();
        await _page.Locator("[data-undo]").FocusAsync();
        await Expect(_page.Locator("body")).ToHaveClassAsync("theme-rise");
        Assert.NotEqual(before, await Worn());
        await Expect(_page.Locator("[data-row=theme] .note")).ToHaveTextAsync("Always Rise");

        await _page.Locator("[data-undo]").ClickAsync();
        await Expect(_page.Locator(".ac-pane .said")).ToHaveTextAsync("Put back");
        Assert.Equal(before, await Worn());
        await Expect(_page.Locator(".ac-sites input:checked")).ToBeFocusedAsync();

        await Colors("XX").ClickAsync();
        await Expect(_page.Locator(".ac-pane .said")).ToContainTextAsync("Saved");
        var dressed = await Worn();
        await OpenAsync();
        Assert.Equal(dressed, await Worn());

        ILocator Colors(string mix) => _page.Locator($".ac-sites .pick:has([value={mix}])");

        Task<string> Worn() => _page.EvaluateAsync<string>("""
            () => [document.body, document.querySelector('.sh-bar'), document.querySelector('.sh-slots'), document.querySelector('.ac-page')]
                .map(part => ['--mix-bg', '--mix-ink', '--mix-primary'].map(color => getComputedStyle(part).getPropertyValue(color).trim()).join()).join(' | ')
                + document.body.className + getComputedStyle(document.body).backgroundColor
            """);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task ThePageComesBackInTheLanguagePickedAndItsLinesEndBetweenWords()
    {
        await Fold();
        await OpenAsync("/Account?open=language");
        await IsSheet();

        await Sheet.Locator("select").SelectOptionAsync(new SelectOptionValue { Label = "日本語" });

        await Expect(_page.Locator("html")).ToHaveAttributeAsync("lang", "ja");
        await IsSheet();
        await IsAt("/Account?open=language");
        await Expect(Sheet.Locator(".head h2")).ToHaveTextAsync("言語");
        await Expect(_page.Locator("[data-row=language] .note")).ToHaveTextAsync("日本語");
        Assert.Equal("auto-phrase strict normal auto", await _page.EvaluateAsync<string>("""
            () => ['.ac-pane', 'body'].map(part => getComputedStyle(document.querySelector(part))).map(style => `${style.wordBreak} ${style.lineBreak}`).join(' ')
            """));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-019")]
    [InlineData(1280, 900, 0)]
    [InlineData(750, 740, 10.8)]
    [InlineData(390, 844, 0)]
    public async Task TheGreyListIsAsTallAsTheListThatComesOrALineShorterWhereAWiderFontWraps(int width, int height, double line)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.AddInitScriptAsync("""
            new MutationObserver(() => {
                const list = document.querySelector('.ac-list'), rows = list?.querySelectorAll('.piu-listrow').length;
                if (rows === 12 && list.querySelector('.piu-listrow[aria-hidden]')) window.greyHeight = list.getBoundingClientRect().height;
            }).observe(document, { subtree: true, childList: true });
            """);

        await OpenAsync();

        var (grey, real) = (await _page.EvaluateAsync<double>("() => window.greyHeight"), (double)(await _page.Locator(".ac-list").BoundingBoxAsync())!.Height);
        Assert.InRange(grey, real - line - 2, real + 2);
    }

    private async Task ImportAsync(string card, params (Guid Chart, int Score)[] plays)
    {
        using var visit = _fixture.Site.CreateScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null));
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        var import = await mediator.Send(new BeginScoreSessionCommand(_player, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource, card));
        foreach (var (chart, score) in plays)
            await mediator.Send(new UpdatePhoenixBestAttemptCommand(chart, false, score, null, true, ScoreJournalEntry.OfficialImportSource, MixEnum.Phoenix2, import, DeferAnnouncement: true));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-025")]
    [Trait("Verifies", "UNDO-008")]
    public async Task ASettingBehindAnotherOpensInItsSheetAndTheFocusGoesAlong()
    {
        var (first, second) = (await _fixture.Seed.SeedPhoenix2ChartAsync("ALiVE", 21, "Double"), await _fixture.Seed.SeedPhoenix2ChartAsync("Hi Bi", 22, "Double"));
        await ImportAsync("OLDEST", (first, 910_000));
        for (var day = 0; day < 6; day++) await ImportAsync($"DAY {day}");
        await ImportAsync("NEWEST", (first, 950_000), (second, 930_000));
        await Fold();
        await OpenAsync();
        await PressAsync("data");
        await Expect(Sheet.Locator(".head h2")).ToHaveTextAsync("Your data");

        await Sheet.GetByText("All 8 of them").ClickAsync();
        await IsSheet();
        await IsAt("/Account?open=undo");
        await Expect(Sheet.Locator(".head h2")).ToBeFocusedAsync();
        await Expect(Sheet.Locator(".head h2")).ToHaveTextAsync("Undo an import");

        await Button("Show 2 more").PressAsync("Enter");
        await Expect(Button("PIUGAME, DAY 0")).ToBeFocusedAsync();
        await Button("PIUGAME, OLDEST").PressAsync("Enter");
        await Expect(Sheet.Locator(".ac-ask h3")).ToBeFocusedAsync();
        await Expect(Sheet.Locator(".ac-tallies")).ToContainTextAsync("1 stays, beaten since");
        await Expect(Sheet.Locator(".ac-lede")).ToBeInViewportAsync();

        await Sheet.GetByText("Undo this import").ClickAsync();
        await Expect(Sheet.Locator(".said")).ToHaveTextAsync("Import undone");
        await Expect(Sheet.Locator(".head h2")).ToBeFocusedAsync();

        await Sheet.GetByLabel("Back").ClickAsync();
        await Expect(Sheet.Locator(".head h2")).ToHaveTextAsync("Your data");
        await Expect(Sheet.Locator(".head h2")).ToBeFocusedAsync();
        await IsAt("/Account?open=data");
        await Sheet.Locator(".ac-newest").GetByText("Undo", new LocatorGetByTextOptions { Exact = true }).First.ClickAsync();
        await Expect(Sheet.Locator(".ac-tallies")).ToContainTextAsync("2 go away");
        await Sheet.GetByLabel("Close").ClickAsync();

        await IsSheet(false);
        await IsAt("/Account");
        await Expect(_page.Locator("[data-row=data] .title")).ToBeFocusedAsync();

        ILocator Button(string name) => Sheet.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name });
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    [Trait("Verifies", "UNDO-014")]
    public async Task AnImportUndoneInOneTabCannotBeUndoneInTheOther()
    {
        var chart = await _fixture.Seed.SeedPhoenix2ChartAsync("ALiVE", 21, "Double");
        await ImportAsync("OLDEST", (chart, 910_000));
        await ImportAsync("NEWEST", (chart, 950_000));
        var other = await _browser.NewPageAsync();
        foreach (var tab in new[] { _page, other })
        {
            await tab.GotoAsync("/Account/Data/Undo");
            await tab.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "PIUGAME, NEWEST" }).ClickAsync();
            await Expect(tab.Locator(".ac-after li")).ToContainTextAsync("910,000");
        }

        await _page.GetByText("Undo this import").ClickAsync();
        await Expect(_page.Locator(".ac-none")).ToHaveTextAsync("1 chart went back to what you had, and 0 went away.");
        await other.GetByText("Undo this import").ClickAsync();

        await Expect(other.Locator(".ac-none")).ToHaveTextAsync("That session can’t be undone. It’s gone from the list, so it was probably undone somewhere else.");
        await Expect(other.Locator(".said")).ToHaveTextAsync("Nothing changed");
        await Expect(other.Locator(".ac-every .piu-listrow")).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task TheListTakesThirteenStatementsHoweverManyToolsReadThePlayer()
    {
        await _fixture.Seed.SeedToolsReadingEverybodyAsync(_player, "Arrow Count", "Chart Digger", "Combo Coach", "Set Planner");
        using var visit = _fixture.Site.CreateScope();
        var me = new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null);
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(me);
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        await AccountAnswers.ReadAsync(me, MixEnum.Phoenix2, mediator);
        AccountAnswers answers = null!;

        var statements = await _fixture.Statements.During(async () => answers = await AccountAnswers.ReadAsync(me, MixEnum.Phoenix2, mediator));

        Assert.Equal(new[] { "Arrow Count", "Chart Digger", "Combo Coach", "Set Planner" }, answers.Tools.Select(tool => tool.Name));
        Assert.True(statements.Count == StatementsForTheList, $"{statements.Count} statements:{Environment.NewLine}{string.Join(Environment.NewLine, statements)}");
    }

    private async Task<IReadOnlyList<Guid>> PeersAsync(string named, int players, int charts, int myScore = 982_276)
    {
        var peers = await _fixture.Seed.SeedUsersAsync(Enumerable.Range(0, players).Select(at => $"{named}{at}"));
        foreach (var peer in peers) await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, peer, 17_000);
        for (var at = 0; at < charts; at++)
        {
            var chart = await _fixture.Seed.SeedPhoenix2ChartAsync($"{named} song {at}", 20, "Single");
            await _fixture.Seed.SeedPhoenix2ScoresAsync(peers.Select((peer, n) => (peer, chart, 987_654 - 1_111 * n * (at % 5 + 1), n % 7 == 6)).Append((_player, chart, myScore - at, false)));
        }

        return peers;
    }

    private async Task AsMeAsync(Func<IMediator, Task> visit)
    {
        using var scope = _fixture.Site.CreateScope();
        scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null));
        await visit(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private async Task<T> SendAsync<T>(MediatR.IRequest<T> query)
    {
        T answer = default!;
        await AsMeAsync(async mediator => answer = await mediator.Send(query));
        return answer;
    }

    private Task SendAsync(MediatR.IRequest command) => AsMeAsync(mediator => mediator.Send(command));

    private async Task<int> StatementsAsync(params object[] asked)
    {
        IReadOnlyList<string> statements = [];
        await AsMeAsync(async mediator => statements = await _fixture.Statements.During(async () =>
        {
            foreach (var query in asked) await mediator.Send(query);
        }));
        return statements.Count;
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "PEERS-022")]
    [InlineData(5, 50, true, 14, 3, 11, 4)]
    [InlineData(40, 70, true, 14, 3, 11, 4)]
    [InlineData(5, 50, false, 15, 3, 7, 1)]
    [InlineData(40, 70, false, 15, 3, 7, 1)]
    public async Task YourPeersAndScoreColorsTakeAFewStatementsHoweverManyPeersAndCharts(int players, int charts, bool isEverybodyTicked, int peersAtFirst, int peersAgain, int colorsAtFirst, int colorsAgain)
    {
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_000);
        var peers = await PeersAsync("Peer", players, charts);
        await _fixture.Seed.SeedRivalAsync(_player, peers[0]);
        await _fixture.Seed.SeedWorldAsync(peers.Append(_player).Concat(await _fixture.Seed.SeedUsersAsync(new[] { "Far away" })));
        var world = (await SendAsync(new GetMyCommunitiesQuery())).Single().CommunityId;
        var ticked = isEverybodyTicked ? new PeerSourceSelection(true, true, true, new HashSet<Guid> { world }) : PeerSourceSelection.Default;
        await SendAsync(new SaveUserUiSettingCommand(PeerSourceSelection.SettingKey, ticked.Serialize()));
        var (everyChart, mine, fifty) = (new GetChartsQuery(MixEnum.Phoenix2), new GetPhoenixRecordsQuery(_player, MixEnum.Phoenix2), new GetTop50ForPlayerQuery(_player, null, 50, MixEnum.Phoenix2));
        var scores = (await SendAsync(fifty)).Select(best => new ScoreOnChart(best.ChartId, (int)best.Score!.Value)).ToArray();
        Assert.Equal(50, scores.Length);
        var yourPeers = new object[] { fifty, new GetMyPeersInCountsQuery(MixEnum.Phoenix2, scores, ticked) };
        var scoreColors = new object[] { everyChart, mine, new GetPeerStandingsQuery(MixEnum.Phoenix2, scores.Select(score => score.ChartId).ToArray()) };

        Assert.Equal((peersAtFirst, peersAgain, colorsAtFirst, colorsAgain),
            (await AtFirstAsync(yourPeers), await StatementsAsync(yourPeers), await AtFirstAsync(scoreColors), await StatementsAsync(scoreColors)));

        async Task<int> AtFirstAsync(object[] asked)
        {
            await _fixture.Seed.SeedUserAsync("Anybody");
            await StatementsAsync(everyChart, mine);
            return await StatementsAsync(asked);
        }
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public async Task NoNameNoIdAndNoScoreOfAPeerIsSentToTheBrowser()
    {
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_000);
        var peers = await PeersAsync("Secretive", players: 6, charts: 5);
        await _fixture.Seed.SeedRivalAsync(_player, peers[1]);
        await _fixture.Seed.SeedCommunityOfAsync("NorCal Pump", peers.Take(3).Append(_player));
        var received = new MemoryStream();
        _page.WebSocket += (_, socket) => socket.FrameReceived += (_, frame) =>
        {
            lock (received) received.Write(frame.Binary ?? Encoding.UTF8.GetBytes(frame.Text ?? ""));
        };
        await OpenAsync("/Account?open=peers");
        foreach (var source in new[] { "Rivals", "NorCal Pump" }) await _page.Locator(".ac-sources .piu-check", new PageLocatorOptions { HasText = source }).ClickAsync();
        await Expect(_page.Locator(".ac-strip [data-of=rival]")).ToHaveCountAsync(1);
        await Expect(_page.Locator(".ac-strip [data-of=community]")).Not.ToHaveCountAsync(0);
        await PressAsync("colors");
        await Expect(_page.Locator(".ac-scores > li")).ToHaveCountAsync(5);

        var sent = await _page.ContentAsync();
        lock (received) sent += Encoding.UTF8.GetString(received.ToArray());
        Assert.Contains("982,276", sent);
        Assert.DoesNotContain("987,654", sent);
        Assert.DoesNotContain("987654", sent);
        Assert.All(peers.Select((_, at) => $"Secretive{at}"), name => Assert.DoesNotContain(name, sent));
        Assert.All(peers, peer => Assert.DoesNotContain($"{peer}", sent, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    [Trait("Verifies", "PEERS-005")]
    [Trait("Verifies", "PEERS-016")]
    [Trait("Verifies", "PEERS-022")]
    public async Task OnASlowLineTwoQuickTicksBothCountAndABoxShowsItsLimitOnceItIsLeft()
    {
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_000);
        var peers = await PeersAsync("Peer", players: 6, charts: 5);
        await _fixture.Seed.SeedRivalAsync(_player, (await _fixture.Seed.SeedUsersAsync(new[] { "Far away" }))[0]);
        await _fixture.Seed.SeedCommunityOfAsync("NorCal Pump", peers.Take(3).Append(_player));
        await using var line = new Relay(new Uri(_fixture.BaseUrl)) { EachWay = TimeSpan.FromMilliseconds(100) };
        await _page.SetViewportSizeAsync(750, 740);
        await OpenAsync($"{line.Address}Account?open=peers");
        var tally = _page.Locator(".ac-tally b").First;
        await Expect(tally).ToHaveTextAsync("6");

        await _page.EvaluateAsync("() => { for (const at of [0, 1]) document.querySelectorAll('.ac-sources input')[at].click(); }");

        await Expect(tally).ToHaveTextAsync("1");
        await Expect(_page.Locator(".ac-beat")).ToHaveTextAsync("None of your peers have passed this yet.");
        await Expect(_page.Locator("[data-row=peers] .note")).ToHaveTextAsync("Rivals");
        await PressAsync("colors");
        await Expect(_page.Locator(".ac-scores > li")).ToHaveCountAsync(5);
        await Expect(_page.Locator(".ac-scores .place")).ToHaveCountAsync(0);

        var (places, row) = (_page.GetByRole(AriaRole.Spinbutton, new PageGetByRoleOptions { Name = "places" }), _page.Locator("[data-row=colors] .note"));
        await TypeAsync("600");
        await Expect(_page.Locator(".ac-pane figcaption .said")).ToContainTextAsync("Saved");
        await TypeAsync("700");
        await TypeAsync("");

        await _page.Locator(".piu-setting .piu-check").ScrollIntoViewIfNeededAsync();
        await Expect(_page.Locator(".ac-scores > li").First).ToBeInViewportAsync();
        await OpenAsync($"{line.Address}Account?open=colors");
        await Expect(places).ToHaveValueAsync("50");
        await Expect(_page.Locator("[data-row=peers] .note")).ToHaveTextAsync("Rivals");

        async Task TypeAsync(string typed)
        {
            await places.FillAsync(typed);
            await places.BlurAsync();
            await Expect(places).ToHaveValueAsync("50");
            await Expect(row).ToHaveTextAsync("Judgement spectrum, top 50 glow");
        }
    }

    [Theory]
    [Trait("Verifies", "PEERS-020")]
    [InlineData(360, "en-US")]
    [InlineData(360, "ko-KR")]
    [InlineData(390, "en-ZW")]
    public async Task OnAPhoneTheWordsBesideAPerfectScoreStayInTheWindow(int width, string language)
    {
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_000);
        var peers = await PeersAsync("Peer", players: 24, charts: 4);
        var perfect = await _fixture.Seed.SeedPhoenix2ChartAsync("Everybody's best", 20, "Single");
        await _fixture.Seed.SeedPhoenix2ScoresAsync(peers.Append(_player).Select(player => (player, perfect, 1_000_000, false)));
        await SendAsync(new SaveUserUiSettingCommand(UserSettingRequestCultureProvider.SettingKey, language));
        await _page.SetViewportSizeAsync(width, 800);

        await OpenAsync("/Account?open=colors");

        var places = _page.Locator(".ac-pane .ac-scores .place");
        await Expect(places).ToHaveCountAsync(5, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(places.Filter(new LocatorFilterOptions { HasText = "24" }).First).ToBeVisibleAsync();
        await Expect(_page.Locator("html")).ToHaveAttributeAsync("lang", language[..2]);
        Assert.InRange(await _page.EvaluateAsync<double>("""
            () => {
                const list = document.querySelector('.ac-pane .ac-scores'), words = document.createRange();
                return Math.max(...[...list.querySelectorAll('.place')].map(place => {
                    words.selectNodeContents(place);
                    return words.getBoundingClientRect().right - list.getBoundingClientRect().right;
                }));
            }
            """), double.MinValue, 0.5);
    }
}
