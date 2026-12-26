using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapForEverybodyElseTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const int UntilItAsksAgain = 15_000;
    private const string LongName = "Somebody_Who_Typed_A_Very_Long_Name_In_Here";

    private string _deck = null!;

    protected override async Task SeedAsync()
    {
        await Fixture.Seed.SeedToggleAsync("Recap2026", "Live");
        var chart = await Fixture.Seed.SeedPhoenix2ChartAsync("Log In", 20, "Single");
        var score = $$"""{ "mix": "Phoenix2", "chartId": "{{chart}}", "score": 931000 }""";
        _deck = $$"""
            {
              "facts": [],
              "hello": { "place": 1653, "isOnKeyboard": false },
              "nameGotHereFirst": { "weeks": [{ "day": "2026-08-23", "boards": 30 }, { "day": "2026-09-27", "boards": 36 }], "bestPlace": 11, "chartOfTheBestPlace": "{{chart}}" },
              "brought": { "mix": "Phoenix2", "passedCharts": 74, "plays": 85, "since": "2026-09-21", "isUndefeated": false, "chartsByName": [], "titles": 16 },
              "ahead": { "people": 229, "score": {{score}}, "isAlready": true },
              "hardestPass": {{score}},
              "next": "Phoenix2"
            }
            """;
    }

    private Task TimePasses(int milliseconds)
    {
        return Page.RunAndWaitForResponseAsync(() => Page.Clock.RunForAsync(milliseconds), answer => answer.Url.EndsWith("/Recap/2026"));
    }

    private Task<bool> IsTheSamePage()
    {
        return Page.EvaluateAsync<bool>("window.isTheSamePage === true");
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-013")]
    [Trait("Verifies", "Y26OTHER-016")]
    public async Task ThePageTheyLeftOpenTurnsIntoTheirRecapOnceItIsThereHoweverLongThatTakes()
    {
        var player = await Fixture.Seed.SeedUserAsync("PLAYERSIXTEEN", false);
        await SignInTheBrowserAs(player);
        await Page.Clock.InstallAsync();
        await Page.GotoAsync($"/Player/{player}/Recap/2026");
        await Expect(Page.Locator("h2")).ToHaveTextAsync("The pad’s all yours.");
        await Page.EvaluateAsync("window.isTheSamePage = true");

        for (var minutes = 0; minutes < 3; minutes++)
        {
            await TimePasses(UntilItAsksAgain);
            await Page.Clock.FastForwardAsync(5 * 60_000);
        }

        Assert.True(await IsTheSamePage());
        await Fixture.Seed.SeedRecapAsync(player, _deck);
        await TimePasses(UntilItAsksAgain);

        await Expect(Page.Locator(".s.hello h1")).ToHaveTextAsync("Welcome to PIU Scores");
        Assert.False(await IsTheSamePage());
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-016")]
    public async Task WhoeverComesBackFromTheTabTheyImportedInFindsTheirRecapAtOnce()
    {
        var player = await Fixture.Seed.SeedUserAsync("PLAYERSIXTEEN");
        await SignInTheBrowserAs(player);
        await Page.GotoAsync($"/Player/{player}/Recap/2026");
        await Expect(Page.Locator(".s.empty")).ToBeVisibleAsync();
        await Fixture.Seed.SeedRecapAsync(player, _deck);

        await Page.EvaluateAsync("document.dispatchEvent(new Event('visibilitychange'))");

        await Expect(Page.Locator(".s.hello")).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "DECK-022")]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "Y26OTHER-017")]
    public async Task TheRecapsAddressLeadsAVisitorThroughSigningInToTheirOwn()
    {
        await Fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        var (friend, player) = (await Fixture.Seed.SeedUserAsync("PLAYERTWO"), await Fixture.Seed.SeedUserAsync("PLAYERSEVENTEEN", false));
        await Fixture.Seed.SeedRecapAsync(friend, _deck);
        await Fixture.Seed.SeedRecapAsync(player, _deck);
        await Open($"/Player/{friend}/Recap/2026", 390, 844);
        await GoTo("yours");
        await ExpectSlide("yours");
        await Expect(Page.Locator(".s.in")).ToHaveCountAsync(0);

        await Page.GetByRole(AriaRole.Link, new() { Name = "Sign in" }).Locator(".tall .c").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Fixture.BaseUrl}/Login?returnUrl=%2FRecap%2F2026");
        await SignInTheBrowserAs(player);
        await Page.ReloadAsync();

        await Expect(Page).ToHaveURLAsync($"{Fixture.BaseUrl}/Player/{player}/Recap/2026");
        await Expect(Page.Locator(".s.hello")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("en-US", 360, 740)]
    [InlineData("en-US", 750, 740)]
    [InlineData("en-US", 844, 390)]
    [InlineData("en-US", 1920, 1080)]
    [InlineData("fr-FR", 390, 844)]
    [InlineData("ko-KR", 984, 970)]
    [Trait("Verifies", "DECK-017")]
    [Trait("Verifies", "Y26OTHER-003")]
    public async Task ALongNameIsNotCutOnTheirSlidesNorOnThePagesWithoutARecap(string language, int width, int height)
    {
        var (player, without) = (await Fixture.Seed.SeedUserAsync(LongName), await Fixture.Seed.SeedUserAsync($"{LongName}_Too"));
        await Fixture.Seed.SeedRecapAsync(player, _deck);

        foreach (var opened in new[] { player, without })
        {
            await Open($"/Player/{opened}/Recap/2026?culture={language}", width, height);
            Assert.Empty(await Page.EvaluateAsync<string[]>("""
                () => [...document.querySelectorAll('h1, h2, [data-fit], .nm .label, .tx, .press')].filter(words => {
                    const lines = document.createRange();
                    lines.selectNodeContents(words);
                    const foot = words.closest('.s').getBoundingClientRect().bottom;
                    return [...lines.getClientRects()].some(line => line.width > 1
                        && (line.right > innerWidth + 1 || line.left < -1 || line.bottom > foot + 1));
                }).map(words => `${words.closest('.s').dataset.s}: ${words.textContent.trim() || words.getAttribute('aria-label')}`)
                """));
        }
    }
}
