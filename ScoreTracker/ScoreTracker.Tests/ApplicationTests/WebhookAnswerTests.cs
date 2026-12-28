using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Wiring;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class WebhookAnswerTests
{
    private const string Secret = "vfy_a-made-up-answer";
    private const int AFewBuffers = 64 * 1024;

    private static readonly Uri Hook = new("https://tool.example/piu");

    private sealed class Answer(string start, int breaksAfter = int.MaxValue) : Stream
    {
        private readonly byte[] _start = Encoding.UTF8.GetBytes(start);

        public int Given { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => Given; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (Given >= breaksAfter) throw new IOException("The line went dead.");
            for (var i = 0; i < count; i++, Given++) buffer[offset + i] = Given < _start.Length ? _start[Given] : (byte)'x';
            return count;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class Server(HttpStatusCode status, Stream body, string? contentType) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = new StreamContent(body);
            if (contentType != null) content.Headers.TryAddWithoutValidation("Content-Type", contentType);
            return Task.FromResult(new HttpResponseMessage(status) { Content = content });
        }
    }

    private static WebhookDeliveryClient ThatAnswers(HttpStatusCode status, Stream body, string? contentType = null) => new(new HttpClient(new Server(status, body, contentType)), Options.Create(new CommunityToolsConfiguration()));

    private static Task<WebhookDeliveryOutcome> Deliver(HttpStatusCode status, Stream body) => ThatAnswers(status, body).Post(Hook, "{}", "d-1", null, null, CancellationToken.None);

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task OfAnAnswerWithoutAnEndOnlyItsStartIsRead()
    {
        var body = new Answer("nope ");

        var outcome = await Deliver(HttpStatusCode.InternalServerError, body);

        Assert.Equal((WebhookFailureReason.ServerError, 500), (outcome.Reason, outcome.StatusCode));
        Assert.Equal("nope " + new string('x', 495), outcome.RemoteBodySnippet);
        Assert.InRange(body.Given, 500, AFewBuffers);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task WhatComesWithAnAnswerThatItGotThroughIsNotReadAtAll()
    {
        var body = new Answer("");

        var outcome = await Deliver(HttpStatusCode.OK, body);

        Assert.True(outcome.Succeeded);
        Assert.Equal(0, body.Given);
    }

    [Theory]
    [Trait("Verifies", "HOOKS-012")]
    [InlineData($"\"{Secret}\" ", true)]
    [InlineData("no secret here ", false)]
    public async Task AVerificationReadsNoMoreThanTheStartEither(string start, bool passes)
    {
        var body = new Answer(start);

        var outcome = await ThatAnswers(HttpStatusCode.OK, body).Verify(Hook, WebhookSecrets.HashOf(Secret), null, null, CancellationToken.None);

        Assert.Equal(passes, outcome.Succeeded);
        Assert.InRange(body.Given, 500, AFewBuffers);
    }

    [Theory]
    [Trait("Verifies", "HOOKS-012")]
    [InlineData("text/plain; charset=utf-7")]
    [InlineData("text/plain; charset=made-up")]
    [InlineData("text/plain; charset=\"utf-8\"")]
    [InlineData("nonsense")]
    public async Task AnyNameForItsLettersIsReadAsTheUsualOnes(string contentType)
    {
        var outcome = await ThatAnswers(HttpStatusCode.OK, new Answer($"\"{Secret}\""), contentType).Verify(Hook, WebhookSecrets.HashOf(Secret), null, null, CancellationToken.None);

        Assert.True(outcome.Succeeded);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    [Trait("Verifies", "HOOKS-012")]
    public async Task AnAnswerThatBreaksOffIsAnInvalidResponse()
    {
        var delivered = await Deliver(HttpStatusCode.BadGateway, new Answer("", breaksAfter: 0));
        var verified = await ThatAnswers(HttpStatusCode.OK, new Answer("", breaksAfter: 0)).Verify(Hook, WebhookSecrets.HashOf(Secret), null, null, CancellationToken.None);

        Assert.Equal((WebhookFailureReason.InvalidResponse, WebhookFailureReason.InvalidResponse), (delivered.Reason, verified.Reason));
    }
}
