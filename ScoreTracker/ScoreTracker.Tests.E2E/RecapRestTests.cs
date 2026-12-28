using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapRestTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const string TheTypesPage = "dialog.sh-type";

    private Guid _hidden;
    private string _recap = null!;
    private Guid _stranger;

    protected override async Task SeedAsync()
    {
        var companion = await Fixture.Seed.SeedUserAsync("COMPANION");
        _stranger = await Fixture.Seed.SeedUserAsync("STRANGER");
        _hidden = await Fixture.Seed.SeedUserAsync("HIDDEN", false);
        var crew = await Fixture.Seed.SeedCommunityAsync("Example Crew", "Public", companion);
        await Fixture.Seed.SeedWhatRecapsShareAsync("""
            { "players": 40, "playersOnPhoenix2": 30, "playersOfEachType": { "PumpMashter": 5 }, "badgeHolders": { "PumpMashter": 5 } }
            """);
        _recap = await ARecapOf($$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "type": {
                "type": "PumpMashter", "players": { "Regular": 6, "PumpMashter": 5 }, "known": ["{{companion}}"],
                "habits": [{ "proof": { "is": "PumpMashter", "timesTheBads": 1.6, "timesTheMisses": 0.7 }, "aheadOf": 0.95 }]
              },
              "theWholeSet": {},
              "knownFrom": { "{{crew}}": ["{{companion}}"] }
            }
            """);
        var masher = """{ "type": "PumpMashter", "badges": ["PumpMashter"] }""";
        await Fixture.Seed.SeedRecapSummaryAsync(Guid.Parse(_recap.Split('/')[2]), masher);
        foreach (var other in new[] { companion, _stranger, _hidden }) await Fixture.Seed.SeedRecapAsync(other, """{ "facts": [] }""", masher);
    }

    private async Task OpenTheTypesPage(int width = 390, int height = 844)
    {
        await Open(_recap, width, height);
        await GoTo("type");
        await ExpectSlide("type");
        await Page.Locator(".s.type .door").ClickAsync();
        await Expect(Page.Locator(TheTypesPage)).ToBeVisibleAsync();
        await Expect(Page.Locator($"{TheTypesPage} .opens")).ToHaveTextAsync("and 3 more");
    }

    private Task ExpectEverybodyThere()
    {
        return Expect(Page.Locator($"{TheTypesPage} .too").Locator(".mate, .and"))
            .ToHaveTextAsync(new[] { "COMPANION$", "^and 3 more$", "STRANGER$", "^2 private$" }.Select(says => new Regex(says)));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(750, 740)]
    [InlineData(844, 390)]
    [InlineData(1920, 1080)]
    [Trait("Verifies", "DECK-030")]
    public async Task WhatAListLeavesOutComesWhereItStandsAndSomebodyFromItOpensLikeAnybody(int width, int height)
    {
        await OpenTheTypesPage(width, height);
        await Page.EvaluateAsync("""
            () => {
                const button = document.querySelector('dialog .opens');
                button.scrollIntoView({ block: 'center', behavior: 'instant' });
                button.addEventListener('click', () => { window.stoodAt = button.closest('dialog').scrollTop; });
            }
            """);

        await Page.Locator($"{TheTypesPage} .opens").ClickAsync();

        await ExpectEverybodyThere();
        Assert.Equal(await Page.EvaluateAsync<double>("window.stoodAt"), await Page.EvaluateAsync<double>("document.querySelector('dialog').scrollTop"));
        Assert.True(await Page.EvaluateAsync<bool>("(page => page.scrollWidth <= page.clientWidth)(document.querySelector('dialog'))"));
        await Page.GetByRole(AriaRole.Button, new() { Name = "STRANGER" }).ClickAsync();
        await Expect(Page.Locator("dialog.sh-who h2")).ToHaveTextAsync("STRANGER");
        await Expect(Page.Locator("dialog.sh-who .first li b")).ToHaveTextAsync("Pump Mashter");

        await Page.GoBackAsync();
        await Expect(Page.Locator("dialog")).ToHaveCountAsync(1);
        await ExpectEverybodyThere();
    }

    [Fact]
    [Trait("Verifies", "DECK-030")]
    public async Task AfterAReloadSomebodyFromTheRestIsStillOpen()
    {
        await OpenTheTypesPage();
        await Page.Locator($"{TheTypesPage} .opens").ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "STRANGER" }).ClickAsync();
        await Expect(Page.Locator("dialog.sh-who h2")).ToHaveTextAsync("STRANGER");

        await Page.ReloadAsync();

        await Expect(Page.Locator("dialog.sh-who h2")).ToHaveTextAsync("STRANGER");
        await Page.GoBackAsync();
        await Expect(Page.Locator("dialog")).ToHaveCountAsync(1);
        await Expect(Page.Locator(TheTypesPage)).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await ExpectSlide("type");
    }

    [Fact]
    [Trait("Verifies", "DECK-030")]
    public async Task TheKeyboardGoesOnAtTheFirstOfTheRest()
    {
        await OpenTheTypesPage();
        await Page.Locator($"{TheTypesPage} .opens").FocusAsync();

        await Page.Keyboard.PressAsync("Enter");
        await ExpectEverybodyThere();
        await Page.Keyboard.PressAsync("Tab");

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "STRANGER" })).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "DECK-030")]
    public async Task WithoutAnAnswerTheButtonStaysAndWorksTheNextTime()
    {
        await OpenTheTypesPage();
        await Browser.SetOfflineAsync(true);
        await Page.Locator($"{TheTypesPage} .opens").ClickAsync();
        await Expect(Page.Locator($"{TheTypesPage} [aria-busy]")).ToHaveCountAsync(0);
        await Expect(Page.Locator($"{TheTypesPage} .opens")).ToHaveTextAsync("and 3 more");

        await Browser.SetOfflineAsync(false);
        await Page.Locator($"{TheTypesPage} .opens").ClickAsync();

        await ExpectEverybodyThere();
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "DECK-030")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task TheRestNamesNobodyWhoeverAsksMayNotSee()
    {
        var everybody = $"{_recap}?behind=sh-type";
        var signedOut = await Client.GetStringAsync(everybody);
        Assert.Contains("STRANGER", signedOut);
        foreach (var givesAway in new[] { "HIDDEN", _hidden.ToString(), _hidden.ToString().ToUpperInvariant() }) Assert.DoesNotContain(givesAway, signedOut);
        Assert.DoesNotContain("HIDDEN", await Client.GetStringAsync($"{_recap}?behind=sh-who-{_hidden}"));

        var theirRival = await Fixture.Seed.SeedUserAsync("THEIRRIVAL");
        await Fixture.Seed.SeedRivalAsync(theirRival, _hidden);
        await SignInAs(theirRival);
        Assert.Contains("HIDDEN", await Client.GetStringAsync(everybody));
        Assert.Contains("HIDDEN", await Client.GetStringAsync($"{_recap}?behind=sh-who-{_hidden}"));

        await Fixture.Seed.SetPublicAsync(_stranger, false);
        Assert.DoesNotContain("STRANGER", await Client.GetStringAsync(everybody));
    }
}
