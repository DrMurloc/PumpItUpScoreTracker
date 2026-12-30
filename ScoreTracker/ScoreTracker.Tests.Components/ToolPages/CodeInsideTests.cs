using System.Reflection;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Pages.CommunityTools;
using ScoreTracker.Web.Services.ToolCode;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class CodeInsideTests : ToolPageTestBase
{
    private static readonly string Here = $"{Address}/code";

    private static MadeUpTool Sending() => new MadeUpTool().Sending(WebhookMode.ScorePush).With(t => t with { Mixes = new[] { MixEnum.Rise } }).WithKey();

    private IRenderedComponent<ConsoleCode> OpenCode(MadeUpTool tool)
    {
        ThereIs(tool);
        return Open<ConsoleCode>(Here);
    }

    private static Task SpeakAsync(IRenderedFragment page, string language) =>
        page.FindAll(".tk-sample .piu-seg label").First(label => label.TextContent.Trim() == language).QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = language });

    private static string[] Samples(IRenderedFragment page) => page.FindAll(".tk-sample pre").Select(sample => sample.TextContent).ToArray();

    [Theory]
    [Trait("Verifies", "CONSOLE-024")]
    [InlineData("C#", SampleLanguage.CSharp)]
    [InlineData("Java", SampleLanguage.Java)]
    [InlineData("Python", SampleLanguage.Python)]
    [InlineData("TypeScript", SampleLanguage.TypeScript)]
    public async Task BothSamplesAreFilledInForTheToolInTheLanguagePicked(string name, SampleLanguage language)
    {
        var page = OpenCode(Sending());

        await SpeakAsync(page, name);

        var values = new CodeValues("http://localhost", "piu_scores_live_…9f3e", "Rise", "/piu");
        Assert.Equal(new[] { CodeSamples.ThatAsks(language, values), CodeSamples.ThatReceives(language, values) }, Samples(page));
        Assert.Equal(new[] { "The tool asks", "PIU Scores calls" }, Texts(page, ".tk-sample h3"));
        Assert.Equal(new[] { "Your players, then their best scores", "The handler on your server" }, Texts(page, ".tk-sample figcaption > .label"));
        Assert.Contains($"with examples in {name}. No key or secret is in it.", Text(page, ".tk-agent .quiet"));
        Assert.Equal(new[] { name, name }, page.FindAll(".tk-sample input[data-on]").Select(pick => pick.GetAttribute("value")));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public void AToolThatGetsSessionsIsOfferedOnlyHowToAsk()
    {
        var page = OpenCode(Sending().Sending(WebhookMode.PiuGameSession));

        Assert.Equal(new[] { "The tool asks" }, Texts(page, ".tk-sample h3"));
        Assert.Single(page.Find(".tk-both").Children);
        Assert.Equal(new[] { "Download the guide", "Download the schema" }, Texts(page, ".tk-agent a"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public async Task ALanguageHoldsFromLineToLine()
    {
        var page = OpenCode(Sending());
        Assert.StartsWith("using System.Net;", Samples(page)[0]);
        await SpeakAsync(page, "Python");
        var shown = page.FindComponent<ToolPage>();

        await page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{Address}/api"));
        Assert.StartsWith("import time", Assert.Single(Samples(page)));
        await page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{Here}"));

        Assert.StartsWith("from fastapi", Samples(page)[1]);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task BothFilesAreLinksThatSaveAndTheGuideIsInTheLanguagePicked()
    {
        var page = OpenCode(Sending());
        await SpeakAsync(page, "TypeScript");

        var files = page.FindAll(".tk-agent a");

        Assert.Equal(new[] { "Download the guide", "Download the schema" }, files.Select(file => file.TextContent.Trim()));
        Assert.Equal(new[] { $"{Address}/guide?in=typescript", "/swagger/v1/swagger.json" }, files.Select(file => file.GetAttribute("href")));
        Assert.Equal(new[] { "", "piu-scores-openapi.json" }, files.Select(file => file.GetAttribute("download")));
        Assert.Equal($"{Address}/guide".Replace(Id.ToString(), "{toolId:guid}"),
            typeof(ToolGuideController).GetMethod(nameof(ToolGuideController.Guide))!.GetCustomAttributes<HttpMethodAttribute>().Single().Template);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-024")]
    [InlineData(true, "It calls hooks.almanac.example/piu. Change the address")]
    [InlineData(false, "Give PIU Scores your server’s address, and its path fills in here. Set it up")]
    public void ItSaysWhichServerItCallsOrThatThereIsNone(bool isSending, string says)
    {
        var page = OpenCode(isSending ? Sending() : new MadeUpTool().WithKey());

        Assert.Equal(says, Text(page, ".tk-both > div:last-child > .quiet"));
        Assert.Equal($"{Address}/webhooks", page.Find(".tk-both > div:last-child > .quiet a").GetAttribute("href"));
        if (!isSending) Assert.Contains("[Route(\"hooks/piu\")]", Samples(page)[1]);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-002")]
    [InlineData(true, "Code for your tool")]
    [InlineData(false, "Code for this tool")]
    public void ItSaysWhoseToolItIs(bool isMine, string says)
    {
        if (!isMine) SignedInAs(Owner.Id, "Owner");

        var page = OpenCode(Sending());

        Assert.Equal(says, Text(page, ".shows h2"));
        Assert.Equal(new[] { "/swagger", "https://discord.gg/AvS5PxnvSN" }, page.FindAll(".tk-help a").Select(link => link.GetAttribute("href")));
        Assert.StartsWith("A delivery can arrive twice:", Text(page, ".tk-foot > .quiet"));
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheToggleIsOffTheCodeIsTheSectionOfToday(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Sending().Page().Tool });
        Mediator.Setup(m => m.Send(It.IsAny<GetToolCodeSamplesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ToolCodeContext("9f3e", null, null, new[] { MixEnum.Rise }));

        var page = OpenCode(Sending());

        Assert.Empty(page.FindAll(".ct-page, .tk-agent"));
        Assert.Contains("piu_scores_live_…9f3e", page.Find(".ct-secret pre").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
