using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Support;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolDeliveriesTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture), IDisposable
{
    private const string Verified = "https://203.0.113.7/piu";
    private const string Another = "https://203.0.113.8/piu";
    private const int LongerThanAServerMayTake = 20_000;
    private const string HeaderValue = "a-made-up-header-value";

    private static readonly string Deliveries = $"{Address}/webhooks";

    private readonly WireMockServer _maker = WireMockServer.Start();

    private ILocator Bar => Page.Locator(".piu-savebar");

    private ILocator Sent => Page.Locator(".tp-sent li");

    private ILocator Header => Page.GetByLabel("The header your server checks");

    private ILocator ServerAddress => Page.GetByLabel("Your server’s address");

    private ILocator Answer => Page.GetByLabel("The secret your server answers with");

    private ILocator Proof => Page.Locator("#verify .tp-fact b");

    private CommunityToolsConfiguration Configuration => Fixture.Site.GetRequiredService<IOptions<CommunityToolsConfiguration>>().Value;

    public void Dispose()
    {
        Configuration.AllowPrivateWebhookTargets = false;
        _maker.Stop();
    }

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    private async Task ChangeAsync(FormattableString sql)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync(sql);
    }

    private Task SetItUpAsync(string address = Verified) => ChangeAsync(
        $"UPDATE [scores].[Tool] SET [WebhookMode] = 'ScorePush', [WebhookUrl] = {address}, [WebhookUrlVerifiedAt] = SYSDATETIMEOFFSET(), [WebhookVerificationSecretHash] = 'made-up'");

    private Task ItSentAsync(string status, string reason, int? answer, int minutesAgo) => ChangeAsync($"""
        INSERT INTO [scores].[WebhookDelivery] ([Id], [ToolId], [UserId], [MixId], [Mode], [DeliveryId], [QueuedAt], [Attempt], [Status], [RemoteStatusCode], [FailureReason], [IsTest])
        VALUES (NEWID(), {Tool}, {Maker}, {MixIds.For(MixEnum.Phoenix2)}, 'ScorePush', 'd-made-up', DATEADD(minute, -{minutesAgo}, SYSDATETIMEOFFSET()), 1, {status}, {answer}, {reason}, 0)
        """);

    private sealed record Stored(string? Address, bool IsVerified, bool HasHeader, string? SecretHash);

    private async Task<Stored> StoredAsync()
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        return await context.Database.SqlQuery<Stored>($"""
            SELECT [WebhookUrl] AS [Address], CAST(IIF([WebhookUrlVerifiedAt] IS NULL, 0, 1) AS bit) AS [IsVerified], CAST(IIF([OutboundHeaderValue] IS NULL, 0, 1) AS bit) AS [HasHeader],
                [WebhookVerificationSecretHash] AS [SecretHash] FROM [scores].[Tool]
            """).SingleAsync();
    }

    private Task<string> EverythingTheBrowserHoldsAsync() => Page.EvaluateAsync<string>("""
        () => [document.documentElement.outerHTML, ...[...document.querySelectorAll('input, textarea')].map(box => box.value),
            JSON.stringify(localStorage), JSON.stringify(sessionStorage), document.cookie, location.href, JSON.stringify(history.state)].join('\n')
        """);

    private async Task ServerAnswersAsync(string body)
    {
        _maker.Given(Request.Create().WithPath("/piu").UsingPost()).RespondWith(Response.Create().WithStatusCode(200).WithBody(body));
        using var itsSlowFirstAnswer = new HttpClient();
        using var answer = await itsSlowFirstAnswer.PostAsync($"{_maker.Urls[0]}/piu", new StringContent("{}"));
        _maker.ResetLogEntries();
    }

    [Fact]
    [Trait("Verifies", "PGSESS-009")]
    public async Task ASessionIsHandedOverOnceWhateverTheServerAnswers()
    {
        Configuration.AllowPrivateWebhookTargets = true;
        _maker.Given(Request.Create().UsingAnyMethod()).RespondWith(Response.Create().WithStatusCode(503));
        await SetItUpAsync($"{_maker.Urls[0]}/piu");
        await ChangeAsync($"""
            UPDATE [scores].[Tool] SET [WebhookMode] = 'PiuGameSession';
            INSERT INTO [scores].[ToolShare] ([Id], [ToolId], [UserId], [Source], [GrantedAt]) VALUES (NEWID(), {Tool}, {Maker}, 'Direct', SYSDATETIMEOFFSET());
            """);

        await using var scope = Fixture.Site.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISessionDeliveryClient>().DeliverSession(Maker, MixEnum.Phoenix2, RedactedString.From("made-up"), "NIGHTJAR#7");

        Assert.Single(_maker.LogEntries);
    }

    [Theory]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-011")]
    [Trait("Verifies", "HOOKS-013")]
    [Trait("Verifies", "HOOKS-015")]
    [InlineData(1280, 820, false)]
    [InlineData(390, 844, true)]
    public async Task AServerIsSetUpVerifiedAndTested(int width, int height, bool isSavedByEnter)
    {
        Configuration.AllowPrivateWebhookTargets = true;
        await Page.SetViewportSizeAsync(width, height);
        await OpenAsync(Address);
        await PressAsync("Deliveries");
        await Expect(Page.GetByText("What PIU Scores sends")).ToBeFocusedAsync();
        await Expect(ServerAddress).ToHaveCountAsync(0);

        await Page.Locator(".piu-card-choice").Filter(new LocatorFilterOptions { HasText = "Score Push" }).ClickAsync();
        await Header.FillAsync(HeaderValue);
        await ServerAddress.FillAsync($"{_maker.Urls[0]}/piu");
        await Button("Generate one").ClickAsync();
        await Expect(Page.Locator(".tp-steps .piu-code code")).ToContainTextAsync("vfy_");
        var answer = await Page.Locator(".tp-steps .piu-code code").TextContentAsync();
        await Expect(Answer).ToHaveValueAsync(answer!);
        if (isSavedByEnter) await ServerAddress.PressAsync("Enter");
        else await Button("Save").ClickAsync();

        await Expect(Button("Verify")).ToBeFocusedAsync();
        await Expect(Button("Verify")).ToBeInViewportAsync();
        await Expect(Proof).ToContainTextAsync("Not verified — nothing is being sent");
        await Expect(Page.Locator(".tp-kept > .piu-tag")).ToHaveTextAsync(["Set", "Set"]);
        await IsTheSamePicture();
        Assert.Empty(_maker.LogEntries);
        var held = await EverythingTheBrowserHoldsAsync();
        await Page.ReloadAsync();
        await Expect(Button("Verify")).ToBeVisibleAsync();
        held += await EverythingTheBrowserHoldsAsync();
        Assert.DoesNotContain(answer!, held);
        Assert.DoesNotContain(HeaderValue, held);

        await ServerAnswersAsync(answer!);
        await Button("Verify").ClickAsync();
        await Expect(Proof).ToContainTextAsync("Verified — deliveries are on.", new LocatorAssertionsToContainTextOptions { Timeout = LongerThanAServerMayTake });
        await Button("Send a test").ClickAsync();
        await Expect(Page.Locator(".piu-toast:not([data-gone])")).ToContainTextAsync($"Test sent to {new Uri(_maker.Urls[0]).Authority}. What came back is in the list.",
            new LocatorAssertionsToContainTextOptions { Timeout = LongerThanAServerMayTake });
        await Expect(Sent).ToHaveCountAsync(1);
        await Expect(Sent).ToContainTextAsync("Delivered");

        var got = _maker.LogEntries.Select(entry => entry.RequestMessage!).ToArray();
        Assert.Equal(2, got.Length);
        Assert.Contains("url_verification", got[0].Body);
        Assert.Contains("\"test\":true", got[1].Body);
        Assert.All(got, request => Assert.Equal(HeaderValue, Assert.Single(request.Headers!["X-PIU-Scores-Token"])));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-005")]
    [Trait("Verifies", "HOOKS-009")]
    public async Task ARefusedAddressKeepsTheHeaderThatWasSavedBeforeIt()
    {
        await SetItUpAsync();
        await OpenAsync(Deliveries);
        await Header.FillAsync(HeaderValue);
        await ServerAddress.FillAsync($"{_maker.Urls[0]}/piu");
        await Expect(Page.GetByText("Once you save this, nothing is sent until the new address is verified.")).ToBeVisibleAsync();

        await Button("Save").ClickAsync();

        await Expect(Page.GetByText("That address is on a private network, so PIU Scores won’t deliver to it.")).ToBeVisibleAsync();
        await Expect(Bar.Locator(".words")).ToContainTextAsync("1 thing to fix");
        await Expect(Header).ToHaveValueAsync("");
        await Expect(Page.Locator(".tp-kept").First.Locator(".piu-tag")).ToHaveTextAsync("Set");
        Assert.Equal(new Stored(Verified, true, true, "made-up"), await StoredAsync());

        await Bar.Locator("[data-undo]").ClickAsync();
        await Expect(ServerAddress).ToHaveValueAsync(Verified);
        await Expect(Bar.Locator(".in")).ToBeHiddenAsync();
        Assert.Empty(_maker.LogEntries);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-013")]
    public async Task LeavingRightAfterSaveLeavesNothingToSendToAnAddressThatIsNotVerified()
    {
        await SetItUpAsync();
        await OpenAsync(Deliveries);
        Page.Dialog += async (_, question) => await question.AcceptAsync();
        await Header.FillAsync(HeaderValue);
        await ServerAddress.FillAsync(Another);
        await Answer.FillAsync("a-made-up-answer");
        await Expect(Bar.Locator(".words")).ToContainTextAsync("3 changes");

        await Button("Save").ClickAsync();
        await Page.GotoAsync("/About");
        await OpenAsync(Deliveries);

        var shown = (Address: await ServerAddress.InputValueAsync(), IsVerified: !(await Proof.TextContentAsync())!.Contains("Not verified"));
        var stored = await StoredAsync();
        Assert.Equal((stored.Address, stored.IsVerified), shown);
        Assert.True(!stored.IsVerified || stored is { Address: Verified, SecretHash: "made-up" }, stored.ToString());
    }

    [Theory]
    [Trait("Verifies", "HOOKS-018")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task SeeThemLeadsToTheFailedOnesAndTheLineToAllOfThem(int width, int height)
    {
        await SetItUpAsync();
        await ItSentAsync("Failed", "ServerError", 500, 1);
        await ItSentAsync("Succeeded", "None", 200, 2);
        await ItSentAsync("Abandoned", "Timeout", null, 3);
        await Page.SetViewportSizeAsync(width, height);
        await OpenAsync(Address);

        await Page.Locator(".tp-needs").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "See them" }).ClickAsync();
        await IsAt($"{Deliveries}#failed");
        await Expect(Sent.Locator("span")).ToHaveTextAsync(["Your server answered", "No answer in 10 seconds"]);
        await IsTheSamePicture();

        await Page.Locator(".tp-sent .piu-seg label").Filter(new LocatorFilterOptions { HasText = "All" }).ClickAsync();
        await Expect(Sent).ToHaveCountAsync(3);
        await Page.ReloadAsync();
        await Expect(Sent).ToHaveCountAsync(2);

        await PressAsync("Score Push");
        await IsAt(Deliveries);
        await Expect(Sent).ToHaveCountAsync(3);
        await Page.GoBackAsync();
        await Expect(Sent).ToHaveCountAsync(2);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-014")]
    public async Task AnotherLineAsksWhileSomethingIsNotSavedAndAnOlderMixGoesOnceItIsSaved()
    {
        await SetItUpAsync();
        await ChangeAsync($"INSERT INTO [scores].[ToolMixSubscription] ([Id], [ToolId], [MixId]) VALUES (NEWID(), {Tool}, {MixIds.For(MixEnum.Prime2)})");
        await OpenAsync(Deliveries);
        var chips = Page.Locator(".piu-chip");
        await Expect(chips).ToHaveTextAsync(["Phoenix 2", "Rise", "Rise Arcade", "Phoenix", "Prime 2"]);

        await chips.Filter(new LocatorFilterOptions { HasText = "Prime 2" }).ClickAsync();
        await PressAsync("Directory");
        await Expect(Bar.GetByText("Leave without saving 1 change?")).ToBeVisibleAsync();
        await Bar.Locator("[data-stay]").ClickAsync();
        await Expect(Button("Send a test")).ToBeDisabledAsync();
        await Expect(Page.GetByText("Save first. A test goes to what’s saved: 203.0.113.7.")).ToBeVisibleAsync();
        await Button("Save").ClickAsync();

        await Expect(chips).ToHaveCountAsync(4);
        await Expect(Button("Send a test")).ToBeEnabledAsync();
        await Expect(Proof).ToContainTextAsync("Verified");
        Assert.True((await StoredAsync()).IsVerified);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-020")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task ANewKeyIsStillThereAfterALookAtTheDeliveries(int width, int height)
    {
        await SetItUpAsync();
        var asked = new List<string>();
        Page.Dialog += (_, question) =>
        {
            asked.Add(question.Type);
            _ = question.AcceptAsync();
        };
        await Page.SetViewportSizeAsync(width, height);
        await OpenAsync($"{Address}/api");
        await Page.GetByLabel("Key name").FillAsync("nightly-sync");
        await Button("Create key").ClickAsync();
        var newKey = Page.Locator(".tk-once pre").First;
        await Expect(newKey).ToContainTextAsync("piu_scores_live_");
        var key = await newKey.InnerTextAsync();
        await Page.WaitForFunctionAsync("() => !dispatchEvent(new Event('beforeunload', { cancelable: true }))");

        await PressAsync("Score Push");
        await Expect(Page.GetByText("What PIU Scores sends")).ToBeFocusedAsync();
        await Expect(newKey).ToHaveCountAsync(0);
        await PressAsync("nightly-sync");
        await Expect(newKey).ToHaveTextAsync(key);

        await PressAsync("Score Push");
        await ServerAddress.FillAsync(Another);
        await Expect(Bar.Locator(".words")).ToContainTextAsync("1 change");
        await PressAsync("nightly-sync");
        await Expect(Bar.GetByText("Leave without saving 1 change?")).ToBeVisibleAsync();
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(newKey).ToHaveTextAsync(key);

        await Page.GoBackAsync();
        await Expect(ServerAddress).ToHaveValueAsync(Verified);
        await Page.GoBackAsync();
        await Expect(newKey).ToHaveTextAsync(key);
        await IsTheSamePicture();
        Assert.Empty(asked);
    }
}
