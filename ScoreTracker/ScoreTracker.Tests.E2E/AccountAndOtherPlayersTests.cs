using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountAndOtherPlayersTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Pane => _page.Locator(".ac-pane");

    private ILocator Username => Pane.GetByLabel("Username");

    private ILocator Row(string name) => _page.Locator($"[data-row={name}]");

    private Task TheBoardReads(string rows) => Expect(Pane.Locator(".piu-board > :is(.row, .says):visible")).ToHaveTextAsync(rows.Split('|').Select(row => new Regex(
        string.Join("\\s*", row.Split(' ').Select(Regex.Escape)), RegexOptions.None, TimeSpan.FromSeconds(1))).ToArray());

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        var figure = 18_000;
        foreach (var name in new[] { "stepmode", "Tomas", "NIGHTJAR", "KESTREL9", "Marta" })
            await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, name == "NIGHTJAR" ? _player : await fixture.Seed.SeedUserAsync(name), figure -= 100);
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await SignInAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInAsync()
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
    }

    private async Task OpenAsync(string address)
    {
        await _page.GotoAsync(address);
        await Expect(_page.Locator("[data-row=theme] .note")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
    }

    private async Task<(string Name, bool IsPublic)> StoredAsync()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        var stored = await context.User.Where(user => user.Id == _player).Select(user => new { user.Name, user.IsPublic }).SingleAsync();
        return (stored.Name, stored.IsPublic);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-003")]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task ANameStandsOnTheBoardAsItIsTypedAndInTheAppBarOnceTheBoxIsLeft()
    {
        await OpenAsync("/Account");
        await TheBoardReads("1 stepmode|2 Tomas|3 NIGHTJAR|4 KESTREL9|5 Marta");

        await Username.FillAsync("");
        await Username.PressSequentiallyAsync("StepQueen");
        await TheBoardReads("1 stepmode|2 Tomas|3 StepQueen|4 KESTREL9|5 Marta");
        Assert.Equal("NIGHTJAR", (await StoredAsync()).Name);
        await Expect(_page.Locator("[data-panel=face]")).ToHaveAttributeAsync("aria-label", "NIGHTJAR");

        await Username.PressAsync("Tab");

        await Expect(Pane.Locator(".said")).ToContainTextAsync("Saved");
        await Expect(Row("name").Locator(".note")).ToHaveTextAsync("StepQueen");
        await Expect(_page.Locator("[data-panel=face]")).ToHaveAttributeAsync("aria-label", "StepQueen");
        await Expect(_page.Locator("[data-panel=own] [data-own]")).ToContainTextAsync("StepQueen");
        Assert.Equal("StepQueen", (await StoredAsync()).Name);

        await Pane.Locator("[data-undo]").ClickAsync();
        await Expect(Pane.Locator(".said")).ToHaveTextAsync("Put back");
        await Expect(Username).ToHaveValueAsync("NIGHTJAR");
        await Expect(Pane.Locator(".ac-avatar .piu-btn")).ToBeFocusedAsync();

        await Username.FillAsync("StepQueen");
        await Row("visibility").Locator(".title").ClickAsync();
        await Expect(_page.Locator("[data-panel=face]")).ToHaveAttributeAsync("aria-label", "StepQueen");
        await _page.GotoAsync("/About");
        await Expect(_page.Locator("[data-panel=face]")).ToHaveAttributeAsync("aria-label", "StepQueen");
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-003")]
    public async Task AnEmptiedBoxShowsTheOldNameAgain()
    {
        await OpenAsync("/Account?open=name");

        await Username.FillAsync("");
        await Username.PressAsync("Tab");

        await Expect(_page.Locator(".piu-toast")).ToContainTextAsync("Enter a username");
        await Expect(Username).ToHaveValueAsync("NIGHTJAR");
        Assert.Equal("NIGHTJAR", (await StoredAsync()).Name);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-008")]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task OnAPhoneYouWatchYourRowLeaveBeforeYouGoPrivate()
    {
        await _page.SetViewportSizeAsync(411, 860);
        await OpenAsync("/Account?open=visibility");
        await TheBoardReads("2 Tomas|3 NIGHTJAR|4 KESTREL9");

        await Pane.Locator(".piu-card-choice").Filter(new LocatorFilterOptions { HasText = "Private" }).ClickAsync();

        await TheBoardReads("2 Tomas|You aren’t here for them|3 KESTREL9");
        var makePrivate = Pane.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Make Private" });
        await Expect(makePrivate).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        Assert.True((await StoredAsync()).IsPublic);

        await makePrivate.ClickAsync();

        await Expect(Pane.Locator(".said")).ToHaveTextAsync("Account made Private");
        await Expect(Pane.Locator(".ac-cards input:checked")).ToBeFocusedAsync();
        await TheBoardReads("2 Tomas|You aren’t here for them|3 KESTREL9");
        Assert.False((await StoredAsync()).IsPublic);
        await Pane.Locator(".ac-eyes label").Filter(new LocatorFilterOptions { HasText = "You" }).ClickAsync();
        await TheBoardReads("2 Tomas|3 NIGHTJAR|4 KESTREL9");
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-009")]
    [Trait("Verifies", "ACCOUNT-020")]
    public async Task APrivatePlayerGoesPublicFromCommunityToolsAndTheToolsReadThem()
    {
        await fixture.Seed.SetPublicAsync(_player, false);
        await fixture.Seed.SeedToolsReadingEverybodyAsync(await fixture.Seed.SeedUserAsync("SomebodyElse"), "Arrow Count", "Chart Digger");
        await SignInAsync();
        await OpenAsync("/Account?open=tools");
        await Expect(Pane.Locator(".view")).ToHaveTextAsync("No tool can read your scores.");

        await Pane.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Go public" }).ClickAsync();

        await Expect(_page).ToHaveURLAsync(fixture.BaseUrl + "/Account?open=visibility");
        await Expect(Row("visibility").Locator(".title")).ToBeFocusedAsync();
        await Expect(Pane.Locator(".ac-ask h3")).ToHaveTextAsync("Going public");
        await Expect(Row("visibility").Locator(".note")).ToHaveTextAsync("Private");

        await Pane.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Make Public" }).ClickAsync();

        await Expect(Row("visibility").Locator(".note")).ToHaveTextAsync("Public, so everyone");
        await Expect(Row("tools").Locator(".note")).ToHaveTextAsync("2 tools reading now");
        await Row("tools").Locator(".title").ClickAsync();
        await Expect(Pane.Locator(".ac-tools b")).ToHaveTextAsync(new[] { "Arrow Count", "Chart Digger" });
        await Expect(Pane.GetByRole(AriaRole.Switch)).ToBeCheckedAsync();
        Assert.True((await StoredAsync()).IsPublic);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task OnAPhoneTheCardOpensYourNameAndItsImportButtonIsAButtonOfItsOwn()
    {
        await _page.SetViewportSizeAsync(411, 860);
        await OpenAsync("/Account");
        var card = _page.Locator(".ac-mine");
        await Expect(card.Locator(".row")).ToHaveCountAsync(5);
        await Expect(card.Locator(".ac-from p")).ToHaveTextAsync("Your place is from the scores you uploaded.");
        var change = card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Change your name, picture and country" });

        await change.ClickAsync();
        await Expect(_page.Locator("#account-setting:modal")).ToHaveCountAsync(1);
        await Username.FillAsync("StepQueen");
        await _page.GoBackAsync();

        await Expect(_page.Locator("#account-setting:modal")).ToHaveCountAsync(0);
        await Expect(change).ToBeFocusedAsync();
        await Expect(card.Locator("[data-mark=you] .name")).ToHaveTextAsync("StepQueen");

        await card.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Import scores" }).ClickAsync();
        await Expect(_page).ToHaveURLAsync(fixture.BaseUrl + "/UploadPhoenixScores");
    }
}
