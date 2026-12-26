using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class PanelImportLiveTests : ImportTestBase
{
    private const string Shut = "";
    private const string AtRest = "Import Scores";
    private const string SavedLogin = "FOURMAIN Saved on this device | Import Scores";
    private const string Form = "Import Scores | Close | Import Scores (off)";

    private IRenderedComponent<PanelImportLive> Render(MixEnum mix = MixEnum.Phoenix2)
    {
        this.RenderInteractive();
        return RenderComponent<PanelImportLive>(p => p.Add(live => live.Mix, mix));
    }

    private async Task<IRenderedComponent<PanelImportLive>> RenderOpenAsync(MixEnum mix = MixEnum.Phoenix2)
    {
        var live = Render(mix);
        await OpenAsync(live);
        return live;
    }

    private static Task OpenAsync(IRenderedComponent<PanelImportLive> live)
    {
        return live.Find("[data-panel=import-now]").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = "import", Open = true });
    }

    private static Task PressAsync(IRenderedComponent<PanelImportLive> live, string words)
    {
        return live.FindAll("button").Single(button => button.Closest("dialog") == null && Words(button) == words).ClickAsync(new MouseEventArgs());
    }

    private static string Words(IElement element)
    {
        if (element.TagName == "BUTTON" && element.TextContent.Length == 0) return element.GetAttribute("aria-label")!;
        return string.Join(' ', element.Descendants<IText>().Select(text => text.Data.Trim()).Where(text => text.Length > 0));
    }

    private static string Drawn(IRenderedComponent<PanelImportLive> live)
    {
        return string.Join(" | ", live.FindAll("p, button, a").Where(piece => piece.Closest("[hidden], .piu-login, dialog") == null).Select(piece => Words(piece) + (piece.HasAttribute("disabled") ? " (off)" : "")));
    }

    private async Task<IRenderedComponent<PanelImportLive>> RenderTheFormAsync(string username = "player", string password = "hunter2")
    {
        var live = await RenderOpenAsync();
        await PressAsync(live, "Import Scores");
        await TypeAsync(live, username, password);
        return live;
    }

    private static async Task TypeAsync(IRenderedComponent<PanelImportLive> live, string username, string password)
    {
        await Boxes(live)[0].ChangeAsync(new ChangeEventArgs { Value = username });
        await Boxes(live)[1].ChangeAsync(new ChangeEventArgs { Value = password });
    }

    private static IElement[] Boxes(IRenderedComponent<PanelImportLive> live)
    {
        return live.FindAll(".piu-login .piu-box > input").ToArray();
    }

    private static string[] Typed(IRenderedComponent<PanelImportLive> live)
    {
        return Boxes(live).Select(box => box.GetAttribute("value")!).ToArray();
    }

    private static IElement Tick(IRenderedComponent<PanelImportLive> live)
    {
        return live.Find(".sh-ends input[type=checkbox]");
    }

    private static Task AnswerAsync(IRenderedComponent<PanelImportLive> live, string words)
    {
        return words == "Cancel"
            ? live.Find("dialog").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = false })
            : live.FindAll("dialog button").Single(button => Words(button) == words).ClickAsync(new MouseEventArgs());
    }

    private string[] CursorsPut()
    {
        return JSInterop.Invocations["shell.putTheCursorIn"].Select(call => (string)call.Arguments[0]!).ToArray();
    }

    [Theory]
    [InlineData("player", "", false)]
    [InlineData(" ", "hunter2", false)]
    [InlineData("player", "hunter2", true)]
    [Trait("Verifies", "MENUIMP-006")]
    public async Task TheFormAsksForBothAndIsOffUntilTheyAreTyped(string username, string password, bool isOn)
    {
        var live = await RenderTheFormAsync(username, password);

        Assert.Equal(isOn ? "Import Scores | Close | Import Scores" : Form, Drawn(live));
        Assert.Equal(["username", "password"], Boxes(live).Select(box => box.GetAttribute("name")));
        Assert.All(PasswordManagerHints.PiuGamePassword, hint => Assert.Equal(hint.Value, Boxes(live)[1].GetAttribute(hint.Key)));
        Assert.Equal("Remember my password on this device", live.Find(".sh-ends .piu-check").TextContent.Trim());
        Assert.Equal(["username"], CursorsPut());
    }

    [Theory]
    [InlineData("hunter2", 1)]
    [InlineData("", 0)]
    [Trait("Verifies", "MENUIMP-007")]
    public async Task EnterInThePasswordImportsOnceBothAreTyped(string password, int imports)
    {
        var live = await RenderTheFormAsync(password: password);

        await Boxes(live)[1].TriggerEventAsync("onwriting", new WritingEventArgs { ByEnter = true });

        Mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(imports));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "MENUIMP-011")]
    public async Task WhileTheSiteIsAskedTheBoxesAreOnlyHiddenAndOnceItHasTakenTheLoginTheyAreGone()
    {
        var answer = GivenAnAnswerThatTakesItsTime();
        var live = await RenderTheFormAsync();

        var press = live.FindAll("button").Last(button => Words(button) == "Import Scores").ClickAsync(new MouseEventArgs());
        Assert.Equal("Starting import… You can leave this page.", Drawn(live));
        Assert.Equal(["player", "hunter2"], Typed(live));
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;

        Assert.Equal("Starting import… You can leave this page.", Drawn(live));
        Assert.Empty(live.FindAll("input"));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task APasswordTypedAfterThePressOutlivesTheImportThatWasSentWithTheOldOne()
    {
        var answer = GivenAnAnswerThatTakesItsTime();
        var live = await RenderTheFormAsync();
        var press = live.FindAll("button").Last(button => Words(button) == "Import Scores").ClickAsync(new MouseEventArgs());
        await Boxes(live)[1].ChangeAsync(new ChangeEventArgs { Value = "hunter3" });
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;
        Assert.Equal("Starting import… You can leave this page.", Drawn(live));

        await HearAnErrorAsync("PIUGame.com stopped responding, so this import couldn't finish.");

        Assert.Equal("Import Scores | Close | Import Scores | PIUGame.com stopped responding, so this import couldn't finish.", Drawn(live));
        Assert.Equal(["player", "hunter3"], Typed(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task WhatIsTypedAndNotSentOutlivesAnImportFromElsewhere()
    {
        var live = await RenderTheFormAsync();
        await HearAsync("Logging In");
        Assert.Equal("Logging In You can leave this page.", Drawn(live));

        await HearAnErrorAsync("It failed.");

        Assert.Equal("Import Scores | Close | Import Scores | It failed.", Drawn(live));
        Assert.Equal(["player", "hunter2"], Typed(live));
    }

    [Theory]
    [InlineData(ImportStartOutcome.InvalidCredentials, "Invalid username or password.")]
    [InlineData(ImportStartOutcome.CoolingDown, "You can import again in 4 min.")]
    [InlineData(ImportStartOutcome.AlreadyRunning, "An import is already running")]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ARefusedLoginIsStillInItsBoxesWithTheReasonUnderIt(ImportStartOutcome outcome, string reason)
    {
        GivenTheAnswer(outcome, TimeSpan.FromSeconds(181));
        var live = await RenderTheFormAsync();

        await live.FindAll("button").Last(button => Words(button) == "Import Scores").ClickAsync(new MouseEventArgs());

        Assert.Equal($"Import Scores | Close | Import Scores | {reason}", Drawn(live));
        Assert.Equal(["player", "hunter2"], Typed(live));
        Assert.Equal(["username", "password"], CursorsPut());
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-007")]
    public async Task ClosingTheFormDropsWhatWasTyped()
    {
        var live = await RenderTheFormAsync();

        await PressAsync(live, "Close");
        Assert.Empty(live.FindAll("input"));
        await PressAsync(live, "Import Scores");

        Assert.Equal(["", ""], Typed(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-008")]
    public async Task TheTickExplainsItselfOnceAndNothingTypedIsLost()
    {
        var live = await RenderTheFormAsync();
        Assert.False(live.Find("dialog").HasAttribute("data-wish"));

        var tick = Tick(live).ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.StartsWith("open", live.Find("dialog").GetAttribute("data-wish"));
        await AnswerAsync(live, "Cancel");
        await tick;
        Assert.False(Tick(live).HasAttribute("checked"));

        tick = Tick(live).ChangeAsync(new ChangeEventArgs { Value = true });
        await AnswerAsync(live, "I understand — remember it");
        await tick;
        Assert.True(Tick(live).HasAttribute("checked"));
        Assert.StartsWith("close", live.Find("dialog").GetAttribute("data-wish"));
        Assert.Equal(["player", "hunter2"], Typed(live));

        await Tick(live).ChangeAsync(new ChangeEventArgs { Value = false });
        await Tick(live).ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.True(Tick(live).HasAttribute("checked"));
        Assert.StartsWith("close", live.Find("dialog").GetAttribute("data-wish"));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-013")]
    public async Task ItDrawsAndReadsNothingUntilThePanelOpens()
    {
        GivenASavedLogin();
        var live = Render();
        Assert.Equal((Shut, null), (Drawn(live), live.Find("div").GetAttribute("data-stage")));
        Assert.Empty(Device.Invocations);
        Assert.Empty(UiSettings.Invocations);

        await OpenAsync(live);
        await OpenAsync(live);

        Assert.Equal((SavedLogin, "ready"), (Drawn(live), live.Find("div").GetAttribute("data-stage")));
        Assert.Single(Device.Invocations);
        Assert.Single(UiSettings.Invocations);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-004")]
    public async Task ASavedPasswordIsOnePressAwayFromAnImport()
    {
        GivenASavedLogin();
        var live = await RenderOpenAsync();

        await PressAsync(live, "Import Scores");

        Assert.Equal("Starting import… You can leave this page.", Drawn(live));
        Assert.Empty(live.FindAll("button, input"));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-005")]
    public async Task ThePressOnTheTagShowsTheTwoWaysToForgetAndHidesThem()
    {
        GivenASavedLogin();
        var live = await RenderOpenAsync();

        await live.Find("[aria-expanded=false]").ClickAsync(new MouseEventArgs());
        Assert.Equal($"{SavedLogin} | Forget here | Forget everywhere", Drawn(live));
        await live.Find("[aria-expanded=true]").ClickAsync(new MouseEventArgs());
        Assert.Equal(SavedLogin, Drawn(live));
    }

    [Theory]
    [InlineData("Forget here")]
    [InlineData("Forget everywhere")]
    [Trait("Verifies", "MENUIMP-005")]
    public async Task WhatIsForgottenLeavesTheOneButton(string words)
    {
        GivenASavedLogin();
        var live = await RenderOpenAsync();
        await live.Find("[aria-expanded]").ClickAsync(new MouseEventArgs());

        await PressAsync(live, words);

        Assert.Equal(AtRest, Drawn(live));
        Assert.Null(OnDevice);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-004")]
    [Trait("Verifies", "MENUIMP-005")]
    public async Task WithoutAGameTagTheLineItselfIsPressed()
    {
        GivenASavedLogin(gameTag: null);
        var live = await RenderOpenAsync();

        await PressAsync(live, "Saved on this device");

        Assert.Equal("Saved on this device | Import Scores | Forget here | Forget everywhere", Drawn(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-006")]
    public async Task WithoutASavedPasswordTheButtonOpensAFormThatCanBeClosed()
    {
        var live = await RenderOpenAsync();
        Assert.Equal(AtRest, Drawn(live));
        Assert.Empty(live.FindAll("input"));

        await PressAsync(live, "Import Scores");
        Assert.Equal(Form, Drawn(live));
        await PressAsync(live, "Close");

        Assert.Equal(AtRest, Drawn(live));
    }

    [Theory]
    [InlineData(ImportStartOutcome.CoolingDown, "You can import again in 4 min.")]
    [InlineData(ImportStartOutcome.AlreadyRunning, "An import is already running")]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ARefusedPressLeavesWhatWasThereWithTheReasonUnderIt(ImportStartOutcome outcome, string reason)
    {
        GivenASavedLogin();
        GivenTheAnswer(outcome, TimeSpan.FromSeconds(181));
        var live = await RenderOpenAsync();

        await PressAsync(live, "Import Scores");

        Assert.Equal($"{SavedLogin} | {reason}", Drawn(live));
        Assert.Equal(reason, live.Find("[role=alert]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ASavedPasswordThatCannotBeUnlockedOpensTheForm()
    {
        GivenASavedLogin();
        GivenTheAnswer(ImportStartOutcome.CredentialUnlockFailed);
        var live = await RenderOpenAsync();

        await PressAsync(live, "Import Scores");
        Assert.Equal("Import Scores | Close | Couldn't unlock your saved password. Enter it to import. | Import Scores (off)", Drawn(live));
        await PressAsync(live, "Close");

        Assert.Equal(AtRest, Drawn(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ASavedPasswordTheSiteRefusesOpensTheFormAndIsStillThereOnceItCloses()
    {
        GivenASavedLogin();
        GivenTheAnswer(ImportStartOutcome.InvalidCredentials);
        var live = await RenderOpenAsync();

        await PressAsync(live, "Import Scores");
        Assert.Equal($"{Form} | Invalid username or password.", Drawn(live));
        await PressAsync(live, "Close");

        Assert.Equal(SavedLogin, Drawn(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-004")]
    public async Task APasswordForgottenOnAnotherPageIsNotPressedForNothing()
    {
        GivenASavedLogin();
        var live = await RenderOpenAsync();
        GivenTheDeviceHasForgotten();

        await PressAsync(live, "Import Scores");

        Assert.Equal(AtRest, Drawn(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-011")]
    [Trait("Verifies", "MENUIMP-012")]
    [Trait("Verifies", "IMPORT-012")]
    public async Task APageOpenedWhileOneRunsShowsItFromTheFirstProgressToTheSession()
    {
        var live = Render();

        await HearAsync("Saving chart result 10 of 14", 10);
        Assert.Equal("Saving chart result 10 of 14 You can leave this page.", Drawn(live));
        Assert.Equal("running", live.Find("div").GetAttribute("data-stage"));
        await HearAsync("Saving chart result 14 of 14", 4);
        await HearAsync("Charts finished saving");

        Assert.Equal("Import complete Imported 14 new scores | View your session", Drawn(live));
        Assert.Equal($"/Player/{Me}/Sessions", live.Find("a").GetAttribute("href"));
        Assert.Empty(Device.Invocations);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-011")]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task NewsFromElsewhereIsWrittenInTheReadersLanguage()
    {
        var words = new Mock<IStringLocalizer<App>>();
        words.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, $"{key} ({CultureInfo.CurrentUICulture.Name})"));
        Services.AddSingleton(words.Object);
        CultureInfo.CurrentUICulture = new CultureInfo("ja-JP");
        var live = Render();

        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        await HearAsync("Charts finished saving");

        Assert.Equal("Import complete (ja-JP) No new scores found (ja-JP)", Drawn(live));
        Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task AnImportThatBringsNothingHasNoSessionToShow()
    {
        var live = Render();

        await HearAsync("Charts finished saving");

        Assert.Equal("Import complete No new scores found", Drawn(live));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task AnImportThatFailsGivesBackWhatWasThereWithItsOwnWordsUnderIt()
    {
        GivenASavedLogin();
        var live = await RenderOpenAsync();
        await PressAsync(live, "Import Scores");

        await HearAnErrorAsync("PIUGame.com stopped responding, so this import couldn't finish.");

        Assert.Equal($"{SavedLogin} | PIUGame.com stopped responding, so this import couldn't finish.", Drawn(live));
    }
}
