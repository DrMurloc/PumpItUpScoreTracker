using System;
using System.Net.Http;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ScoreImportTests : ImportTestBase
{
    private ScoreImport ImportIn(ImportPlace place, MixEnum mix = MixEnum.Phoenix2)
    {
        var import = Services.GetRequiredService<ScoreImport>();
        import.WorkOn(mix);
        import.Follow(place, change => change());
        return import;
    }

    private ScoreImport WithTheLoginTyped(ImportPlace place = ImportPlace.Menu, bool remembers = false)
    {
        var import = ImportIn(place);
        import.Username = "player";
        import.Password = "hunter2";
        import.Remembers = remembers;
        return import;
    }

    private static void TheLoginIsStillThere(ScoreImport import, bool remembers)
    {
        Assert.Equal(("player", "hunter2", remembers), (import.Username, import.Password, import.Remembers));
        Assert.Equal(ImportStage.Ready, import.Stage);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "IMPORT-015")]
    public async Task ATickedLoginIsKeptOnceTheSiteHasTakenItAndNotBefore()
    {
        var import = WithTheLoginTyped(remembers: true);
        var answer = GivenAnAnswerThatTakesItsTime();

        var press = import.StartWithTypedLogin();
        Assert.Equal(ImportStage.Running, import.Stage);
        NothingIsKept();
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;

        Mediator.Verify(m => m.Send(It.Is<StoreImportCredentialCommand>(c =>
            c.Username.Reveal() == "player" && c.Password.Reveal() == "hunter2"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("sealed", OnDevice?.Ciphertext);
        Assert.True(import.HasSavedLogin);
        Assert.Equal((ImportStage.Running, null), (import.Stage, import.Error));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    public async Task ALoginNobodyAskedToRememberIsNotKept()
    {
        await WithTheLoginTyped().StartWithTypedLogin();

        NothingIsKept();
    }

    [Theory]
    [InlineData(ImportPlace.Menu, "")]
    [InlineData(ImportPlace.Widget, "hunter2")]
    [Trait("Verifies", "MENUIMP-009")]
    public async Task OnceItIsTakenTheMenuLetsGoOfTheLoginThatWasSent(ImportPlace place, string left)
    {
        var import = WithTheLoginTyped(place);

        await import.StartWithTypedLogin();

        Assert.Equal(left, import.Password);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    public async Task WhatIsTypedAfterThePressIsNeitherKeptNorDropped()
    {
        var import = WithTheLoginTyped(remembers: true);
        var answer = GivenAnAnswerThatTakesItsTime();
        var press = import.StartWithTypedLogin();

        import.Password = "hunter3";
        answer.SetResult(new ImportStartResult(ImportStartOutcome.Started));
        await press;
        await HearAnErrorAsync("It failed.");

        Assert.Equal(("player", "hunter3"), (import.Username, import.Password));
        Mediator.Verify(m => m.Send(It.Is<StoreImportCredentialCommand>(c => c.Password.Reveal() == "hunter2"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(ImportStartOutcome.InvalidCredentials)]
    [InlineData(ImportStartOutcome.AlreadyRunning)]
    [InlineData(ImportStartOutcome.CoolingDown)]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ARefusedPressKeepsNothingAndLosesNothingTyped(ImportStartOutcome outcome)
    {
        GivenTheAnswer(outcome, TimeSpan.FromMinutes(4));
        var import = WithTheLoginTyped(remembers: true);

        Assert.Equal(outcome, await import.StartWithTypedLogin());

        NothingIsKept();
        TheLoginIsStillThere(import, remembers: true);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    public async Task ALoginThatCannotBeSealedIsSaidAndTheImportGoesOn()
    {
        Mediator.Setup(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("the vault is closed"));
        var import = WithTheLoginTyped(remembers: true);

        await import.StartWithTypedLogin();
        await HearAsync("Reading page 1 (Best Scores)");

        Assert.Equal((ImportStage.Running, "Could not save your password", false), (import.Stage, import.Error, import.HasSavedLogin));
        Assert.Null(OnDevice);
        await HearAsync("Charts finished saving", 2);
        Assert.Equal((ImportStage.Done, "Could not save your password"), (import.Stage, import.Error));
    }

    [Theory]
    [InlineData(ImportPlace.Menu, true)]
    [InlineData(ImportPlace.Widget, false)]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "QUICKREC-007")]
    public async Task OnlyTheMenuHasTheLoginCheckedBeforeTheImportBegins(ImportPlace place, bool isChecked)
    {
        await WithTheLoginTyped(place).StartWithTypedLogin();

        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.ChecksLogin == isChecked), It.IsAny<CancellationToken>()), Times.Once);
    }

    public static TheoryData<Exception> WaysTheSiteCannotBeAsked()
    {
        return new TheoryData<Exception>
        {
            new HttpRequestException("Bounced to https://am-pass.test/ssoc?ticket=secret"),
            new TaskCanceledException("secret"),
            new InvalidCredentialException("secret", new HttpRequestException("secret"))
        };
    }

    [Theory]
    [MemberData(nameof(WaysTheSiteCannotBeAsked))]
    [Trait("Verifies", "MENUIMP-010")]
    [Trait("Verifies", "IMPORT-014")]
    public async Task FromTheMenuASiteThatCannotBeAskedIsSaidAndNothingTypedIsLost(Exception outage)
    {
        GivenThatTheSignInEndsIn(outage);
        var import = WithTheLoginTyped(remembers: true);

        Assert.Null(await import.StartWithTypedLogin());

        Assert.Equal("Could not reach PIUGAME, try again later", import.Error);
        NothingIsKept();
        TheLoginIsStillThere(import, remembers: true);
        Assert.DoesNotContain("secret", WhatWasLogged());
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-008")]
    public async Task TheExplanationIsShownUntilItIsAcceptedAndNeverAfterwards()
    {
        var import = WithTheLoginTyped();
        var shown = 0;
        Task<bool> Explain(bool isAccepted)
        {
            shown++;
            return Task.FromResult(isAccepted);
        }

        Assert.False(await import.MayRemember(() => Explain(false)));
        Assert.DoesNotContain("RememberPasswordConsent", Settings.Keys);
        Assert.True(await import.MayRemember(() => Explain(true)));
        Assert.True(await import.MayRemember(() => Explain(false)));

        Assert.Equal(2, shown);
        Assert.Equal("1", Settings["RememberPasswordConsent"]);
        TheLoginIsStillThere(import, remembers: false);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-007")]
    public async Task StartingOverDropsWhatWasTypedAndWhatWasSaid()
    {
        GivenTheAnswer(ImportStartOutcome.InvalidCredentials);
        var import = WithTheLoginTyped(remembers: true);
        await import.StartWithTypedLogin();

        import.StartOver();

        Assert.Equal(("", "", false, null), (import.Username, import.Password, import.Remembers, import.Error));
        Assert.False(import.HasTypedLogin);
    }

    [Theory]
    [InlineData("player", "", false)]
    [InlineData("", "hunter2", false)]
    [InlineData("  ", "hunter2", false)]
    [InlineData("player", "hunter2", true)]
    [Trait("Verifies", "MENUIMP-006")]
    public void ALoginIsTypedOnceBothFieldsHoldSomething(string username, string password, bool isTyped)
    {
        var import = ImportIn(ImportPlace.Menu);
        import.Username = username;
        import.Password = password;

        Assert.Equal(isTyped, import.HasTypedLogin);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-003")]
    public async Task ItReadsTheCardAndTheBrokenScoreChoiceTheAccountHasKept()
    {
        Settings["PhoenixScoreUpload__LastGameId"] = "9990002";
        Settings["PhoenixScoreUpload__LastGameTag"] = "THREEALT";
        Settings[BrokenScorePreference.SettingKey] = "False";
        GivenASavedLogin();

        await ImportIn(ImportPlace.Menu).StartWithSavedLogin();

        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Mix == MixEnum.Phoenix2 && c.CardId == "9990002" &&
            c.ExpectedGameTag == "THREEALT" && !c.IncludeBroken && c.Source == new StoredCredentialSource(OnDevice!.KeyId, "sealed")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-003")]
    [Trait("Verifies", "QUICKREC-011")]
    public async Task AnImportFromTheMenuShowsInTheWidgetOfItsMixAndOneFromAWidgetInNoOther()
    {
        GivenASavedLogin();
        var menu = ImportIn(ImportPlace.Menu);
        var widget = ImportIn(ImportPlace.Widget);
        var secondWidget = ImportIn(ImportPlace.Widget);
        var widgetOfAnotherMix = ImportIn(ImportPlace.Widget, MixEnum.Phoenix);

        await widget.StartWithSavedLogin();
        Assert.Equal((ImportStage.Ready, ImportStage.Ready), (secondWidget.Stage, menu.Stage));
        await HearAsync("Logging In");
        Assert.Equal((ImportStage.Ready, ImportStage.Running), (secondWidget.Stage, menu.Stage));
        await HearAsync("Charts finished saving", 3);

        menu.WorkOn(MixEnum.Phoenix2);
        await menu.StartWithSavedLogin();
        Assert.Equal((ImportStage.Running, "Starting import…", 0), (widget.Stage, widget.Status, widget.Imported));
        Assert.Equal(ImportStage.Ready, widgetOfAnotherMix.Stage);
        await HearAsync("Charts finished saving", 1);
        Assert.Equal((ImportStage.Done, 1), (widget.Stage, widget.Imported));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-003")]
    public async Task APasswordOneOfThemRemembersOrForgetsShowsOnTheOther()
    {
        var menu = ImportIn(ImportPlace.Menu);
        var widget = ImportIn(ImportPlace.Widget);
        await menu.ReadSavedLogin();
        await widget.ReadSavedLogin();

        menu.Username = "player";
        menu.Password = "hunter2";
        menu.Remembers = true;
        await menu.StartWithTypedLogin();
        Assert.True(widget.HasSavedLogin);

        await widget.ForgetHere();
        Assert.False(menu.HasSavedLogin);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-015")]
    [Trait("Verifies", "IMPORT-017")]
    public async Task RememberingAndForgettingNeverWaitForAnotherPageWhoseBrowserIsGone()
    {
        await ImportIn(ImportPlace.Widget).ReadSavedLogin();
        Device.Setup(d => d.Read(It.IsAny<CancellationToken>())).Returns(new TaskCompletionSource<StoredCredentialBlob?>().Task);
        var menu = WithTheLoginTyped(remembers: true);

        var press = menu.StartWithTypedLogin();
        Assert.True(press.IsCompletedSuccessfully);
        Assert.Equal((ImportStage.Running, true), (menu.Stage, menu.HasSavedLogin));

        var forgetting = menu.ForgetHere();
        Assert.True(forgetting.IsCompletedSuccessfully);
        Assert.False(menu.HasSavedLogin);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    [Trait("Verifies", "MENUIMP-005")]
    [Trait("Verifies", "IMPORT-017")]
    public async Task ForgettingClearsThisDeviceAndEveryCopyOnlyWhenAsked(bool isEverywhere, int copiesCleared)
    {
        GivenASavedLogin();
        var import = ImportIn(ImportPlace.Menu);
        await import.ReadSavedLogin();

        await (isEverywhere ? import.ForgetEverywhere() : import.ForgetHere());

        Assert.Null(OnDevice);
        Assert.False(import.HasSavedLogin);
        Mediator.Verify(m => m.Send(It.IsAny<ForgetAllImportCredentialsCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(copiesCleared));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-013")]
    public async Task NothingIsReadBeforeItIsAskedForNotEvenWhenAPasswordChangesElsewhere()
    {
        GivenASavedLogin();
        var menu = ImportIn(ImportPlace.Menu);

        await ImportIn(ImportPlace.Widget).ForgetHere();
        await HearAsync("Logging In");

        Assert.False(menu.HasRead);
        Device.Verify(d => d.Read(It.IsAny<CancellationToken>()), Times.Never);
        UiSettings.Verify(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-011")]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task TheMenuShowsAnImportOfAnotherMixWhileItRunsAndNoneOfItAfterwards()
    {
        var menu = ImportIn(ImportPlace.Menu, MixEnum.Phoenix);

        await HearAsync("Saving chart result 10 of 12", 10);
        Assert.Equal((ImportStage.Running, "Saving chart result 10 of 12"), (menu.Stage, menu.Status));
        await HearAsync("Charts finished saving");

        Assert.Equal((ImportStage.Ready, null), (menu.Stage, menu.Error));
    }
}
