using System.Security.Authentication;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsImportStartTests : SessionsImportTestBase
{
    private static readonly GameCardRecord[] Two = [new("FIVEALT", "2", false), new("FIVEMAIN", "1", true)];

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task WithARememberedPasswordOnePressStartsItAndNothingIsAsked()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        Settings["PhoenixScoreUpload__LastGameTag"] = "NIGHTJAR";
        var answer = TheSiteTakesItsTime();
        var page = Live();

        var press = PressAsync(page);

        page.WaitForAssertion(() => Assert.Equal(("Signing in to piugame.com", Leave, "Importing"), Bar(page)));
        Assert.Equal(("Import from the card NIGHTJAR", "Signing in", false), (Title(page), Headline(page), IsAskingForTheLogin(page)));
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;
        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Mix == MixEnum.Phoenix2 && c.ChecksLogin && c.Source is StoredCredentialSource), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task ADoubleClickWithARememberedPasswordStartsOneImportAndAsksForNothing()
    {
        Nights.Night(At(6, 25), Passes(2));
        var onDevice = new TaskCompletionSource<StoredCredentialBlob?>();
        Device.Setup(d => d.Read(It.IsAny<CancellationToken>())).Returns(onDevice.Task);
        var page = Live();

        var (first, second) = (PressAsync(page), PressAsync(page));
        onDevice.SetResult(new StoredCredentialBlob(Guid.NewGuid(), "sealed", 0));
        await Task.WhenAll(first, second);

        Assert.Equal(("Signing in", false), (Headline(page), IsAskingForTheLogin(page)));
        Mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public async Task WhileItsOwnPressStillSignsInThePageDoesNotTakeItForOver()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var answer = TheSiteTakesItsTime();
        var page = Live();
        var press = PressAsync(page);
        page.WaitForAssertion(() => Assert.Equal("Signing in", Headline(page)));

        AMomentPasses();

        Assert.Equal("Signing in", Headline(page));
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;
        Assert.Equal("Signing in", Headline(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-001")]
    [Trait("Verifies", "SESSIMP-004")]
    public async Task OnTheLinkOfAnotherMixItReadsTheMixInViewAndTheTowersAreThatMixs()
    {
        OtherNights = Nights;
        OtherNights.Night(At(6, 25), Passes(4));
        Nights = new SkylineNights(MixEnum.Phoenix);
        var linked = Nights.Night(At(6, 1), Passes(2));
        Stored.Add(new ScoreSessionRecord(linked, Reno, MixEnum.Phoenix, "officialImport", null, null, At(6, 1), At(6, 1), 2, 2, 0));
        ThisDeviceRemembers();
        var page = Live(session: linked);
        Assert.Equal("2", Total(page));

        await PressAsync(page);

        Assert.Equal("4", Total(page));
        Assert.Contains("on Phoenix 2", page.Find(".sn-total").TextContent);
        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task WithoutOneTheLoginOpensAndItsImportWaitsForBoth()
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        Assert.False(IsAskingForTheLogin(page));

        await PressAsync(page);
        Assert.True(IsAskingForTheLogin(page));
        Assert.True(page.Find(".sn-login > .go .piu-btn").HasAttribute("disabled"));
        await TypeAsync(page, password: "");
        Assert.True(page.Find(".sn-login > .go .piu-btn").HasAttribute("disabled"));
        await TypeAsync(page);
        Assert.False(page.Find(".sn-login > .go .piu-btn").HasAttribute("disabled"));

        await EnterAsync(page);

        Assert.False(IsAskingForTheLogin(page));
        Assert.Equal("Signing in", Headline(page));
        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Source == new TypedCredentialSource("player", "hunter2") && c.CardId == "1" && c.ExpectedGameTag == "NIGHTJAR"), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.DoesNotContain("hunter2", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task WhileTheSiteIsAskedTheLoginStaysAndThePageWaits()
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);
        var answer = TheSiteTakesItsTime();

        var press = EnterAsync(page);

        page.WaitForAssertion(() => Assert.Equal("true", page.Find(".sn-login > .go .piu-btn").GetAttribute("aria-busy")));
        Assert.Equal("The first 2 passes", Headline(page));
        await EnterAsync(page);
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;
        Assert.Equal("Signing in", Headline(page));
        Mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-003")]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task TheFirstTickExplainsItselfAndOnlyATickedLoginIsRemembered(bool understands, int kept)
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);

        var tick = page.Find(".piu-login").TriggerEventAsync("ontickasked", new TickAskedEventArgs { On = true });
        page.WaitForAssertion(() => Assert.Contains("Before we remember your password", page.Markup));
        if (understands) await page.FindAll("dialog .foot .piu-btn").Last().ClickAsync(new MouseEventArgs());
        else await page.FindAll("dialog").Last().TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = false });
        await tick;
        Assert.Equal(understands, page.Find(".piu-login input[type=checkbox]").HasAttribute("checked"));
        await EnterAsync(page);

        Mediator.Verify(m => m.Send(It.Is<StoreImportCredentialCommand>(c => c.Password.Reveal() == "hunter2"), It.IsAny<CancellationToken>()), Times.Exactly(kept));
        Assert.Equal(kept == 1, OnDevice != null);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task ALoginThatCannotBeRememberedIsSaidAndTheImportGoesOn()
    {
        Nights.Night(At(6, 25), Passes(2));
        Settings["RememberPasswordConsent"] = "1";
        Mediator.Setup(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("the vault is closed"));
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);
        await page.Find(".piu-login").TriggerEventAsync("ontickasked", new TickAskedEventArgs { On = true });

        await EnterAsync(page);

        Assert.Equal("Signing in", Headline(page));
        Assert.Contains(JSInterop.Invocations["PIU.toast"], call => $"{call.Arguments[1]}".Contains("Could not save your password", StringComparison.Ordinal));
        Assert.Null(OnDevice);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    [Trait("Verifies", "IMPORT-009")]
    public async Task AMistypedLoginSaysSoInTheFormAndKeepsWhatWasTyped()
    {
        Nights.Night(At(6, 25), Passes(2));
        TheSiteAnswers(ImportStartOutcome.InvalidCredentials);
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.True(IsAskingForTheLogin(page));
        page.HasWhatItsScriptLooksFor("dialog [data-sn-login] [data-focus] [name=username]", "[data-sn-login] [name=password]", "[data-sn-login] > .piu-login > .error");
        Assert.Equal(("Invalid username or password.", "player", "The first 2 passes"), (page.Find(".piu-login > .error").TextContent, page.Find("[name=username]").GetAttribute("value"), Headline(page)));
        TheSiteAnswers(ImportStartOutcome.Started);
        await EnterAsync(page);
        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Source == new TypedCredentialSource("player", "hunter2")), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.Null(OnDevice);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task ClosingTheLoginDropsWhatWasTyped()
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);

        await page.Find("dialog:has(.sn-login)").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = false });
        Assert.False(IsAskingForTheLogin(page));

        await PressAsync(page);
        Assert.Equal("", page.Find("[name=username]").GetAttribute("value") ?? "");
        Assert.True(page.Find(".sn-login > .go .piu-btn").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-002")]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task ARememberedPasswordTheSiteTurnsAwayOpensTheLoginAndIsNotTriedAgain()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        TheSiteAnswers(ImportStartOutcome.InvalidCredentials);
        var page = Live();

        await PressAsync(page);

        Assert.Equal(("Invalid username or password.", "piugame.com didn’t take the saved password. Import options", "Import"), Bar(page));
        Assert.Equal(("Invalid username or password.", "The first 2 passes"), (page.Find(".piu-login > .error").TextContent, Headline(page)));
        await page.Find("dialog:has(.sn-login)").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = false });
        await PressAsync(page);
        Assert.True(IsAskingForTheLogin(page));
        Mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task APasswordThatCannotBeUnlockedIsAskedForAgain()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        TheSiteAnswers(ImportStartOutcome.CredentialUnlockFailed);
        var page = Live();

        await PressAsync(page);

        Assert.Equal("Couldn't unlock your saved password. Enter it to import.", page.Find(".sn-login > .piu-notice p").TextContent);
        Assert.Empty(page.FindAll(".piu-login > .error"));
        Assert.Equal("Import your scores", Bar(page).Title);
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-003")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ASiteThatCannotBeReachedIsSaidWhereThePressWas(bool isRemembered)
    {
        Nights.Night(At(6, 25), Passes(2));
        if (isRemembered) ThisDeviceRemembers();
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("secret"));
        var page = Live();

        await PressAsync(page);
        if (!isRemembered)
        {
            await TypeAsync(page);
            await EnterAsync(page);
        }

        Assert.Equal(!isRemembered, IsAskingForTheLogin(page));
        Assert.Equal("Could not reach PIUGAME, try again later", isRemembered ? Bar(page).Title : page.Find(".sn-login > .piu-notice p").TextContent);
        Assert.Empty(page.FindAll("[data-sn-run], .piu-login > .error"));
        Assert.Equal("The first 2 passes", Headline(page));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-003")]
    [InlineData(ImportStartOutcome.CoolingDown, true, "You can import again in 4 min.")]
    [InlineData(ImportStartOutcome.CoolingDown, false, "You can import again in 4 min.")]
    [InlineData(ImportStartOutcome.AlreadyRunning, true, "An import is already running.")]
    [InlineData(ImportStartOutcome.AlreadyRunning, false, "An import is already running.")]
    public async Task AnImportThatMayNotStartSaysWhyBeforeAnyLoginIsAskedFor(ImportStartOutcome why, bool isRemembered, string says)
    {
        Nights.Night(At(6, 25), Passes(2));
        if (isRemembered) ThisDeviceRemembers();
        Refusal = new ImportStartResult(why, TimeSpan.FromSeconds(200));
        var page = Live();

        await PressAsync(page);

        Assert.Equal((says, "Import options", "Import"), Bar(page));
        Assert.Equal((false, says), (IsAskingForTheLogin(page), Spoken(page)));
        NothingWasStarted();
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-003")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ThatAnotherIsRunningIsSaidOnlyWhileItRuns(bool isAnnounced)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        Refusal = new ImportStartResult(ImportStartOutcome.AlreadyRunning);
        var page = Live();
        await PressAsync(page);
        AMomentPasses();
        Assert.Equal("An import is already running.", Bar(page).Title);

        Refusal = null;
        if (isAnnounced) await HearAsync("Charts finished saving", mix: MixEnum.Phoenix);
        else AMomentPasses();

        Assert.Equal("Import your scores", Bar(page).Title);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    public void SomebodyNewIsInvitedWithTheLoginOpenOverDarkTowers()
    {
        var page = Live();

        Assert.Equal(("Sessions", "Import your scores"), (Title(page), Headline(page)));
        Assert.Equal("Every chart you have passed becomes a light here, and each session after this one adds its own.", page.Find(".sn-head > .piu-lede").TextContent);
        Assert.Single(page.FindAll(".piu-skyline[data-load=first]"));
        Assert.False(page.Find(".sn-login").HasAttribute("inert"));
        Assert.Empty(page.FindAll(".piu-importbar, dialog .piu-login"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    [Trait("Verifies", "IMPORT-006")]
    public async Task SeveralGameCardsAreAskedForWithTheActiveOneChosenAndThePickIsKept()
    {
        Cards = Two;
        var page = Live();
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.Equal("Choose a game card, then press Import again.", page.Find(".sn-login > .ask").TextContent);
        page.HasWhatItsScriptLooksFor("[data-sn-login] > .ask", "[data-sn-login] input[data-on]");
        Assert.Equal(["FIVEALT", "FIVEMAINThe active card on piugame.com"], page.FindAll(".piu-card-choice").Select(card => card.TextContent.Trim()));
        Assert.Equal("FIVEMAIN", page.Find(".piu-card-choice:has(input[data-on]) > b").TextContent);
        Assert.Empty(page.FindAll(".piu-login"));
        NothingWasStarted();

        await page.FindAll(".piu-card-choice input")[0].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = page.FindAll(".piu-card-choice input")[0].GetAttribute("value") });
        await EnterAsync(page);

        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.CardId == "2" && c.ExpectedGameTag == "FIVEALT" && c.Source == new TypedCredentialSource("player", "hunter2")), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(("2", "FIVEALT", "Import from the card FIVEALT"), (Settings["PhoenixScoreUpload__LastGameId"], Settings["PhoenixScoreUpload__LastGameTag"], Title(page)));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    [Trait("Verifies", "IMPORT-006")]
    public async Task ACardThatIsKeptIsReadWithoutAskingForAPickAndTheOthersAreRemembered()
    {
        Cards = Two;
        (Settings["PhoenixScoreUpload__LastGameId"], Settings["PhoenixScoreUpload__LastGameTag"]) = ("2", "FIVEALT");
        var page = Live();
        await TypeAsync(page);

        await EnterAsync(page);

        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.CardId == "2"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains("FIVEMAIN", Settings["PhoenixScoreUpload__GameCards"], StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    [Trait("Verifies", "IMPORT-006")]
    public async Task AKeptCardThatIsNotOnThisAccountIsAskedForAsIfNoneWereKept()
    {
        Cards = Two;
        (Settings["PhoenixScoreUpload__LastGameId"], Settings["PhoenixScoreUpload__LastGameTag"]) = ("9", "SOMEBODY");
        var page = Live();
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.Equal("Choose a game card, then press Import again.", page.Find(".sn-login > .ask").TextContent);
        NothingWasStarted();
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-009")]
    [InlineData(false, "Invalid username or password.")]
    [InlineData(true, "Could not reach PIUGAME, try again later")]
    public async Task ALoginThatFailsWhileTheCardsAreReadGoesNoFurther(bool isDown, string says)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidCredentialException("secret", isDown ? new HttpRequestException("secret") : null));
        var page = Live();
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.Equal(says, page.Find(isDown ? ".sn-login > .piu-notice p" : ".piu-login > .error").TextContent);
        Assert.Equal("player", page.Find("[name=username]").GetAttribute("value"));
        NothingWasStarted();
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    public async Task ALoginWithoutAGameProfileIsTakenAllTheSame()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new NoGameAccountAssociatedException());
        var page = Live();
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.Equal("Signing in", Headline(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    [Trait("Verifies", "SESSIMP-009")]
    public async Task SomebodyNewWhoseDeviceRemembersThePasswordNeedsOnlyThePress()
    {
        ThisDeviceRemembers();
        var page = Live();
        Assert.Empty(page.FindAll(".piu-login"));

        await PressAsync(page);

        Assert.Equal("Signing in", Headline(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    public async Task OnAPageWithoutABarItIsSaidAboveTheLogin()
    {
        LastRun = Ran(ImportOutcome.PiuGameError);
        var page = Live();
        Assert.Equal(("piugame.com stopped answering", "Nothing was lost. Try again in a few minutes."), (page.Find(".sn-notice b").TextContent, page.Find(".sn-notice p").TextContent));
        await TypeAsync(page);
        Refusal = new ImportStartResult(ImportStartOutcome.CoolingDown, TimeSpan.FromMinutes(5));

        await EnterAsync(page);

        Assert.Equal("You can import again in 5 min.", page.Find(".sn-notice b").TextContent);
        Assert.Equal("player", page.Find("[name=username]").GetAttribute("value"));
        NothingWasStarted();
    }
}
