using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolKeysAndCodeTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture)
{
    private const string CutFromTheAddress = "not-for-you";
    private const string WhatTheServerChecks = "what-the-server-checks";
    private const string WhatItAnswers = "what-it-answers";
    private const int TooSoonToAnswer = 400;

    private static readonly string Keys = $"{Address}/api";
    private static readonly string Code = $"{Address}/code";
    private static readonly string Guide = $"{Address}/guide?in=python";

    private ILocator NewKey => Page.Locator(".tk-once pre").First;

    private ILocator Question => Page.GetByRole(AriaRole.Dialog, new PageGetByRoleOptions { Name = "Leave without this key?" });

    private ILocator ItsLine => Picture.Locator(".strand").Filter(new LocatorFilterOptions { HasText = "nightly-sync" });

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    private ILocator Link(string name) => Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = name, Exact = true });

    private async Task<string> MakeAKeyAsync()
    {
        await Page.GetByLabel("Key name").FillAsync("nightly-sync");
        await Button("Create key").ClickAsync();
        await Expect(NewKey).ToHaveTextAsync(new Regex("^piu_scores_live_[0-9a-f]{64}$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await Page.WaitForFunctionAsync("() => !dispatchEvent(new Event('beforeunload', { cancelable: true }))");
        return await NewKey.InnerTextAsync();
    }

    private async Task<HttpStatusCode> AskTheApiWithAsync(string key)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var answer = await client.GetAsync($"{Fixture.BaseUrl}/api/v2/mixes");
        return answer.StatusCode;
    }

    private async Task SendingAsync(string address)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"""
            UPDATE [scores].[Tool] SET [WebhookMode] = 'ScorePush', [WebhookUrl] = {address}, [WebhookUrlVerifiedAt] = SYSDATETIMEOFFSET(),
                [OutboundHeaderName] = 'X-PIU-Scores-Token', [OutboundHeaderValue] = {WhatTheServerChecks}, [WebhookVerificationSecretHash] = {WhatItAnswers}
            """);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-020")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task ANewKeyStaysWhileTheMakerLooksAroundAndLeavingTheToolAsks(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await OpenAsync(Address);
        await PressAsync("production");
        await Expect(Page.GetByText("The keys it asks with")).ToBeFocusedAsync();
        var key = await MakeAKeyAsync();
        await Expect(ItsLine).ToContainTextAsync("Not saved yet");

        await PressAsync("Invite links");
        await Expect(Page.GetByText("How players come in")).ToBeFocusedAsync();
        await Expect(NewKey).ToHaveCountAsync(0);
        await ItsLine.ClickAsync();
        await Expect(NewKey).ToHaveTextAsync(key);
        await IsTheSamePicture();

        await PressAsync("Invite links");
        await Expect(NewKey).ToHaveCountAsync(0);
        await Link("Community Tools").First.ClickAsync();
        await Expect(Question).ToBeVisibleAsync();
        await Question.GetByText("Back to the key").ClickAsync();
        await Expect(Question).ToBeHiddenAsync();
        await Expect(NewKey).ToHaveTextAsync(key);
        await IsAt(Keys);
        await IsTheSamePicture();

        await Link("Community Tools").First.ClickAsync();
        await Expect(Question).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Question).ToBeHiddenAsync();
        await Expect(NewKey).ToHaveTextAsync(key);

        await Link("Community Tools").First.ClickAsync();
        await Question.GetByText("Leave", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
        await IsAt("/CommunityTools");
        await OpenAsync(Keys);
        await Expect(ItsLine).ToContainTextAsync("Never used");
        await Expect(NewKey).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    [Trait("Verifies", "CONSOLE-021")]
    [Trait("Verifies", "APIAUTH-004")]
    public async Task ASavedKeyIsGoneFromThePageAndARevokedOneIsTurnedAwayAtOnce()
    {
        await OpenAsync(Keys);
        var key = await MakeAKeyAsync();

        await Button("I’ve saved it").ClickAsync();
        await Expect(NewKey).ToHaveCountAsync(0);
        await Expect(Page.GetByText("both places are taken")).ToBeVisibleAsync();
        Assert.DoesNotContain(key, await Page.ContentAsync());
        Assert.DoesNotContain(key, await Page.EvaluateAsync<string>("() => JSON.stringify([{ ...localStorage }, { ...sessionStorage }, document.cookie, history.state, location.href])"));
        Assert.Equal(HttpStatusCode.OK, await AskTheApiWithAsync(key));

        var row = Page.Locator(".tk-keys .piu-listrow").Filter(new LocatorFilterOptions { HasText = "nightly-sync" });
        await row.GetByText("Revoke", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
        await Expect(row.GetByText("Revoke nightly-sync?")).ToBeVisibleAsync();
        await Expect(row.Locator("[data-no]")).ToBeFocusedAsync();
        await Page.EvaluateAsync("() => { window.asked = performance.now(); }");
        await Page.WaitForFunctionAsync("soon => performance.now() - window.asked > soon", TooSoonToAnswer);
        await row.Locator("[data-yes]").ClickAsync();

        await Expect(row).ToHaveCountAsync(0);
        await Expect(ItsLine).ToHaveCountAsync(0);
        Assert.Equal(HttpStatusCode.Unauthorized, await AskTheApiWithAsync(key));
        await Expect(Page.GetByText("Create another key")).ToBeVisibleAsync();

        await Link("Community Tools").First.ClickAsync();
        await IsAt("/CommunityTools");
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task AReloadAsksTheBrowsersWayAndLosesANewKey()
    {
        var asked = new List<string>();
        Page.Dialog += (_, question) =>
        {
            asked.Add(question.Type);
            _ = question.AcceptAsync();
        };
        await OpenAsync(Keys);
        await Page.ReloadAsync();
        Assert.Empty(asked);
        await MakeAKeyAsync();

        await Page.ReloadAsync();

        Assert.Equal([DialogType.BeforeUnload], asked);
        await Expect(ItsLine).ToContainTextAsync("Never used");
        await Expect(NewKey).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task TheGuideAndTheSchemaAreSavedAndNoSecretOfTheToolIsInTheGuide()
    {
        await SendingAsync($"https://{CutFromTheAddress}:{CutFromTheAddress}@hooks.almanac.example/piu?key={CutFromTheAddress}#{CutFromTheAddress}");
        await OpenAsync(Keys);
        var key = await MakeAKeyAsync();
        await PressAsync("Code for it");
        await Page.Locator(".tk-sample .piu-seg label").Filter(new LocatorFilterOptions { HasText = "Python" }).First.ClickAsync();
        await Expect(Page.GetByText("with examples in Python.")).ToBeVisibleAsync();

        var guide = await Page.RunAndWaitForDownloadAsync(() => Link("Download the guide").ClickAsync());
        var schema = await Page.RunAndWaitForDownloadAsync(() => Link("Download the schema").ClickAsync());

        Assert.Equal(("arrow-almanac-piu-scores.md", "piu-scores-openapi.json"), (guide.SuggestedFilename, schema.SuggestedFilename));
        var words = await File.ReadAllTextAsync(await guide.PathAsync());
        Assert.Contains($"- **Keys:** nightly-sync (…{key[^4..]}, expires ", words);
        Assert.Contains("- **Deliveries:** Score Push to `https://hooks.almanac.example/piu`, verified", words);
        Assert.Contains("## A start in Python", words);
        Assert.Contains("**`/api/v2/players/{playerId}/scores`**", words);
        Assert.All(new[] { key, key[^12..], CutFromTheAddress, WhatTheServerChecks, WhatItAnswers }, secret => Assert.DoesNotContain(secret, words));
        Assert.Equal(await Page.EvaluateAsync<string>("() => fetch('/swagger/v1/swagger.json').then(answer => answer.text())"), await File.ReadAllTextAsync(await schema.PathAsync()));
        await Expect(Question).ToBeHiddenAsync();
        await IsAt(Code);
        await IsTheSamePicture();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task OnlyItsMakerGetsTheGuideAndEverybodyElseAnAddressNoPageHas()
    {
        Assert.Equal((200, true), await GuideAsync(Guide));

        await SignInAsSomebodyElseAsync();
        Assert.Equal((404, false), await GuideAsync(Guide));
        Assert.Equal((404, false), await GuideAsync($"/Developers/{Guid.NewGuid()}/guide"));
        Assert.Equal((404, false), await GuideAsync($"{Address}/no-such-page"));

        await Browser.ClearCookiesAsync();
        Assert.Equal((404, false), await GuideAsync(Guide));
    }

    private async Task<(int Code, bool IsTheGuide)> GuideAsync(string address)
    {
        var answer = await Page.APIRequest.GetAsync(address);
        var body = await answer.TextAsync();
        var isTheGuide = body.StartsWith("# Arrow Almanac", StringComparison.Ordinal);
        Assert.True(isTheGuide || (body.Contains("nf-miss") && !body.Contains("Almanac")), $"{address} answered {answer.Status} with neither the guide nor the page for addresses nobody has.");
        return (answer.Status, isTheGuide);
    }

    private async Task SignInAsSomebodyElseAsync()
    {
        var other = await Fixture.Seed.SeedUserAsync("LAPWING");
        await Page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", other.ToString());
    }
}
