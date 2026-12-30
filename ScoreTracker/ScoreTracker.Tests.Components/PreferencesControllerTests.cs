using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PreferencesControllerTests
{
    private readonly Mock<IUiSettingsAccessor> _settings = new(MockBehavior.Strict);

    [Theory]
    [Trait("Verifies", "ACCOUNT-015")]
    [InlineData("Density__WeeklyCharts", "Compact")]
    [InlineData("WeeklyCharts__RelevantPlayers", "true")]
    public async Task HowAPageLooksIsRemembered(string key, string value)
    {
        _settings.Setup(s => s.SetSetting(key, value, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Assert.IsType<NoContentResult>(await new PreferencesController(_settings.Object).Set(key, value));

        _settings.VerifyAll();
    }

    [Theory]
    [InlineData("Universal__CurrentMix", "Rise")]
    [InlineData("density__WeeklyCharts", "Compact")]
    [InlineData("Density__WeeklyCharts", " ")]
    [InlineData(null, "Compact")]
    public async Task NoOtherSettingCanBeWrittenThisWay(string? key, string? value)
    {
        Assert.IsType<BadRequestResult>(await new PreferencesController(_settings.Object).Set(key, value));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-015")]
    public void TheWeeklyPagesScriptPostsBothToThisAddress()
    {
        var script = SourceTree.ReadAllText("ScoreTracker/ScoreTracker/wwwroot/js/challenge-board.js");
        var post = typeof(PreferencesController).GetMethod(nameof(PreferencesController.Set))!.GetCustomAttribute<HttpPostAttribute>()!;

        Assert.Matches($@"fetch\('/{typeof(PreferencesController).GetCustomAttribute<RouteAttribute>()!.Template}/{post.Template}', \{{\s+method: 'POST'", script);
        Assert.Contains("persist('Density__WeeklyCharts', ", script);
        Assert.Contains("persist('WeeklyCharts__RelevantPlayers', ", script);
    }

    [Fact]
    public void OnlySomebodySignedInIsHeard()
    {
        Assert.Single(typeof(PreferencesController).GetCustomAttributes<AuthorizeAttribute>());
    }
}
