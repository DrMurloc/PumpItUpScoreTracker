using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountThreeSettingsTests : AccountTestBase
{
    private static readonly Guid AToken = Guid.Parse("0f9d2f3a-5a0f-4c55-9f57-1d2c3b4a5968");

    private static string Header => $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes($":{AToken}"))}";

    private static string Corner(IRenderedFragment page) => page.Find(".ac-pane figcaption [role=status]").TextContent.Trim();

    private static string Row(IRenderedFragment page, string name) => page.Find($"[data-row={name}] .note").TextContent.Trim();

    private bool SaysThatItDidNotWork => JSInterop.Invocations.Any(call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));

    private static Task Pick(IRenderedFragment page, string? key)
    {
        var picks = page.FindComponent<PicturePick>();
        return page.InvokeAsync(() => picks.Instance.ValueChanged.InvokeAsync(key));
    }

    [Fact]
    [Trait("Verifies", "THEME-003")]
    public void SiteColorsOffersTheMixInViewAndTheFiveMixesEachInItsOwnTheme()
    {
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Rise);

        var page = Open("/Account?open=theme");

        Assert.Equal(new[] { "Match Current Mix rise", "XX xx", "Phoenix phoenix", "Phoenix 2 phoenix2", "Rise rise", "Rise Arcade rise-arcade" },
            page.FindAll(".ac-sites .pick").Select(pick => $"{pick.QuerySelector(".name")!.TextContent} {pick.QuerySelector(".ac-site")!.GetAttribute("data-mix")}"));
        Assert.Equal(MixThemes.MatchMixValue, page.FindComponent<PicturePick>().Instance.Value);
        Assert.Equal("Only you see this", Corner(page));
    }

    [Fact]
    [Trait("Verifies", "THEME-003")]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task PickingAMixSavesItAndDressesThePageAtOnceAndUndoTakesItBack()
    {
        var page = Open("/Account?open=theme");
        Assert.Equal("phoenix2", page.Find(".ac-page").GetAttribute("data-mix"));

        await Pick(page, "XX");
        await Pick(page, "RiseArcade");

        Assert.Equal("RiseArcade", Settings[MixThemes.OverrideSettingKey]);
        Assert.Equal(("rise-arcade", "Always Rise Arcade"), (page.Find(".ac-page").GetAttribute("data-mix"), Row(page, "theme")));
        Assert.Equal("SavedUndo", Corner(page));

        await page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

        Assert.Equal(MixThemes.MatchMixValue, Settings[MixThemes.OverrideSettingKey]);
        Assert.Equal(("phoenix2", "Match Current Mix"), (page.Find(".ac-page").GetAttribute("data-mix"), Row(page, "theme")));
        Assert.Equal("Put back", Corner(page));
        Clock.Turn(TimeSpan.FromSeconds(8));
        page.WaitForAssertion(() => Assert.Equal("Only you see this", Corner(page)));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task PressingThePickedColorsAgainChangesNothing()
    {
        Settings[MixThemes.OverrideSettingKey] = "XX";
        var page = Open("/Account?open=theme");

        await Pick(page, null);

        Assert.Equal("XX", page.FindComponent<PicturePick>().Instance.Value);
        UiSettings.Verify(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "THEME-003")]
    public void ASavedChoiceThatIsNoneOfTheFiveMixesIsTheMixInView()
    {
        Settings[MixThemes.OverrideSettingKey] = "Prime2";

        var page = Open("/Account?open=theme");

        Assert.Equal(MixThemes.MatchMixValue, page.FindComponent<PicturePick>().Instance.Value);
        Assert.Equal("Match Current Mix", Row(page, "theme"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task OpeningAnotherSettingEndsTheUndoOfThisOne()
    {
        var page = Open("/Account?open=theme");
        await Pick(page, "XX");

        await page.Find("[data-row=api] button.title").ClickAsync(new MouseEventArgs());

        Assert.Equal("Whoever has the token", Corner(page));
        Assert.Empty(page.FindAll("[data-undo]"));
        Assert.Equal("Always XX", Row(page, "theme"));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ALanguageIsSavedAndThePageComesBackInItWithTheSettingOpen()
    {
        var page = Open("/Account?open=language");
        var languages = page.FindComponent<Select<string>>();
        Assert.Equal(SupportedCultures.Codes().Prepend(SupportedCultures.Automatic), languages.Instance.Items.Select(choice => choice.Value));
        Assert.Equal(SupportedCultures.Automatic, languages.Instance.Value);

        await page.InvokeAsync(() => languages.Instance.ValueChanged.InvokeAsync("ja-JP"));

        Assert.Equal("ja-JP", Settings["Culture"]);
        Assert.EndsWith("/Culture/Set?culture=ja-JP&redirectUrl=%2FAccount%3Fopen%3Dlanguage", Nav.Uri);
        Assert.True(Nav.History.First().Options.ForceLoad);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task AutomaticForgetsTheLanguageAndTheBrowserDecidesAgain()
    {
        Settings["Culture"] = "es";
        var page = Open("/Account?open=language");
        var languages = page.FindComponent<Select<string>>();
        Assert.Equal("es-ES", languages.Instance.Value);

        await page.InvokeAsync(() => languages.Instance.ValueChanged.InvokeAsync(SupportedCultures.Automatic));

        Assert.DoesNotContain("Culture", Settings.Keys);
        Assert.EndsWith("/Culture/Clear?redirectUrl=%2FAccount%3Fopen%3Dlanguage", Nav.Uri);
    }

    public static TheoryData<string> Languages() => new(SupportedCultures.Codes());

    [Theory]
    [MemberData(nameof(Languages))]
    [Trait("Verifies", "ACCOUNT-019")]
    public void EveryLanguageHasItsNameAndItsLettersInTheList(string language)
    {
        Settings["Culture"] = language;

        var page = Open();

        Assert.Equal(SupportedCultures.NativeNameFor(language), Row(page, "language"));
        Assert.NotEmpty(page.Find("[data-row=language] .ac-glyph").TextContent);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public void TheMenuInTheWindowIsAPictureOfIt()
    {
        var view = Open("/Account?open=language").Find(".ac-pane .view");

        Assert.True(view.HasAttribute("inert"));
        Assert.Equal(new[] { "Tier Lists", "Import Scores", "My Sessions", "Weekly Charts", "Rivals", "Titles" }, view.QuerySelectorAll("li").Select(li => li.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-013")]
    public async Task AFirstTokenIsMadeAtOnceAndStaysHiddenUntilShow()
    {
        Mediator.Setup(m => m.Send(It.IsAny<SetApiTokenCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(AToken);
        var page = Open("/Account?open=api");
        Assert.Equal("Whoever has the token", Corner(page));
        Assert.Contains("Authorization: Basic your token", page.Find(".ac-code").TextContent);
        Assert.Empty(page.FindAll(".piu-code"));

        await page.FindAll(".ac-acts button").Single(b => b.TextContent.Contains("New Token")).ClickAsync(new MouseEventArgs());

        Assert.Equal("New API Token Generated!", Corner(page));
        Assert.Equal("You have an API token", Row(page, "api"));
        Assert.Contains("Authorization: Basic ••••••••••••", page.Find(".ac-code").TextContent);
        Assert.Equal(new[] { "API Token", "Authorization header" }, page.FindAll(".piu-code figcaption > .label").Select(l => l.TextContent));
        Assert.DoesNotContain(AToken.ToString(), page.Markup);
        Assert.DoesNotContain(Header, page.Markup);

        foreach (var at in new[] { 0, 1 })
            await page.FindAll(".piu-code")[at].QuerySelectorAll("button").Single(b => b.TextContent.Contains("Show")).ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { AToken.ToString(), Header }, page.FindAll(".piu-code pre").Select(pre => pre.TextContent));
        Assert.All(page.FindAll(".piu-code"), code => Assert.Equal("true", code.GetAttribute("data-clarity-mask")));
        Assert.Equal(2, page.FindAll(".piu-code [data-copy]").Count);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AFirstTokenThatCouldNotBeMadeIsSaidAndThereIsNone()
    {
        Mediator.Setup(m => m.Send(It.IsAny<SetApiTokenCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=api");

        await page.FindAll(".ac-acts button").Single(b => b.TextContent.Contains("New Token")).ClickAsync(new MouseEventArgs());

        Assert.True(SaysThatItDidNotWork);
        Assert.Equal(("Whoever has the token", "No API token"), (Corner(page), Row(page, "api")));
        Assert.Null(page.Find(".ac-acts button").GetAttribute("aria-busy"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-023")]
    [InlineData("ja-JP")]
    [InlineData("auto")]
    public async Task ALanguageThatCouldNotBeSavedIsSaidAndThePageStays(string language)
    {
        Settings["Culture"] = "es-ES";
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        UiSettings.Setup(u => u.ClearSetting(It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=language");

        await page.InvokeAsync(() => page.FindComponent<Select<string>>().Instance.ValueChanged.InvokeAsync(language == "auto" ? SupportedCultures.Automatic : language));

        Assert.True(SaysThatItDidNotWork);
        Assert.EndsWith("/Account?open=language", Nav.Uri);
        Assert.Equal("es-ES", page.FindComponent<Select<string>>().Instance.Value);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-013")]
    public async Task ReplacingATokenAsksFirst()
    {
        Token = AToken;
        var fresh = Guid.NewGuid();
        Mediator.Setup(m => m.Send(It.IsAny<SetApiTokenCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(fresh);
        var page = Open("/Account?tab=api");
        var question = page.FindComponent<ConfirmButton>().Instance;
        Assert.Equal(("Replace your token?", "Programs that use this one stop working.", "New Token", "Keep"), (question.Question, question.Note, question.Yes, question.No));

        Mediator.Verify(m => m.Send(It.IsAny<SetApiTokenCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        await page.Find(".ac-acts [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.Equal("New API Token Generated!", Corner(page));
        Assert.Equal(fresh.ToString(), page.FindComponents<CodeBlock>()[0].Instance.Text);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-013")]
    public void TheWindowShowsWhatAScriptGetsWithThePlayersOwnAnswers()
    {
        var page = Open("/Account?open=api");
        Assert.Equal("""
            GET /api/v2/players/me
            Authorization: Basic your token

            {
              "username": "NIGHTJAR",
              "country": "Brazil",
              "isPublic": true,
              "gameTag": "NIGHTJAR #0001"
            }
            """.ReplaceLineEndings("\n"), page.Find(".ac-code").TextContent.ReplaceLineEndings("\n"));
        var documentation = page.FindAll(".ac-acts a").Single();
        Assert.Equal(("/swagger", "_blank"), (documentation.GetAttribute("href"), documentation.GetAttribute("target")));

        Me = Me with { IsPublic = false, Country = null, GameTag = null };
        var code = Open("/Account?open=api").Find(".ac-code").TextContent;
        Assert.Contains("\"country\": null", code);
        Assert.Contains("\"isPublic\": false", code);
        Assert.Contains("\"gameTag\": null", code);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [InlineData(true, "Others see this")]
    [InlineData(false, "Those who can see you see this")]
    public void AWindowOfWhatOthersSeeSaysWhoTheyAre(bool isPublic, string corner)
    {
        Me = Me with { IsPublic = isPublic };
        var account = Open().FindComponent<SettingWindow>().Instance.Account;

        var window = RenderComponent<SettingWindow>(p => p.AddCascadingValue(account).Add(w => w.Heading, "On your session page").Add(w => w.OthersSeeIt, true));

        Assert.Equal(corner, window.Find("[role=status]").TextContent.Trim());
    }
}
