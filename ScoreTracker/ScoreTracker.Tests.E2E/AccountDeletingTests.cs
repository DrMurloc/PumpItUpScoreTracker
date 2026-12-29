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

    private Relay _line = null!;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Sheet => _page.Locator("#account-setting");

    private ILocator Delete => Sheet.Locator(".ac-final [data-for-good]");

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
        _browser = await fixture.NewBrowserContextAsync(new BrowserNewContextOptions { BaseURL = _line.Address.ToString(), ViewportSize = new ViewportSize { Width = 1280, Height = 900 } });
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
