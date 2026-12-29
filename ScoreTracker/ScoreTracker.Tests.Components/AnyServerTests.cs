using System.Globalization;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Security;
using Xunit;

namespace ScoreTracker.Tests.Components;

[CollectionDefinition(nameof(AnyServerTests), DisableParallelization = true)]
[Collection(nameof(AnyServerTests))]
public sealed class AnyServerTests : IAsyncLifetime
{
    private readonly WebApplication _site;

    public AnyServerTests()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = ["--urls=http://127.0.0.1:0", "--ForwardedHeaders_Enabled=true"]
        });
        builder.Logging.ClearProviders();
        builder.Services.AddWhatIisDoesOnWindows();
        _site = builder.Build();
        _site.UseResponseCompression();
        _site.MapGet("/who", (HttpContext context) => $"{context.Request.Scheme} {SearchLimit.WhoAsks(context)}");
        _site.MapGet("/page", () => Results.Text(new string('a', 10_000), "text/html"));
    }

    public Task InitializeAsync() => _site.StartAsync();

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private async Task<HttpResponseMessage> AskThroughAzure(string address, string canRead = "identity")
    {
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, _site.Urls.First() + address);
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "198.51.100.4, 203.0.113.7:51234");
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(canRead));
        return await http.SendAsync(request);
    }

    [Fact]
    public async Task HttpsThatEndsInFrontOfTheSiteIsStillHttpsAndAMadeUpAddressStillDoesNotCount()
    {
        using var answer = await AskThroughAzure("/who");

        Assert.Equal("https address:203.0.113.7", await answer.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task APageIsSentSmall()
    {
        using var answer = await AskThroughAzure("/page", "br");

        Assert.Equal(["br"], answer.Content.Headers.ContentEncoding);
        Assert.InRange((await answer.Content.ReadAsByteArrayAsync()).Length, 1, 1_000);
    }

    [Fact]
    public void WorkNobodyAskedForIsDoneInEnglishWhateverTheServerSpeaks()
    {
        var (format, words) = (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture);
        try
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

            AnyServer.SpeaksEnglishByDefault();

            var spoken = "";
            var work = new Thread(() => spoken = $"{CultureInfo.CurrentCulture} {CultureInfo.CurrentUICulture}");
            work.Start();
            work.Join();
            Assert.Equal("en-US en-US", spoken);
        }
        finally
        {
            (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture) = (format, words);
        }
    }
}
