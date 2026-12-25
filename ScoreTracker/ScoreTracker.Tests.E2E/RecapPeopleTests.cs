using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapPeopleTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const string EverybodyUnderTheFlag = "dialog.sh-crew";
    private const string EveryBoard = "dialog.sh-boards";
    private const string OnePerson = "dialog.sh-who";

    private Guid _companion;
    private Guid _member;
    private Guid _player;
    private string _recap = null!;
    private Guid _stranger;

    protected override async Task SeedAsync()
    {
        await Fixture.Seed.SeedToggleAsync("Recap2026", "Live");
        var chart = await Fixture.Seed.SeedPhoenix2ChartAsync("Log In", 20, "Single");
        _player = await Fixture.Seed.SeedUserAsync("PLAYERONE");
        _companion = await Fixture.Seed.SeedUserAsync("COMPANION");
        _member = await Fixture.Seed.SeedUserAsync("HOUSEMATE", false);
        _stranger = await Fixture.Seed.SeedUserAsync("STRANGER", false);
        var crew = await Fixture.Seed.SeedPrivateCommunityAsync("Example Crew", [_player, _member]);
        await Fixture.Seed.SeedWhatRecapsShareAsync($$"""
            {
              "players": 1146, "playersOnPhoenix2": 718, "badgeHolders": { "PumpMashter": 49 }, "achievementHolders": { "TacoCat": 152 },
              "flags": { "groups": 18, "boards": {
                "KPop": [{ "group": "Chile", "place": 1, "figure": 0.31 }, { "group": "Korea", "place": 2, "figure": 0.3 }],
                "Songs": [{ "group": "Korea", "place": 1, "figure": 90 }, { "group": "Chile", "place": 2, "figure": 80 }] } },
              "communities": { "groups": 27, "boards": {
                "Days": [{ "group": "{{crew}}", "place": 1, "figure": 40.5 }, { "group": "{{Guid.NewGuid()}}", "place": 2, "figure": 30 }] } }
            }
            """);
        var regulars = string.Concat(Enumerable.Range(0, 12).Select(_ => $$""", { "id": "{{Guid.NewGuid()}}", "type": "Regular" }"""));
        await Fixture.Seed.SeedRecapAsync(_player, $$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "coOps": { "passedByPlayers": { "2": 3 } },
              "flag": { "country": "Chile", "known": 0, "others": [{ "id": "{{_companion}}", "type": "Hipster" }, { "id": "{{_stranger}}", "type": "Regular" }{{regulars}}] },
              "community": { "communityId": "{{crew}}", "players": 3, "others": [{ "id": "{{_member}}", "type": "Grinder" }, { "id": "{{_stranger}}" }] }
            }
            """, """{ "type": "Hipster", "badges": ["PumpMashter"] }""");
        await Fixture.Seed.SeedRecapAsync(_companion, """{ "facts": [] }""", $$"""
            { "type": "Hipster", "badges": ["PumpMashter"], "achievements": { "TacoCat": { "chartId": "{{chart}}", "score": 912219 } } }
            """);
        _recap = $"/Player/{_player}/Recap/2026";
    }

    private async Task OpenOn(string slide)
    {
        await Open(_recap, 390, 844);
        await GoTo(slide);
        await ExpectSlide(slide);
    }

    [Fact]
    [Trait("Verifies", "DECK-019")]
    public async Task EachOfThemComesInAndThenStandsStill()
    {
        await Open(_recap, 390, 844);
        foreach (var slide in new[] { "coop", "flag", "under", "crew" })
        {
            await GoTo(slide);
            await ExpectSlide(slide);
            await Expect(Page.Locator(".s.in")).ToHaveCountAsync(0);
        }
    }

    [Fact]
    [Trait("Verifies", "DECK-018")]
    [Trait("Verifies", "Y26FLAG-008")]
    [Trait("Verifies", "Y26FLAG-009")]
    public async Task FromEverybodyUnderTheFlagToOnePersonAndBackOneStepAtATime()
    {
        await OpenOn("under");

        await Page.Locator(".under .tower").ClickAsync();
        await Expect(Page.Locator(EverybodyUnderTheFlag)).ToBeVisibleAsync();
        await Page.Locator($"{EverybodyUnderTheFlag} button", new() { HasText = "COMPANION" }).ClickAsync();

        await Expect(Page.Locator($"{OnePerson} h2")).ToHaveTextAsync("COMPANION");
        await Expect(Page.Locator($"{OnePerson} .is")).ToContainTextAsync("Hipster");
        await Expect(Page.Locator($"{OnePerson} .first li")).ToHaveTextAsync("Pump Mashter 49 of 718 players");
        await Expect(Page.Locator($"{OnePerson} .ask p")).ToHaveTextAsync("912,219, the same backward.");
        await Page.ReloadAsync();
        await Expect(Page.Locator($"{OnePerson} .first li")).ToHaveTextAsync("Pump Mashter 49 of 718 players");
        await Page.GoBackAsync();
        await Expect(Page.Locator(OnePerson)).ToHaveCountAsync(0);
        await Expect(Page.Locator(EverybodyUnderTheFlag)).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await ExpectSlide("under");
    }

    [Theory]
    [InlineData("flag", ".flag .all", "K-Pop")]
    [InlineData("crew", ".crew .ground", "Days on a pad per player")]
    [Trait("Verifies", "DECK-018")]
    [Trait("Verifies", "Y26FLAG-007")]
    public async Task EachSlideOpensTheBoardsOfItsOwnKindAndAReloadKeepsThem(string slide, string door, string board)
    {
        await OpenOn(slide);

        await Page.Locator(door).ClickAsync();
        await Expect(Page.Locator($"{EveryBoard} .open:visible h3")).ToHaveTextAsync(board);
        await Page.ReloadAsync();

        await Expect(Page.Locator($"{EveryBoard} .open:visible h3")).ToHaveTextAsync(board);
        await Page.Locator($"{EveryBoard} .x").ClickAsync();
        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await ExpectSlide(slide);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-007")]
    public async Task AnotherBoardOpensWhereItIsChosen()
    {
        await OpenOn("flag");
        await Page.Locator(".flag .all").ClickAsync();

        await Page.Locator($"{EveryBoard} label.line", new() { HasText = "Songs per player" }).ClickAsync();

        await Expect(Page.Locator($"{EveryBoard} .open:visible h3")).ToHaveTextAsync("Songs per player");
        await Expect(Page.Locator($"{EveryBoard} .open:visible .nm")).ToHaveTextAsync(["Korea", "Chile"]);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "VISIBLE-003")]
    [Trait("Verifies", "Y26FLAG-005")]
    public async Task APrivateCommunityIsNamedToItsMembersAndNobodyHiddenIsGivenAway()
    {
        var signedOut = await Client.GetStringAsync(_recap);
        Assert.Contains("COMPANION", signedOut);
        Assert.Contains("Your community", signedOut);
        foreach (var hidden in new[] { "Example Crew", "STRANGER", _stranger.ToString(), "HOUSEMATE", _member.ToString(), "rivate" })
            Assert.DoesNotContain(hidden, signedOut, StringComparison.OrdinalIgnoreCase);

        await SignInAs(_companion);
        Assert.DoesNotContain("Example Crew", await Client.GetStringAsync(_recap));

        await SignInAs(_member);
        Assert.Contains("Example Crew", await Client.GetStringAsync(_recap));

        await SignInAs(_player);
        var own = await Client.GetStringAsync(_recap);
        Assert.Contains("Example Crew", own);
        Assert.Contains("HOUSEMATE", own);
        Assert.DoesNotContain("STRANGER", own);
    }
}
