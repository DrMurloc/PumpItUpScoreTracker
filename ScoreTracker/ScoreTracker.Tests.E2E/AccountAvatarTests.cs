using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountAvatarTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Avatars = 170;
    private const string Store = "https://piuimages.arroweclip.se/avatars/";
    private const string AtFirst = Store + "from-piugame.png";

    private static readonly byte[] APicture = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private readonly ConcurrentDictionary<string, bool> _pictures = new();
    private Relay _line = null!;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Pane => _page.Locator(".ac-pane");

    private ILocator Corner => Pane.Locator("figcaption .said");

    private ILocator ChangeAvatar => Button("Change avatar");

    private ILocator OnTheCard => _page.Locator(".ac-mine [data-mark=you] .piu-face img");

    private ILocator Tile(int number, string of = ".pick") => Pane.Locator($"{of}:has([value='{PictureOf(number)}'])");

    private ILocator Button(string name) => Pane.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private static string PictureOf(int number, int version = 1) => $"{Store}p2/{number:000}-{version}.png";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        var figure = 18_000;
        foreach (var name in new[] { "stepmode", "Tomas", "NIGHTJAR", "KESTREL9", "Marta" })
            await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, name == "NIGHTJAR" ? _player : await fixture.Seed.SeedUserAsync(name), figure -= 100);
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Database.ExecuteSqlInterpolatedAsync($"UPDATE scores.[User] SET ProfileImage = {AtFirst} WHERE Id = {_player}");
            await database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT scores.Avatar (GroupId, PictureId, Name, ImageUrl, Mixes, SortOrder)
                SELECT number.value, number.value * 10 + version.value, CONCAT('Avatar ', FORMAT(number.value, '000')), CONCAT({Store}, 'p2/', FORMAT(number.value, '000'), '-', version.value, '.png'), 4, number.value
                FROM GENERATE_SERIES(1, {Avatars}) number JOIN GENERATE_SERIES(1, 2) version ON version.value = 1 OR number.value = 9
                """);
        }

        _line = new Relay(new Uri(fixture.BaseUrl));
        _browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = _line.Address.ToString(), ViewportSize = new ViewportSize { Width = 750, Height = 740 } });
        _browser.SetDefaultTimeout(60_000);
        await _browser.AddCookiesAsync([new Cookie { Name = "CurrentMix", Value = nameof(MixEnum.Phoenix2), Url = _line.Address.ToString() }]);
        await _browser.RouteAsync($"{Store}**", route =>
        {
            _pictures[route.Request.Url] = true;
            return route.FulfillAsync(new RouteFulfillOptions { ContentType = "image/png", BodyBytes = APicture });
        });
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
        _line.EachWay = TimeSpan.FromMilliseconds(100);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        await _line.DisposeAsync();
    }

    private async Task<(string Picture, bool IsPinned)> StoredAsync()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        var stored = await context.User.Where(user => user.Id == _player).Select(user => new { user.ProfileImage, user.AvatarIsPinned }).SingleAsync();
        return (stored.ProfileImage, stored.AvatarIsPinned);
    }

    private async Task IsWornAsync(string inTheWindow, string elsewhere)
    {
        await Expect(Pane.Locator("[data-mark=you] .piu-face img")).ToHaveAttributeAsync("src", inTheWindow);
        await Expect(_page.Locator("[data-row=name] .piu-face img")).ToHaveAttributeAsync("src", elsewhere);
    }

    private async Task LiesOpenAsync(ILocator part) => await _page.WaitForFunctionAsync("""
        part => {
            const { left, top, width, height } = part.getBoundingClientRect();
            return part.contains(document.elementFromPoint(left + width / 2, top + height / 2));
        }
        """, await part.ElementHandleAsync());

    private async Task IsInTheAppBarAsync(string picture)
    {
        foreach (var part in new[] { "face", "own" }) await Expect(_page.Locator($".sh-bar [data-panel={part}] .piu-face img")).ToHaveAttributeAsync("src", picture);
    }

    private Task PressAsTheSheetClosesAsync(string row) => _page.EvaluateAsync("""
        row => {
            const sheet = document.getElementById('account-setting');
            sheet.addEventListener('close', () => setTimeout(() => document.querySelector(`[data-row=${row}] .title`).click(), 50), { once: true });
            sheet.querySelector('.head [aria-label=Close]').click();
        }
        """, row);

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    [Trait("Verifies", "AVATAR-006")]
    public async Task OnASlowPhoneARowPressedWhileTheSheetStillClosesOpensItsSettingAfresh()
    {
        await _page.SetViewportSizeAsync(411, 960);
        await _page.GotoAsync("/Account?open=name");
        await ChangeAvatar.ClickAsync();
        await Tile(12).ClickAsync();
        await Expect(Pane.Locator(".ac-chosen h3")).ToHaveTextAsync("Avatar 012");

        await PressAsTheSheetClosesAsync("name");
        await ChangeAvatar.ClickAsync();
        await Expect(Pane.Locator("[data-mark=you] .piu-face img")).ToHaveAttributeAsync("src", PictureOf(1));

        await PressAsTheSheetClosesAsync("theme");
        await Pane.Locator(".ac-sites .pick:has([value=XX])").ClickAsync();
        await Expect(Corner).ToContainTextAsync("Saved");
        await Expect(_page.Locator("#account-setting:modal .head h2")).ToHaveTextAsync("Site colors");
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    [Trait("Verifies", "AVATAR-002")]
    [Trait("Verifies", "AVATAR-006")]
    [Trait("Verifies", "AVATAR-008")]
    [Trait("Verifies", "AVATAR-009")]
    public async Task OnASlowLineTheOneYouTouchIsOnYourRowAloneUntilItIsTakenAndUndoBringsAutoBack()
    {
        await _page.GotoAsync("/Account");
        await ChangeAvatar.ClickAsync();

        await Expect(Pane.Locator(".pick")).ToHaveCountAsync(Avatars);
        await Expect(Pane.Locator(".ac-chosen h3")).ToBeFocusedAsync();
        await Expect(Pane.Locator(".ac-chosen h3")).ToBeInViewportAsync();
        Assert.DoesNotContain(PictureOf(Avatars), _pictures.Keys);
        await LiesOpenAsync(Button("Cancel"));

        await Tile(12).EvaluateAsync("tile => { tile.isTheSameOne = true; }");
        await Pane.GetByRole(AriaRole.Searchbox).PressSequentiallyAsync("avatar 01", new LocatorPressSequentiallyOptions { Delay = 400 });
        await Expect(Pane.Locator(".ac-picker [role=status]")).ToHaveTextAsync("10 of 170");
        Assert.True(await Tile(12).EvaluateAsync<bool>("tile => tile.isTheSameOne === true"));
        await Pane.GetByRole(AriaRole.Searchbox).PressAsync("Escape");
        await Expect(Pane.Locator(".ac-picker [role=status]")).ToHaveTextAsync("170 avatars");

        await Tile(Avatars).ClickAsync();
        await IsWornAsync(inTheWindow: PictureOf(Avatars), elsewhere: AtFirst);
        await Expect(_page.Locator($".pick img[src='{PictureOf(Avatars)}']")).ToHaveJSPropertyAsync("naturalWidth", 1);
        await Expect(_page.Locator(".sh-bar [data-panel=face] .piu-face img")).Not.ToHaveAttributeAsync("src", PictureOf(Avatars));
        Assert.Equal((AtFirst, false), await StoredAsync());
        await Pane.GetByRole(AriaRole.Searchbox).FocusAsync();
        await LiesOpenAsync(Pane.GetByRole(AriaRole.Searchbox));

        await Button("Use this avatar").EvaluateAsync("button => { button.click(); button.click(); }");
        await Expect(ChangeAvatar).ToBeFocusedAsync();
        await Expect(Corner).ToContainTextAsync("Saved");
        await Pane.Locator("[data-undo]").EvaluateAsync("undo => undo.focus({ preventScroll: true })");
        await Expect(Pane.Locator("[data-undo]")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        await IsWornAsync(inTheWindow: PictureOf(Avatars), elsewhere: PictureOf(Avatars));
        await IsInTheAppBarAsync(PictureOf(Avatars));
        Assert.Equal((PictureOf(Avatars), true), await StoredAsync());

        await Pane.Locator("[data-undo]").ClickAsync();
        await Expect(Corner).ToHaveTextAsync("Put back");
        await Expect(ChangeAvatar).ToBeFocusedAsync();
        await Expect(Pane.Locator(".ac-avatar .piu-tag")).ToHaveTextAsync("Auto");
        await IsWornAsync(inTheWindow: AtFirst, elsewhere: AtFirst);
        await IsInTheAppBarAsync(AtFirst);
        Assert.Equal((AtFirst, false), await StoredAsync());

        await ChangeAvatar.ClickAsync();
        await Tile(7).ClickAsync();
        await Button("Use this avatar").ClickAsync();
        await ChangeAvatar.ClickAsync();
        await Tile(5).ClickAsync();
        await IsInTheAppBarAsync(PictureOf(7));
        await IsWornAsync(inTheWindow: PictureOf(5), elsewhere: PictureOf(7));
        Assert.Equal((PictureOf(7), true), await StoredAsync());

        await _page.EvaluateAsync("() => document.activeElement.blur()");
        await _page.SetViewportSizeAsync(411, 860);
        await Expect(_page.Locator("#account-setting:modal .ac-picker")).ToHaveCountAsync(1);
        await IsWornAsync(inTheWindow: PictureOf(5), elsewhere: PictureOf(7));

        await _page.GotoAsync("/About");
        await IsInTheAppBarAsync(PictureOf(7));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-007")]
    [Trait("Verifies", "AVATAR-009")]
    [Trait("Verifies", "AVATAR-011")]
    public async Task OnAPhoneOneThatWasTouchedIsGoneWithTheSheetAndASecondVersionStaysUntilBackToAuto()
    {
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/Account");
        await _page.Locator(".ac-cover").ClickAsync();
        await ChangeAvatar.ClickAsync();
        await Tile(9).ClickAsync();
        await IsWornAsync(inTheWindow: PictureOf(9), elsewhere: AtFirst);
        await Expect(OnTheCard).ToHaveAttributeAsync("src", AtFirst);
        await Tile(9).ClickAsync();
        await Expect(Tile(9).Locator("input")).ToBeCheckedAsync();
        await IsWornAsync(inTheWindow: PictureOf(9), elsewhere: AtFirst);
        await _page.GoBackAsync();
        await Expect(Pane).ToHaveCountAsync(0);

        await _page.Locator(".ac-cover").ClickAsync();
        await IsWornAsync(inTheWindow: AtFirst, elsewhere: AtFirst);
        Assert.Equal((AtFirst, false), await StoredAsync());
        await ChangeAvatar.ClickAsync();
        await Tile(9).ClickAsync();
        await Pane.Locator(".ac-two button").Nth(1).ClickAsync();
        await IsWornAsync(inTheWindow: PictureOf(9, version: 2), elsewhere: AtFirst);
        await Button("Use this avatar").ClickAsync();
        await Expect(Corner).ToContainTextAsync("Saved");
        await IsWornAsync(inTheWindow: PictureOf(9, version: 2), elsewhere: PictureOf(9, version: 2));
        await Expect(OnTheCard).ToHaveAttributeAsync("src", PictureOf(9, version: 2));

        await _page.GotoAsync("/Account?open=name");
        await IsInTheAppBarAsync(PictureOf(9, version: 2));
        await Expect(Pane.Locator(".ac-avatar .piu-tag")).ToHaveTextAsync("Pinned");
        await Button("Back to Auto").ClickAsync();
        await Expect(ChangeAvatar).ToBeFocusedAsync();
        await Expect(Corner).ToContainTextAsync("Saved");
        await Expect(Button("Back to Auto")).ToHaveCountAsync(0);
        Assert.Equal((PictureOf(9, version: 2), false), await StoredAsync());
    }
}
