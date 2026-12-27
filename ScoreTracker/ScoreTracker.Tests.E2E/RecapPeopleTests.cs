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
    private Guid _hidden;
    private Guid _member;
    private Guid _neighbor;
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
        _neighbor = await Fixture.Seed.SeedUserAsync("NEIGHBOR");
        _stranger = await Fixture.Seed.SeedUserAsync("STRANGER", false);
        _hidden = await Fixture.Seed.SeedPrivateCommunityAsync("Night Shift", [_player, _member, _neighbor]);
        var crew = await Fixture.Seed.SeedCommunityAsync("Example Crew", "Public", _player);
        var another = await Fixture.Seed.SeedCommunityAsync("Step Club", "PublicWithCode", _companion);
        await Fixture.Seed.SeedWhatRecapsShareAsync($$"""
            {
              "players": 1146, "playersOnPhoenix2": 718, "badgeHolders": { "PumpMashter": 49 }, "achievementHolders": { "TacoCat": 152 },
              "flags": { "groups": 18, "boards": {
                "KPop": [{ "group": "Chile", "place": 1, "figure": 0.31 }, { "group": "Korea", "place": 2, "figure": 0.3 }],
                "CoOps": [{ "group": "Chile", "place": 1, "figure": 0.2 }, { "group": "Korea", "place": 2, "figure": 0.1 }],
                "Songs": [{ "group": "Korea", "place": 1, "figure": 90 }, { "group": "Chile", "place": 2, "figure": 80 }] } },
              "communities": { "groups": 27, "boards": {
                "Days": [{ "group": "{{_hidden}}", "place": 1, "figure": 50 }, { "group": "{{crew}}", "place": 2, "figure": 40.5 }, { "group": "{{another}}", "place": 3, "figure": 30 }] } }
            }
            """);
        var regulars = string.Concat(Enumerable.Range(0, 12).Select(_ => $$""", { "id": "{{Guid.NewGuid()}}", "type": "Regular" }"""));
        await Fixture.Seed.SeedRecapAsync(_player, $$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "coOps": { "passedByPlayers": { "2": 3 } },
              "flag": { "country": "Chile", "known": 0, "others": [{ "id": "{{_companion}}", "type": "Hipster" }, { "id": "{{_stranger}}", "type": "Regular" }{{regulars}}] },
              "communities": [
                { "communityId": "{{_hidden}}", "players": 3, "others": [{ "id": "{{_member}}", "type": "Grinder" }, { "id": "{{_neighbor}}" }] },
                { "communityId": "{{crew}}", "players": 3, "others": [{ "id": "{{_companion}}", "type": "Hipster" }, { "id": "{{_stranger}}" }] }
              ],
              "knownFrom": { "{{_hidden}}": ["{{_member}}", "{{_neighbor}}"], "{{crew}}": ["{{_companion}}", "{{_stranger}}"] },
              "theWholeSet": {}
            }
            """, $$"""{ "type": "Hipster", "year": "TheRebuild", "badges": ["PumpMashter"], "achievements": { "TheLastStand": { "inCommunities": ["{{_hidden}}"] } } }""");
        await Fixture.Seed.SeedRecapAsync(_companion, """{ "facts": [] }""", $$"""
            { "type": "Hipster", "badges": ["PumpMashter"], "achievements": { "TacoCat": { "chartId": "{{chart}}", "score": 912219 } } }
            """);
        _recap = $"/Player/{_player}/Recap/2026";
    }

    private Task OpenOn(string slide)
    {
        return OpenOn(slide, _recap, 390, 844);
    }

    private async Task OpenOn(string slide, string recap, int width, int height)
    {
        await Open(recap, width, height);
        await GoTo(slide);
        await ExpectSlide(slide);
        await Expect(Page.Locator(".s.in")).ToHaveCountAsync(0);
    }

    private async Task<string> AnotherRecap(string deck)
    {
        var player = await Fixture.Seed.SeedUserAsync("PLAYERTWO");
        await Fixture.Seed.SeedRecapAsync(player, deck);
        return $"/Player/{player}/Recap/2026";
    }

    private Task<string[]> OffTheScreen(string things, string? under = null)
    {
        return Page.EvaluateAsync<string[]>("""
            ([things, under]) => {
                const top = under ? document.querySelector(under).getBoundingClientRect().top : -Infinity;
                return [...document.querySelectorAll(things)].filter(thing => {
                    const at = thing.getBoundingClientRect();
                    return at.width && (at.left < -1 || at.right > innerWidth + 1 || at.top < top - 1);
                }).map(thing => thing.textContent.trim() || thing.getAttribute('aria-label'));
            }
            """, new[] { things, under });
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
    [InlineData(390, 844)]
    [InlineData(360, 740)]
    [Trait("Verifies", "DECK-017")]
    [Trait("Verifies", "Y26FLAG-009")]
    public async Task ANameOfOneWordStandsInOneLineOverItsPageOnAPhone(int width, int height)
    {
        await OpenOn("under", _recap, width, height);
        await Page.Locator(".under .tower").ClickAsync();
        await Page.Locator($"{EverybodyUnderTheFlag} button", new() { HasText = "COMPANION" }).ClickAsync();
        await Expect(Page.Locator($"{OnePerson} h2")).ToHaveTextAsync("COMPANION");

        Assert.Equal(1, await Page.Locator($"{OnePerson} h2").EvaluateAsync<int>("""
            title => {
                const letters = document.createRange();
                letters.selectNodeContents(title);
                return new Set([...letters.getClientRects()].map(line => Math.round(line.top))).size;
            }
            """));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public async Task WithTheKeysAloneAnotherBoardOfTheSentenceIsChosenAndTheSlideStays()
    {
        await OpenOn("flag");
        var boards = Page.Locator(".flag .claim input");

        await Page.Locator(".flag .all").FocusAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Page.Keyboard.PressAsync("ArrowDown");

        await Expect(boards.Nth(1)).ToBeCheckedAsync();
        await ExpectSlide("flag");
        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("under");
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    [Trait("Verifies", "DECK-017")]
    public async Task AfterAPressOnABoardTheArrowsStillGoOnToTheNextSlide()
    {
        await OpenOn("flag");

        await Page.Locator(".flag .claim label").Nth(1).ClickAsync();
        await Expect(Page.Locator(".flag .claim input").Nth(1)).ToBeCheckedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");

        await ExpectSlide("under");
    }

    [Theory]
    [InlineData(360, 740)]
    [InlineData(750, 740)]
    [InlineData(844, 390)]
    [Trait("Verifies", "Y26FLAG-002")]
    [Trait("Verifies", "DECK-017")]
    public async Task FourUnderOneFlagAllStandOnTheScreen(int width, int height)
    {
        await OpenOn("flag", await AnotherRecap($$"""
            {
              "facts": [], "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "flag": { "country": "Peru", "known": 0, "others": [{ "id": "{{_companion}}", "type": "Marathoner" }, { "id": "{{_stranger}}", "type": "Regular" }, { "id": "{{_member}}" }] }
            }
            """), width, height);

        await Expect(Page.Locator(".flag .us li")).ToHaveCountAsync(4);
        Assert.Empty(await OffTheScreen(".flag .us li, .flag .us .face, .flag .us b span"));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(800, 1280)]
    [InlineData(820, 1180)]
    [Trait("Verifies", "Y26FLAG-004")]
    [Trait("Verifies", "DECK-017")]
    public async Task ACommunityOfPeopleWithShortNamesIsWholeInItsPhoto(int width, int height)
    {
        var club = await Fixture.Seed.SeedCommunityAsync("Sample Club", "Public", _companion);
        var others = (await Fixture.Seed.SeedUsersAsync(Enumerable.Range(0, 22).Select(i => $"P{i}")))
            .Select(id => $$"""{ "id": "{{id}}", "type": "Regular" }""");

        await OpenOn("crew", await AnotherRecap($$"""
            {
              "facts": [], "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "communities": [{ "communityId": "{{club}}", "players": 23, "others": [{{string.Join(',', others)}}] }]
            }
            """), width, height);

        await Expect(Page.Locator(".crew .stand .pp:visible, .crew .front button:visible")).ToHaveCountAsync(22);
        Assert.Empty(await OffTheScreen(".crew .stand .pp", ".crew .photo"));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(800, 1280)]
    [InlineData(820, 1180)]
    [Trait("Verifies", "Y26-009")]
    [Trait("Verifies", "DECK-017")]
    public async Task BothYearsOfATimeMachineStandOnTheScreen(int width, int height)
    {
        var (old, now) = (await Fixture.Seed.SeedPhoenix2ChartAsync("First Song", 7, "Single"),
            await Fixture.Seed.SeedPhoenix2ChartAsync("Latest Song", 21, "Double"));

        await OpenOn("every", await AnotherRecap($$"""
            {
              "facts": [], "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "olderMixes": {
                "mixes": [{ "mix": "FirstDanceFloor", "songs": 1 }, { "mix": "Zero", "songs": 0 }, { "mix": "Nx", "songs": 0 }, { "mix": "Nx2", "songs": 0 }, { "mix": "Fiesta", "songs": 0 }],
                "twoSongs": { "day": "2026-08-01", "oldest": { "chartOfTheSongId": "{{old}}", "mix": "FirstDanceFloor" }, "newest": { "chartOfTheSongId": "{{now}}", "mix": "Phoenix2" }, "minutesApart": 12 }
              }
            }
            """), width, height);

        await Expect(Page.Locator(".every .far .num")).ToHaveCountAsync(2);
        Assert.Empty(await OffTheScreen(".every .far .num"));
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
    public async Task APrivateCommunityIsThereForItsMembersAndNobodyElseFindsAnythingOfIt()
    {
        async Task ExpectTheOpenOneAlone()
        {
            var page = await Client.GetStringAsync(_recap);
            foreach (var seen in new[] { "COMPANION", "Example Crew", "Step Club", ">3</b> of 115 are yours." }) Assert.Contains(seen, page);
            foreach (var hidden in new[] { "Night Shift", $"{_hidden}", "STRANGER", $"{_stranger}", "HOUSEMATE", $"{_member}", "NEIGHBOR", $"{_neighbor}", "rivate" })
                Assert.DoesNotContain(hidden, page, StringComparison.OrdinalIgnoreCase);
        }

        await ExpectTheOpenOneAlone();
        await SignInAs(_companion);
        await ExpectTheOpenOneAlone();

        await SignInAs(_member);
        var asAMember = await Client.GetStringAsync(_recap);
        foreach (var seen in new[] { "Night Shift", "Example Crew", "NEIGHBOR", ">4</b> of 115 are yours." }) Assert.Contains(seen, asAMember);

        await SignInAs(_player);
        var own = await Client.GetStringAsync(_recap);
        Assert.Contains("Night Shift", own);
        Assert.Contains("HOUSEMATE", own);
        Assert.DoesNotContain("STRANGER", own);
    }
}
