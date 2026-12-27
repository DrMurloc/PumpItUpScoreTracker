using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Components.Account.Settings;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountDeletingTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int StatementsForThreeMixes = 13;
    private const string EveryPressComesASecondLater = "let passed = 0; Object.defineProperty(Event.prototype, 'timeStamp', { get() { return this.at ??= performance.now() + (passed += 1000); } });";

    private Relay _line = null!;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Sheet => _page.Locator("#account-setting");

    private ILocator Delete => Sheet.Locator(".ac-final [data-for-good]");

    private ILocator Heading => Sheet.Locator(".head h2");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        foreach (var (mix, level) in new[] { (MixEnum.Phoenix, 20), (MixEnum.Phoenix2, 21) })
        {
            await SeedRecordAsync(mix, await fixture.Seed.SeedChartOnAsync(mix, $"Conflict {level}", level, "Single"), false);
            await SeedRecordAsync(mix, await fixture.Seed.SeedChartOnAsync(mix, $"ALiVE {level}", level, "Single"), true);
            await fixture.Seed.SeedRatingsAsync(mix, _player, 17_738);
        }

        var old = await fixture.Seed.SeedXXChartAsync("Hi Bi", 18, "Single");
        await SqlAsync($"INSERT scores.BestAttempt (Id, UserId, ChartId, RecordedDate, LetterGrade, IsBroken, Score, MixId) VALUES (NEWID(), {_player}, {old}, SYSDATETIMEOFFSET(), 'S', 0, 990000, {MixIds.For(MixEnum.XX)})");
        _line = new Relay(new Uri(fixture.BaseUrl));
        _browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = _line.Address.ToString(), ViewportSize = new ViewportSize { Width = 1280, Height = 900 } });
        _browser.SetDefaultTimeout(30_000);
        _page = await _browser.NewPageAsync();
        await SignInAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        await _line.DisposeAsync();
    }

    private async Task SignInAsync()
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
    }

    private async Task SqlAsync(FormattableString sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlInterpolatedAsync(sql);
    }

    private Task SeedRecordAsync(MixEnum mix, Guid chart, bool isBroken) => SqlAsync(
        $"INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, RecordedDate, Score, IsBroken, Source) VALUES (NEWID(), {_player}, {chart}, {MixIds.For(mix)}, SYSDATETIMEOFFSET(), 950000, {isBroken}, {ScoreTracker.Domain.Records.ScoreJournalEntry.OfficialImportSource})");

    private async Task<int> RecordsAsync(MixEnum mix)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Database.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM scores.PhoenixRecord WHERE UserId = {_player} AND MixId = {MixIds.For(mix)}").SingleAsync();
    }

    private ILocator Chip(string mix) => Sheet.Locator(".ac-form .piu-chip").Filter(new LocatorFilterOptions { HasTextRegex = new System.Text.RegularExpressions.Regex($"^{mix}\\d*$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)) }).Locator("input");

    private async Task OpenArmedAsync()
    {
        await _page.GotoAsync("/Account/Data/Delete");
        await Expect(Sheet.Locator(".ac-left > li")).ToHaveCountAsync(3);
        await Sheet.GetByLabel("No, I want to permanently delete data").CheckAsync();
        await Expect(Sheet.Locator(".ac-form:not([inert])")).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-003")]
    [Trait("Verifies", "DELDATA-008")]
    [Trait("Verifies", "DELDATA-009")]
    public async Task OnASlowLineAPressRightAfterAnotherPickNeverTakesWhatTheButtonDidNotName()
    {
        await OpenArmedAsync();
        _line.EachWay = TimeSpan.FromMilliseconds(300);
        await Chip("Phoenix 2").CheckAsync();
        await Expect(Delete).ToHaveTextAsync("Delete my Phoenix 2 scores");

        var said = await _page.EvaluateAsync<string>("""
            () => {
              const button = document.querySelector('.ac-final [data-for-good]'), said = button.textContent.trim();
              [...document.querySelectorAll('.ac-form .piu-chip')].find(chip => /^Phoenix\d*$/.test(chip.textContent.trim())).querySelector('input').click();
              button.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 1, clientX: 600, clientY: 600 }));
              return said;
            }
            """);

        Assert.Equal("Delete my Phoenix 2 scores", said);
        await Expect(Delete).ToHaveTextAsync("Delete my Phoenix, Phoenix 2 scores");
        Assert.Equal(2, await RecordsAsync(MixEnum.Phoenix));

        await Chip("Phoenix").UncheckAsync();
        await Expect(Delete).ToHaveTextAsync("Delete my Phoenix 2 scores");
        await Delete.ClickAsync();
        await Expect(Sheet.Locator(".said")).ToHaveTextAsync("Your data has been deleted");
        await Expect(Sheet.Locator(".ac-arm input")).ToBeFocusedAsync();
        await Expect(Sheet.Locator(".ac-form[inert]")).ToHaveCountAsync(1);
        await Expect(Sheet.Locator(".ac-left > li")).ToHaveCountAsync(2);
        Assert.Equal((2, 0), (await RecordsAsync(MixEnum.Phoenix), await RecordsAsync(MixEnum.Phoenix2)));
    }

    [Fact]
    [Trait("Verifies", "BEST-012")]
    public async Task TheSecondPressOfADoubleClickTakesNothingFromThePageThatHasComeInBetween()
    {
        await _page.GotoAsync("/Account/Data/Delete");
        await Expect(Sheet.GetByText("Remove 2 broken records")).ToBeVisibleAsync();

        await PressAsync(".ac-lede", 1000, 600);
        await PressAsync("[data-for-good]", 1399, 610);
        await Sheet.GetByLabel("No, I want to permanently delete data").CheckAsync();
        await Expect(Sheet.Locator(".ac-form:not([inert])")).ToHaveCountAsync(1);
        Assert.Equal((2, 2), (await RecordsAsync(MixEnum.Phoenix), await RecordsAsync(MixEnum.Phoenix2)));

        await PressAsync(".ac-lede", 5000, 600);
        await PressAsync("[data-for-good]", 5010, 900);
        await Expect(Sheet.Locator(".said")).ToHaveTextAsync("Removed 2 broken records");

        Assert.Equal((1, 1), (await RecordsAsync(MixEnum.Phoenix), await RecordsAsync(MixEnum.Phoenix2)));
        await Expect(Sheet.Locator(".ac-arm input")).ToBeFocusedAsync();

        Task PressAsync(string what, int at, int x) => _page.EvaluateAsync("""
            ([what, at, x]) => {
              const press = Object.defineProperty(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 1, clientX: x, clientY: 300 }), 'timeStamp', { value: at });
              document.querySelector(`.ac-pane ${what}`).dispatchEvent(press);
            }
            """, new object[] { what, at, x });
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    public async Task TheWayBackPressedTwiceOnASlowLineGoesBackOnce()
    {
        await _page.GotoAsync("/Account?open=leave");
        await Expect(Sheet.GetByText("Type NIGHTJAR to confirm")).ToBeVisibleAsync();
        _line.EachWay = TimeSpan.FromMilliseconds(150);

        await _page.Locator(".ac-up").DblClickAsync();

        await Expect(Heading).ToHaveTextAsync("Delete scores and other data");
        await Expect(Sheet.Locator(".ac-left > li")).ToHaveCountAsync(3);
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Account?open=delete");
        await _page.Locator(".ac-up").ClickAsync();
        await Expect(Heading).ToHaveTextAsync("Your data");
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 900)]
    [Trait("Verifies", "DELDATA-011")]
    [Trait("Verifies", "DELDATA-012")]
    [Trait("Verifies", "DELDATA-013")]
    public async Task ACreatorHandsOverLeavesAndReadsOnTheSignInPageWhenAndHowToStopIt(int width, int height)
    {
        await _page.AddInitScriptAsync(EveryPressComesASecondLater);
        await _page.SetViewportSizeAsync(width, height);
        var marisol = await fixture.Seed.SeedUserAsync("Marisol", false);
        await fixture.Seed.SeedPrivateCommunityAsync("Step Club", [_player, marisol]);
        await fixture.Seed.SeedPrivateCommunityAsync("Bracket Night", [_player]);
        await _page.GotoAsync("/Account?open=leave");
        await Expect(Sheet.Locator(".ac-seats > li")).ToHaveCountAsync(2);

        await Sheet.Locator(".ac-seat select").SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Sheet.GetByText("Make Creator").ClickAsync();
        await Expect(Sheet.Locator(".said")).ToHaveTextAsync("Marisol runs Step Club now");
        await Expect(Sheet.Locator(".ac-seat button").First).ToBeFocusedAsync();
        await Sheet.Locator(".ac-seat [data-ask]").ClickAsync();
        await Sheet.Locator(".ac-seat [data-yes]").ClickAsync();
        await Expect(Sheet.Locator(".ac-week > li")).ToHaveCountAsync(3);
        await Expect(Sheet.Locator(".said")).ToHaveTextAsync("Community deleted");
        await Expect(Sheet.Locator(".ac-pane")).ToBeFocusedAsync();

        await Sheet.GetByLabel("Type NIGHTJAR to confirm").FillAsync("nightjar");
        await Sheet.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Delete my account" }).ClickAsync();

        await Expect(_page).ToHaveURLAsync($"{_line.Address}Login");
        var line = _page.Locator(".signin .leaving");
        await Expect(line).ToContainTextAsync($"Your account is deleted on {await LastDayAsync()}");
        await Expect(line).ToContainTextAsync("You’re signed out and hidden. Sign in before then to cancel.");
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));

        await _page.ReloadAsync();
        await Expect(_page.Locator(".signin h2")).ToBeVisibleAsync();
        await Expect(line).ToHaveCountAsync(0);

        await SignInAsync();
        await _page.GotoAsync("/Account?open=leave");
        await Expect(Sheet.Locator("figcaption b")).ToHaveTextAsync("The week you’re in");
        await Expect(_page.Locator(".ac-page .piu-notice")).ToHaveCountAsync(1);
        await Expect(Sheet.GetByText("Cancel deletion")).ToBeVisibleAsync();

        async Task<string> LastDayAsync()
        {
            await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
            var day = await database.Database.SqlQuery<DateTimeOffset>($"SELECT PurgeAfter AS Value FROM scores.AccountDeletionRequest WHERE UserId = {_player}").SingleAsync();
            return DateOnly.FromDateTime(day.LocalDateTime).ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        }
    }

    [Theory]
    [Trait("Verifies", "DELDATA-013")]
    [InlineData("/Logout")]
    [InlineData("/Logout/Leaving")]
    [InlineData("/Logout?AccountDeletedOn=2030-01-01")]
    public async Task WhoDidNotAskToBeDeletedReadsNothingOfItWhateverTheAddressSays(string wayOut)
    {
        await _page.GotoAsync(wayOut);
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Login");
        await _page.GotoAsync("/Login?AccountDeletedOn=2030-01-01&lastDay=2030-01-01");

        await Expect(_page.Locator(".signin h2")).ToBeVisibleAsync();
        await Expect(_page.Locator(".leaving")).ToHaveCountAsync(0);
        await Expect(_page.Locator("main")).Not.ToContainTextAsync("2030");
        var answer = await _page.APIRequest.GetAsync("/Login");
        Assert.DoesNotContain(answer.HeadersArray, header => header.Value.Contains("TempData", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task TheFiguresOfThreeMixesTakeThirteenStatementsAndCountingAgainSeven()
    {
        using var visit = fixture.Site.CreateScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null));
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        await SqlAsync($"UPDATE scores.PlayerStats SET ClearCount = 21 WHERE UserId = {_player}");
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }) await mediator.Send(new ScoreTracker.Catalog.Contracts.Queries.GetChartsQuery(mix, IncludeGhosts: true));
        KeptScores kept = null!;

        var first = await fixture.Statements.During(async () => kept = await KeptScores.ReadAsync(_player, mediator));
        var again = await fixture.Statements.During(async () => kept = await kept.CountAgainAsync(_player, mediator));

        Assert.Equal(new[] { MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2 }, kept.Mixes.Select(mix => mix.Mix).Order());
        Assert.True((first.Count, again.Count) == (StatementsForThreeMixes, 7), $"{first.Count} and {again.Count} statements:{Environment.NewLine}{string.Join(Environment.NewLine, first)}");
    }
}
