using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Catalog.Wiring;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class YouTubeClientTests
{
    private const string TheKey = "AIzaExampleKeyThatIsNoKey";

    private static readonly DateTimeOffset Since = new(2026, 11, 24, 0, 0, 0, TimeSpan.FromHours(9));

    private readonly List<HttpRequestMessage> _asked = [];

    private Func<Uri, (HttpStatusCode Status, string Body)> Answers { get; set; } = _ => (HttpStatusCode.OK, """{"items":[]}""");

    private YouTubeClient Client(string? key = TheKey) => new(new HttpClient(new Answering(this)), Options.Create(new YouTubeConfiguration { ApiKey = key }));

    private static string Uploads(string? next, params (string Id, DateTimeOffset At)[] videos)
    {
        var items = string.Join(",", videos.Select(video => $$$"""{"contentDetails":{"videoId":"{{{video.Id}}}","videoPublishedAt":"{{{video.At.UtcDateTime:O}}}"}}"""));
        return $$"""{"items":[{{items}}]{{(next == null ? "" : $",\"nextPageToken\":\"{next}\"")}}}""";
    }

    private static string Videos(Uri address)
    {
        var items = address.Query.Split("&id=")[1].Split(',').Select(id => $$$"""{"id":"{{{id}}}","snippet":{"title":"Title of {{{id}}}","description":"Artist : Example"},"contentDetails":{"duration":"PT2M9S"}}""");
        return $$"""{"items":[{{string.Join(",", items)}}]}""";
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    public async Task OnlyTheVideosSinceTheLastUpdateAreReadPageByPage()
    {
        Answers = address => (HttpStatusCode.OK, address.AbsolutePath.EndsWith("/videos") ? Videos(address) : address.Query.Contains("pageToken=two") ? Uploads("three", ("c", Since), ("d", Since.AddSeconds(-1)))
            : address.Query.Contains("pageToken=three") ? Uploads("four", ("e", Since.AddDays(-2))) : Uploads("two", ("a", Since.AddDays(30)), ("b", Since.AddDays(29))));

        var videos = await Client().GetVideos(Since, CancellationToken.None);

        Assert.Equal(["a", "b", "c"], videos.Select(video => video.Id));
        Assert.Equal(("Title of a", "Example", TimeSpan.FromSeconds(129)), (videos[0].Title, videos[0].Artist, videos[0].Length));
        Assert.Equal(5, _asked.Count);
        Assert.All(_asked, request => Assert.DoesNotContain("search", request.RequestUri!.AbsolutePath));
        Assert.Contains("maxResults=50", _asked[0].RequestUri!.Query);
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    public async Task AVideoThatIsListedAndNotToldOfStopsTheStep()
    {
        Answers = address => (HttpStatusCode.OK, address.AbsolutePath.EndsWith("/videos") ? Videos(new Uri(address.ToString().Replace(",b", ""))) : Uploads(null, ("a", Since.AddDays(1)), ("b", Since.AddDays(1))));

        var failed = await Assert.ThrowsAsync<InvalidOperationException>(() => Client().GetVideos(Since, CancellationToken.None));

        Assert.Equal("YouTube lists 2 new videos and told of 1 of them.", failed.Message);
    }

    [Theory]
    [Trait("Verifies", "PATCH-010")]
    [InlineData("UCsomebody", "NEVSISTER")]
    [InlineData("UC1zVbfSZSKz9r2AzF50l9sA", null)]
    public async Task AVideoThatWasTypedIsLookedUpWithTheChannelItIsOn(string channel, string? says)
    {
        Answers = _ => (HttpStatusCode.OK, $$$"""{"items":[{"id":"typed","snippet":{"title":"Undefined","description":"","channelId":"{{{channel}}}","channelTitle":"NEVSISTER"},"contentDetails":{"duration":"PT2M"}}]}""");
        Assert.Equal(("typed", says), ((await Client().GetVideo("typed", CancellationToken.None))!.Id, (await Client().GetVideo("typed", CancellationToken.None))!.Channel));

        Answers = _ => (HttpStatusCode.OK, """{"items":[]}""");
        Assert.Null(await Client().GetVideo("no&body", CancellationToken.None));
        Assert.EndsWith("&id=no%26body", _asked[^1].RequestUri!.Query);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task AReadThatFindsNoEndStopsAtFortyUnits()
    {
        Answers = address => (HttpStatusCode.OK, address.AbsolutePath.EndsWith("/videos") ? Videos(address) : Uploads("more", ("a", Since.AddDays(1))));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Client().GetVideos(Since, CancellationToken.None));

        Assert.Equal(40, _asked.Count);
    }

    [Theory]
    [Trait("Verifies", "PATCH-001")]
    [InlineData(HttpStatusCode.Forbidden, """{"error":{"code":403,"message":"The key AIzaExampleKeyThatIsNoKey may not","errors":[{"reason":"quotaExceeded"}]}}""", "YouTube answered 403, quotaExceeded.")]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"errors":[{"reason":"AIzaExampleKeyThatIsNoKey, badRequest"}]}}""", "YouTube answered 400.")]
    [InlineData(HttpStatusCode.BadGateway, "<html>AIzaExampleKeyThatIsNoKey</html>", "YouTube answered 502.")]
    public async Task TheKeyIsInNoAddressAndInNoErrorWhateverYouTubeAnswers(HttpStatusCode status, string body, string says)
    {
        Answers = _ => (status, body);

        var failed = await Assert.ThrowsAsync<HttpRequestException>(() => Client().GetVideos(Since, CancellationToken.None));

        Assert.Equal(says, failed.Message);
        Assert.DoesNotContain(TheKey, failed.ToString());
        Assert.All(_asked, request => Assert.DoesNotContain(TheKey, request.RequestUri!.ToString()));
        Assert.Equal(TheKey, _asked.Single().Headers.GetValues("x-goog-api-key").Single());
    }

    [Theory]
    [Trait("Verifies", "PATCH-001")]
    [InlineData("AIzaFirst\nSecond")]
    [InlineData("AIzaКлюч")]
    public async Task AKeyThatIsNoneIsNeverToldBack(string key)
    {
        Answers = _ => (HttpStatusCode.Forbidden, "");

        var failed = await Assert.ThrowsAnyAsync<Exception>(() => Client(key).GetVideos(Since, CancellationToken.None));

        Assert.DoesNotContain("AIza", failed.ToString());
    }

    [Theory]
    [Trait("Verifies", "PATCH-001")]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData(" key ", true)]
    public void AKeyOfSpacesIsNoKey(string? key, bool hasOne)
    {
        Assert.Equal(hasOne, Client(key).HasKey);
    }

    private sealed class Answering(YouTubeClientTests test) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            test._asked.Add(request);
            var (status, body) = test.Answers(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json"), RequestMessage = request });
        }
    }
}
