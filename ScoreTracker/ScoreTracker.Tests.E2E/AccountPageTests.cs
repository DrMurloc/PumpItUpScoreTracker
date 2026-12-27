using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Components.Account.Settings;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountPageTests : IAsyncLifetime
{
    private const int StatementsForTheList = 11;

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
    [InlineData(1280, 900)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheGreyListIsAsTallAsTheListThatComes(int width, int height)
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
        Assert.InRange(grey, real - 2, real + 2);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task TheListTakesElevenStatementsHoweverManyToolsReadThePlayer()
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
}
