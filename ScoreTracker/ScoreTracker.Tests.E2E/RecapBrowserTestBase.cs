using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

public abstract class RecapBrowserTestBase(E2EAppFixture fixture) : IAsyncLifetime
{
    protected E2EAppFixture Fixture { get; } = fixture;
    protected IBrowserContext Browser { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected IPage Page { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Fixture.ResetDatabaseAsync();
        await SeedAsync();
        Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { BaseAddress = new Uri(Fixture.BaseUrl) };
        Browser = await Fixture.NewBrowserContextAsync();
        Page = await Browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Browser.DisposeAsync();
    }

    protected abstract Task SeedAsync();

    protected async Task<string> ARecapOf(string deck, bool isPublic = true, string name = "PLAYERONE", bool isLive = true)
    {
        if (isLive) await Fixture.Seed.SeedToggleAsync("Recap2026", "Live");
        var player = await Fixture.Seed.SeedUserAsync(name, isPublic);
        await Fixture.Seed.SeedRecapAsync(player, deck);
        return $"/Player/{player}/Recap/2026";
    }

    protected async Task SignInAs(Guid userId)
    {
        using var answer = await Client.PostAsync("/Login/Dev",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["userId"] = userId.ToString() }));
    }

    protected Task SignInTheBrowserAs(Guid userId)
    {
        return SignInAs(userId, Browser);
    }

    protected static async Task SignInAs(Guid userId, IBrowserContext browser)
    {
        var asked = browser.APIRequest.CreateFormData();
        asked.Set("userId", userId.ToString());
        await browser.APIRequest.PostAsync("/Login/Dev", new APIRequestContextOptions { Form = asked, MaxRedirects = 0 });
    }

    protected Task SignInTheBrowserAsThePlayerOf(string recap)
    {
        return SignInTheBrowserAs(Guid.Parse(recap.Split('/')[2]));
    }

    protected Task Open(string recap, int width = 1440, int height = 900)
    {
        return OpenIn(Page, recap, width, height);
    }

    protected static async Task OpenIn(IPage page, string recap, int width, int height)
    {
        await page.SetViewportSizeAsync(width, height);
        await page.GotoAsync(recap);
        await page.WaitForFunctionAsync(
            "(slides => slides.length > 0 && slides.every(s => s.style.contentVisibility === 'visible' && !s.classList.contains('in')))([...document.querySelectorAll('.s')])");
    }

    protected Task GoTo(string slide)
    {
        return Page.EvaluateAsync(
            "slide => document.querySelector('.deck').scrollTo({ top: document.querySelector('.s.' + slide).offsetTop, behavior: 'instant' })",
            slide);
    }

    protected Task ExpectSlide(string slide)
    {
        return ExpectToRest(slide, "Math.abs(slide.getBoundingClientRect().top) < 3");
    }

    protected Task ExpectTheFootOf(string slide)
    {
        return ExpectToRest(slide, "Math.abs(slide.getBoundingClientRect().bottom - innerHeight) < 3");
    }

    private async Task ExpectToRest(string name, string isInPlace)
    {
        const string marked = "[...document.querySelectorAll('.s')][[...document.querySelectorAll('.life i')].findIndex(bar => bar.className === 'at')]";
        try
        {
            await Page.WaitForFunctionAsync(
                $$"""name => { const slide = document.querySelector('.s.' + name); return slide === {{marked}} && {{isInPlace}}; }""", name);
        }
        catch (TimeoutException)
        {
            Assert.Fail($"expected to rest on {name}, but the page says it is on \"{await Page.EvaluateAsync<string>($"{marked}?.className")}\", {await Page.EvaluateAsync<double>("document.querySelector('.deck').scrollTop / innerHeight")} screens down");
        }
    }
}
