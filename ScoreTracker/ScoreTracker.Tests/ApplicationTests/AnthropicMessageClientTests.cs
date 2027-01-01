using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Clients;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Records;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class AnthropicMessageClientTests
{
    private const string Schema = """{"type":"object","properties":{"q1":{"type":"string"}},"required":["q1"],"additionalProperties":false}""";

    private int _sent;
    private string? _body;
    private string? _key;
    private Uri? _address;

    private (HttpStatusCode Status, string Body) Answer { get; set; } = (HttpStatusCode.OK, Message("end_turn", """{"type":"thinking","thinking":"","signature":"c2ln"},{"type":"text","text":"{\"q1\":\"119\"}"}"""));

    private static string Message(string stopReason, string content) =>
        $$$"""{"id":"msg_1","type":"message","role":"assistant","model":"claude-opus-5-6","content":[{{{content}}}],"stop_reason":"{{{stopReason}}}","stop_sequence":null,"usage":{"input_tokens":120,"output_tokens":40,"cache_creation_input_tokens":0,"cache_read_input_tokens":0}}""";

    private AnthropicMessageClient Client(string key = "an-example") => new(Options.Create(new ClaudeApiConfiguration { ApiKey = key }), new HttpClient(new StandIn(this)));

    private Task<LanguageModelResponse> AskAsync() => Client().Complete(new LanguageModelRequest("claude-opus-5-6", "Settle it.", "{}", Schema), CancellationToken.None);

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task ItAsksOnceWithTheSchemaAndNothingTheModelRefuses()
    {
        var answer = await AskAsync();

        Assert.Equal(("{\"q1\":\"119\"}", "claude-opus-5-6", new LanguageModelUsage(120, 40)), (answer.Text, answer.ModelId, answer.Usage));
        Assert.Equal((1, "api.anthropic.com", "/v1/messages", "an-example"), (_sent, _address!.Host, _address.AbsolutePath, _key));
        using var body = JsonDocument.Parse(_body!);
        Assert.Equal(["max_tokens", "messages", "model", "output_config", "system"], body.RootElement.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal("claude-opus-5-6", body.RootElement.GetProperty("model").GetString());
        var format = body.RootElement.GetProperty("output_config").GetProperty("format");
        Assert.Equal(("json_schema", "[\"q1\"]"), (format.GetProperty("type").GetString(), format.GetProperty("schema").GetProperty("required").GetRawText()));
    }

    [Theory]
    [Trait("Verifies", "PATCH-011")]
    [InlineData("refusal")]
    [InlineData("max_tokens")]
    [InlineData("schema_enforcement_failed")]
    public async Task AnAnswerThatWasStoppedIsNone(string stopReason)
    {
        Answer = (HttpStatusCode.OK, Message(stopReason, """{"type":"text","text":"{\"q1\":\"11"}"""));

        var stopped = await Assert.ThrowsAsync<InvalidOperationException>(AskAsync);

        Assert.Contains(stopReason, stopped.Message);
        Assert.Equal(1, _sent);
    }

    [Theory]
    [Trait("Verifies", "PATCH-011")]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData((HttpStatusCode)529)]
    public async Task ACallThatFailsIsNeverSentAgain(HttpStatusCode status)
    {
        Answer = (status, """{"type":"error","error":{"type":"overloaded_error","message":"Overloaded"}}""");

        await Assert.ThrowsAnyAsync<Exception>(AskAsync);

        Assert.Equal(1, _sent);
    }

    [Theory]
    [Trait("Verifies", "PATCH-011")]
    [InlineData("")]
    [InlineData("  ")]
    public async Task WithoutAKeyNothingCanBeSent(string key)
    {
        var client = Client(key);

        Assert.False(client.IsConfigured);
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Complete(new LanguageModelRequest("claude-opus-5-6", "", ""), CancellationToken.None));
        Assert.Equal(0, _sent);
    }

    private sealed class StandIn(AnthropicMessageClientTests test) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            test._sent++;
            (test._address, test._key, test._body) = (request.RequestUri, request.Headers.GetValues("x-api-key").Single(), await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(test.Answer.Status) { Content = new StringContent(test.Answer.Body, Encoding.UTF8, "application/json"), RequestMessage = request };
        }
    }
}
