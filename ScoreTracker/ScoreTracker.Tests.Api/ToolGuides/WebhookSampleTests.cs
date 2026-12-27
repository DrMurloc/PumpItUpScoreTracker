using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Tests.Api.ToolGuides.ReceivingServer;
using ScoreTracker.Web.Services.ToolCode;

namespace ScoreTracker.Tests.Api.ToolGuides;

public sealed class WebhookSampleTests : IAsyncLifetime
{
    private const string HeaderValue = "a-made-up-header-value";
    private const string AnswerThatProvesIt = "a-made-up-answer";
    private const string Rest = "/api/v2/players/3f6e8a1b-0040-4a7b-9d20-5c1e00000040/scores?mix=Phoenix2&recordedAfter=2026-12-26T00:00:00Z";

    private static readonly JsonSerializerOptions AsItIsSent = new(JsonSerializerDefaults.Web);

    private readonly SavedScores _saved = new();
    private readonly WebApplication _server;
    private HttpClient _piuScores = null!;

    public WebhookSampleTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new SetOnTheToolsPage(HeaderValue, AnswerThatProvesIt)).AddSingleton(new HandledIds()).AddSingleton(_saved);
        builder.Services.AddControllers().ConfigureApplicationPartManager(manager =>
        {
            manager.ApplicationParts.Clear();
            manager.ApplicationParts.Add(new AssemblyPart(typeof(PiuScoresController).Assembly));
        });
        _server = builder.Build();
        _server.MapControllers();
    }

    public async Task InitializeAsync()
    {
        await _server.StartAsync();
        _piuScores = new HttpClient { BaseAddress = new Uri(_server.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        _piuScores.Dispose();
        await _server.DisposeAsync();
    }

    private async Task<(HttpStatusCode Code, string Body)> PostAsync(string body, string? deliveryId = null, string? header = HeaderValue)
    {
        using var call = new HttpRequestMessage(HttpMethod.Post, "/hooks/piu");
        call.Content = new StringContent(body, Encoding.UTF8, "application/json");
        if (deliveryId != null) call.Headers.TryAddWithoutValidation(WebhookContract.DeliveryIdHeader, deliveryId);
        if (header != null) call.Headers.TryAddWithoutValidation(WebhookContract.OutboundHeader, header);
        using var answer = await _piuScores.SendAsync(call);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
    }

    private static DeliveryPayload ADelivery(int changes, string id = "d-1") => new(id, DeliveryPayload.CurrentSchemaVersion, DateTimeOffset.UnixEpoch, false,
        new DeliveryPayload.PlayerBlock("Phoenix2", "phoenix", Guid.NewGuid(), "NIGHTJAR", null), null,
        Enumerable.Range(0, changes).Select(_ => new DeliveryPayload.Change(Guid.NewGuid(), true, null, 951300, null, null, "SuperbGame", false)).ToArray(), null);

    private async Task<HttpStatusCode> DeliverAsync(DeliveryPayload delivery) => (await PostAsync(JsonSerializer.Serialize(delivery, AsItIsSent), delivery.DeliveryId)).Code;

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public async Task ItIsTheTextThePageAndTheGuidePrint()
    {
        var compiled = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ToolGuides", "ReceivingServer", "PiuScoresController.cs.txt"));

        var sample = CodeSamples.ThatReceives(SampleLanguage.CSharp, new CodeValues("https://piu.example", "", "Phoenix2", "/hooks/piu"));
        Assert.Equal(sample, compiled.ReplaceLineEndings("\n").Split($"namespace {typeof(PiuScoresController).Namespace};\n\n")[1].TrimEnd('\n'));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    [Trait("Verifies", "HOOKS-011")]
    public async Task TheVerificationCallHasNoDeliveryIdAndIsAnsweredWithTheSecret()
    {
        Assert.Equal((HttpStatusCode.OK, AnswerThatProvesIt), await PostAsync("""{"type":"url_verification"}"""));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-024")]
    [InlineData(null)]
    [InlineData("something else")]
    public async Task ACallWithoutTheHeaderIsTurnedAway(string? header)
    {
        var (code, body) = await PostAsync("""{"type":"url_verification"}""", header: header);
        Assert.Equal(HttpStatusCode.Unauthorized, code);
        Assert.DoesNotContain(AnswerThatProvesIt, body);

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync(JsonSerializer.Serialize(ADelivery(1), AsItIsSent), "d-1", header)).Code);
        Assert.Empty(_saved.Charts);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public async Task ATestSavesNothing()
    {
        Assert.Equal(HttpStatusCode.OK, await DeliverAsync(ADelivery(10) with { Test = true }));

        Assert.Empty(_saved.Charts);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public async Task AFullDeliverySavesItsHundredAndNotesWhereTheRestIs()
    {
        var delivery = ADelivery(100) with { Next = Rest };

        Assert.Equal(HttpStatusCode.OK, await DeliverAsync(delivery));

        Assert.Equal(delivery.Changes.Select(change => change.ChartId), _saved.Charts);
        Assert.Equal([Rest], _saved.AskLater);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public async Task OneThatFailedHalfwayIsSavedWhenItComesAgain()
    {
        var delivery = ADelivery(5);
        _saved.BreaksAfter = 3;
        Assert.Equal(HttpStatusCode.InternalServerError, await DeliverAsync(delivery));

        _saved.BreaksAfter = null;
        Assert.Equal(HttpStatusCode.OK, await DeliverAsync(delivery));

        Assert.Equal(delivery.Changes.Select(change => change.ChartId).Order(), _saved.Charts.Distinct().Order());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public async Task ARepeatIsAnsweredAndNotSavedAgain()
    {
        var delivery = ADelivery(5);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await DeliverAsync(delivery), await DeliverAsync(delivery)));
        Assert.Equal(5, _saved.Charts.Count);

        Assert.Equal(HttpStatusCode.OK, await DeliverAsync(ADelivery(2, "d-2")));
        Assert.Equal(7, _saved.Charts.Count);
    }
}
