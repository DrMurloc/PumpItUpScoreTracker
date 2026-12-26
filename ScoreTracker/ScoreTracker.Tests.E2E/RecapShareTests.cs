using System.Net;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapShareTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const string Share = ".card button.share";

    private const string Told = """
        {
          "facts": [],
          "year": { "what": { "is": "TheRebuild", "wonBack": 199, "better": 66, "byDay": [] }, "players": { "TheRebuild": 103 }, "known": [] },
          "card": { "proofs": [{ "is": "PerfectGames", "charts": 3 }] }
        }
        """;

    private const string AShareSheet = """
        Object.defineProperty(Navigator.prototype, 'canShare', { configurable: true, value: () => true });
        Object.defineProperty(Navigator.prototype, 'share', { configurable: true, value: async told => {
            window.shared = [told.title, told.url ?? 'no address', ...(told.files ?? []).map(file => `${file.type} ${file.size > 20000}`)].join(' | ');
        } });
        """;

    protected override Task SeedAsync()
    {
        return Task.CompletedTask;
    }

    private async Task<string> SharedFromAPhone(string recap, bool isSignedIn)
    {
        await using var phone = await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = Fixture.BaseUrl, HasTouch = true, IsMobile = true, ViewportSize = new ViewportSize { Width = 390, Height = 844 }
        });
        await phone.AddInitScriptAsync(AShareSheet);
        if (isSignedIn) await SignInAs(Guid.Parse(recap.Split('/')[2]), phone);
        var page = await phone.NewPageAsync();
        await OpenIn(page, recap, 390, 844);
        await page.EvaluateAsync("document.querySelector('.deck').scrollTo({ top: document.querySelector('.s.card').offsetTop, behavior: 'instant' })");

        await page.Locator(Share).ClickAsync();
        await page.WaitForFunctionAsync("window.shared");
        return await page.EvaluateAsync<string>("window.shared");
    }

    [Fact]
    [Trait("Verifies", "DECK-025")]
    public async Task APhonesShareSheetGetsThePictureAndTheAddressAndThePrivatePlayersThePictureAlone()
    {
        var open = await ARecapOf(Told);
        var hidden = await ARecapOf(Told, false, "PLAYERTWO", false);

        Assert.Equal($"PLAYERONE’s 2026 | {new Uri(new Uri(Fixture.BaseUrl), open)} | image/png true", await SharedFromAPhone(open, false));
        Assert.Equal("PLAYERTWO’s 2026 | no address | image/png true", await SharedFromAPhone(hidden, true));
    }

    [Fact]
    [Trait("Verifies", "DECK-025")]
    public async Task WithoutAShareSheetTheAddressIsCopiedAndThePrivatePlayersCardHasNoButton()
    {
        var open = await ARecapOf(Told);
        var hidden = await ARecapOf(Told, false, "PLAYERTWO", false);
        await Browser.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await Open(open);
        await GoTo("card");

        await Page.Locator(Share).ClickAsync();

        await Expect(Page.Locator($"{Share} .done")).ToBeVisibleAsync();
        Assert.Equal(new Uri(new Uri(Fixture.BaseUrl), open).ToString(), await Page.EvaluateAsync<string>("navigator.clipboard.readText()"));

        await SignInTheBrowserAsThePlayerOf(hidden);
        await Open(hidden);
        await GoTo("card");
        await ExpectSlide("card");
        await Expect(Page.Locator(Share)).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task ThePageNamesThePictureWhichAnswersAVisitorOnlyWhileThePlayerIsPublic()
    {
        var open = await ARecapOf(Told);
        var hidden = await ARecapOf(Told, false, "PLAYERTWO", false);

        Assert.Contains($"<meta property=\"og:image\" content=\"https://piuscores.arroweclip.se{open}/Card.png?culture=en-US\"",
            await Client.GetStringAsync(open));
        using var picture = await Client.GetAsync($"{open}/Card.png?culture=ko-KR");
        using var nobodys = await Client.GetAsync($"{hidden}/Card.png");
        await SignInAs(Guid.Parse(hidden.Split('/')[2]));
        using var theirs = await Client.GetAsync($"{hidden}/Card.png");

        Assert.Equal((HttpStatusCode.OK, "image/png"), (picture.StatusCode, picture.Content.Headers.ContentType?.MediaType));
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.OK), (nobodys.StatusCode, theirs.StatusCode));
    }
}
