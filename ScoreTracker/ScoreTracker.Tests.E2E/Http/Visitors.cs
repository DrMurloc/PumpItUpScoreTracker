using System.Net;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Http;

internal static class Visitors
{
    public static HttpClient NewVisitor(this E2EAppFixture fixture, MixEnum? pickedMix = null, bool followsRedirects = false)
    {
        var address = new Uri(fixture.BaseUrl);
        var browser = new HttpClientHandler { AllowAutoRedirect = followsRedirects };
        if (pickedMix is { } mix) browser.CookieContainer.Add(address, new Cookie(ShellModelFactory.MixCookieName, mix.ToString()));
        return new HttpClient(browser) { BaseAddress = address };
    }

    public static async Task SignInAsync(this HttpClient visitor, Guid player)
    {
        using var answer = await visitor.PostAsync("/Login/Dev", new FormUrlEncodedContent([new("userId", $"{player}")]));
        Assert.True(answer.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.OK, $"The sign-in answered {answer.StatusCode}");
    }

    public static async Task<string> ReadAsync(this HttpClient visitor, string address)
    {
        return WebUtility.HtmlDecode(await visitor.GetStringAsync(address));
    }
}
