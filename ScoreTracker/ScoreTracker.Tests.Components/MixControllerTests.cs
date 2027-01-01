using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MixControllerTests
{
    private const string Filtered = "/Charts?LevelMin=20&Page=2";

    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly DefaultHttpContext _http = new();

    [Theory]
    [Trait("Verifies", "CURMIX-003")]
    [Trait("Verifies", "CURMIX-004")]
    [InlineData(true, "https://piu.test/Charts?LevelMin=20&Page=2", "/Charts", Filtered)]
    [InlineData(true, "https://PIU.test/Charts/phoenix/allegro-pi%C3%B9-mosso/s19", "/Charts", "/Charts/phoenix/allegro-pi%C3%B9-mosso/s19")]
    [InlineData(true, "https://piu.test/Charts?Mixes=nx-new-xenesis..fiesta-2&Filter=passedOn%20%3D%20none&Sort=My%20grade~back&Page=3", "/Charts", "/Charts?Filter=passedOn%20%3D%20none&Sort=My%20grade~back&Page=3")]
    [InlineData(true, "https://piu.test/Charts?Mixes=All", "/Charts", "/Charts")]
    [InlineData(true, "https://piu.test/Charts?Mixes=All&Filter=passed%20%3D%20false&FilterFrom=phoenix-2", "/Charts", "/Charts?Filter=passed%20%3D%20false")]
    [InlineData(true, null, "/Charts?Mixes=All&Text=love", "/Charts?Text=love")]
    [InlineData(false, null, "/Charts?Mixes=All", "/Charts?Mixes=All")]
    [InlineData(true, null, Filtered, Filtered)]
    [InlineData(true, "", Filtered, Filtered)]
    [InlineData(true, null, null, "/")]
    [InlineData(false, "https://piu.test/PhoenixRecap", "/UploadPhoenixScores", "/UploadPhoenixScores")]
    [InlineData(false, "https://piu.test/PhoenixRecap", null, "/")]
    public async Task ThePillGoesBackToThePageOfThePressAndEveryOtherLinkGoesOn(bool stays, string? pressedOn, string? redirectUrl, string leadsTo)
    {
        Assert.Equal(leadsTo, await SetAsync("Phoenix2", redirectUrl, stays, pressedOn));
    }

    [Theory]
    [Trait("Verifies", "CURMIX-004")]
    [InlineData("https://example.com/")]
    [InlineData("https://piu.test/Charts")]
    [InlineData("//example.com")]
    [InlineData("///example.com")]
    [InlineData("/\\example.com")]
    [InlineData("\\\\example.com")]
    [InlineData("/\texample.com")]
    [InlineData("~//example.com")]
    [InlineData("example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public async Task ARedirectUrlThatIsNoPathOfThisSiteLeadsToTheFrontDoor(string redirectUrl)
    {
        Assert.Equal("/", await SetAsync("Phoenix2", redirectUrl));
        Assert.Equal("/", await SetAsync("Phoenix2", redirectUrl, true, "https://example.com/Charts"));
    }

    [Theory]
    [Trait("Verifies", "CURMIX-004")]
    [InlineData("https://example.com/Charts")]
    [InlineData("https://piu.test.example.com/Charts")]
    [InlineData("https://piu.test@example.com/Charts")]
    [InlineData("https://piu.test:8443/Charts")]
    [InlineData("https://piu.test//example.com")]
    [InlineData("https://piu.test/\\example.com")]
    [InlineData("https://piu.test/./\\example.com")]
    [InlineData("https%3A%2F%2Fpiu.test%2FCharts")]
    [InlineData("about:client")]
    [InlineData("null")]
    public async Task APageThatIsNotOneOfThisSiteIsNotGoneBackTo(string pressedOn)
    {
        Assert.Equal(Filtered, await SetAsync("Phoenix2", Filtered, true, pressedOn));
    }

    [Theory]
    [Trait("Verifies", "CURMIX-004")]
    [InlineData("NxAbsolute", true)]
    [InlineData("phoenix2", false)]
    [InlineData("Phoenix3", false)]
    [InlineData("99", false)]
    [InlineData(null, false)]
    public async Task OnlyAMixWrittenAsThePillWritesItIsRemembered(string? mix, bool isRemembered)
    {
        _currentUser.SetupGet(u => u.IsLoggedIn).Returns(true);

        Assert.Equal(Filtered, await SetAsync(mix, Filtered));

        Assert.Equal(isRemembered, _http.Response.Headers.SetCookie.Any(cookie => cookie!.StartsWith($"{ShellModelFactory.MixCookieName}={mix};")));
        _mediator.Verify(m => m.Send(It.Is<SaveUserUiSettingCommand>(save => save.NewValue == mix), It.IsAny<CancellationToken>()), Times.Exactly(isRemembered ? 1 : 0));
        Assert.Equal(isRemembered ? 1 : 0, _mediator.Invocations.Count);
    }

    private async Task<string> SetAsync(string? mix, string? redirectUrl, bool stays = false, string? pressedOn = null)
    {
        _http.Request.Host = new HostString("piu.test");
        _http.Request.Headers.Referer = pressedOn;
        var action = new ActionContext(_http, new RouteData(), new ActionDescriptor());
        var controller = new MixController(_mediator.Object, _currentUser.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = _http }, Url = new UrlHelper(action)
        };
        return Assert.IsType<LocalRedirectResult>(await controller.Set(mix, redirectUrl, stays)).Url;
    }
}
