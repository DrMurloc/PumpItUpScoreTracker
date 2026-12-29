using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using ScoreTracker.CommunityTools.Wiring;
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
    private const int LongerThanAServerMayTake = 20_000;
    private const string HeaderValue = "a-made-up-header-value";

    private readonly WireMockServer _maker = WireMockServer.Start();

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
}
