using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class MixTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Rows => Page.Locator(".mp-moves .mv:visible");

    private ILocator Kind(string kind) => Page.Locator($".mp-kinds [data-kind={kind}]");

    private ILocator Folder(string words) => Page.Locator("[data-sp-folders] .piu-levelspread").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { NameString = words });

    private ILocator Picker => Page.Locator("[data-mp-compares] select");

    private async Task OpenMixAsync(Engine engine, string query = "")
    {
        await OpenAsync($"Mix{query}", engine, before: FromAnotherPageAsync);
        await Page.RouteAsync("**/Mixes/phoenix-2*", async route => await route.FulfillAsync(new RouteFulfillOptions { Response = await route.FetchAsync(new RouteFetchOptions { Url = $"{Line.Address}Lab/Mix{new Uri(route.Request.Url).Query}" }) }));
    }

    private Task AddressIsAsync(string address) => Page.WaitForFunctionAsync("address => location.pathname + location.search === address", $"/{address}");

    private int AskedOfTheSite() => Asked.Count(address => !address.Contains("piuimages", StringComparison.Ordinal));

    [Theory]
    [Trait("Verifies", "MIXPAGE-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABarShowsItsFolderAtOnceAndTheRestOfAFolderComesAtAPressWithoutAsking(Engine engine)
    {
        await OpenMixAsync(engine);
        await Expect(Rows).ToHaveCountAsync(36);
        var (asked, steps) = (AskedOfTheSite(), await Page.EvaluateAsync<int>("history.length"));

        await Page.Locator("[data-sp-more]:visible").ClickAsync();
        await Expect(Rows).ToHaveCountAsync(40);
        await Page.WaitForFunctionAsync("document.activeElement.textContent.includes('Uprated 37')");
        await Folder("Double 12: 5 charts").ClickAsync();

        await Expect(Rows).ToHaveCountAsync(5);
        await Expect(Rows.First).ToContainTextAsync("Lower 1");
        await Expect(Folder("Double 12: 5 charts")).ToHaveAttributeAsync("aria-current", "true");
        await Expect(Page.Locator("[data-sp-folders] [aria-current]")).ToHaveCountAsync(1);
        await Folder("Double 20: 40 charts").ClickAsync();
        await Expect(Rows).ToHaveCountAsync(40);
        await AddressIsAsync("Lab/Mix");
        Assert.Equal((asked, steps), (AskedOfTheSite(), await Page.EvaluateAsync<int>("history.length")));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherKindIsDrawnWhereItStandsAndBackBringsTheFormerOne(Engine engine)
    {
        await OpenMixAsync(engine);
        await Page.EvaluateAsync("document.querySelector('h1').dataset.still = 'here'");
        await Kind("NewSongs").FocusAsync();
        await Page.EvaluateAsync("window.pressedAt = scrollY");

        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page.Locator(".mp-songs > article:visible")).ToHaveCountAsync(24);
        await AddressIsAsync("Mixes/phoenix-2?Show=songs");
        await Expect(Kind("NewSongs")).ToBeFocusedAsync();
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY - window.pressedAt"));
        await BackAsync();
        await AddressIsAsync("Lab/Mix");
        await Expect(Kind("Uprated")).ToHaveAttributeAsync("aria-current", "true");
        await Expect(Rows).ToHaveCountAsync(36);
        await Expect(Page.Locator("[data-still]")).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherMixToCompareWithIsPickedAndThePickerFollowsBack(Engine engine)
    {
        await OpenMixAsync(engine);

        await Picker.SelectOptionAsync("XX");

        await AddressIsAsync("Mixes/phoenix-2?From=xx");
        await Expect(Rows.First).ToContainTextAsync("Since XX 1");
        await Expect(Picker).ToHaveValueAsync("XX");
        await BackAsync();
        await Expect(Rows.First).ToContainTextAsync("Uprated 1");
        await Expect(Picker).ToHaveValueAsync("Phoenix");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAddressWithAKindBeginsAtWhatChanged(Engine engine)
    {
        await OpenMixAsync(engine, "?Show=up");

        Assert.InRange(await Page.EvaluateAsync<double>("Math.round(document.getElementById('what-changed').getBoundingClientRect().top)"), 0, 100);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ReloadedItStaysWhereTheReaderWas(Engine engine)
    {
        await OpenMixAsync(engine);
        await Page.EvaluateAsync("history.replaceState(null, '', location.pathname + '?Show=songs')");

        await Page.ReloadAsync();

        await Expect(Kind("NewSongs")).ToHaveAttributeAsync("aria-current", "true");
        await FramesAsync(5);
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY"));
    }
}
