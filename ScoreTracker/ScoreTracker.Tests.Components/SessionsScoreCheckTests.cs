using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsScoreCheckTests : SessionsOptionsTestBase
{
    [Theory]
    [Trait("Verifies", "CHECK-002")]
    [Trait("Verifies", "CHECK-003")]
    [Trait("Verifies", "BEST-008")]
    [InlineData("Import and check", false)]
    [InlineData("Deep scan", true)]
    public async Task OnePressStartsItWithTheRememberedPasswordAndTheBarTakesOver(string words, bool isDeep)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        (Settings["PhoenixScoreUpload__LastGameId"], Settings["PhoenixScoreUpload__LastGameTag"], Settings["Universal__RecordBrokenAsBest"]) = ("2", "FIVEALT", "False");
        var page = await WithTheOptionsAsync();

        await ButtonThatSays(page, words).ClickAsync(new MouseEventArgs());

        Assert.False(AreTheOptionsOpen(page));
        Assert.Equal(("Signing in to piugame.com", Leave, "Importing"), Bar(page));
        Mediator.Verify(m => m.Send(It.Is<StartImportCheckCommand>(c => c.DeepScan == isDeep && c.Mix == MixEnum.Phoenix2 && c.CardId == "2" && c.ExpectedGameTag == "FIVEALT" && !c.IncludeBroken && c.ChecksLogin && c.Source is StoredCredentialSource), It.IsAny<CancellationToken>()), Times.Once);
        NothingWasStarted();
    }

    [Fact]
    [Trait("Verifies", "CHECK-002")]
    public async Task ASecondPressBeforeTheOptionsAreGoneStartsNothingMore()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        var check = ButtonThatSays(page, "Import and check");

        await Task.WhenAll(check.ClickAsync(new MouseEventArgs()), check.ClickAsync(new MouseEventArgs()));

        Assert.False(IsAskingForTheLogin(page));
        Assert.Equal("Signing in to piugame.com", Bar(page).Title);
        Mediator.Verify(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "CHECK-002")]
    [InlineData("Import and check", false)]
    [InlineData("Deep scan", true)]
    public async Task WithoutAPasswordTheLoginOpensAndItsImportRunsWhatWasPressed(string words, bool isDeep)
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = await WithTheOptionsAsync();

        await ButtonThatSays(page, words).ClickAsync(new MouseEventArgs());
        Assert.Equal((false, true), (AreTheOptionsOpen(page), IsAskingForTheLogin(page)));
        Mediator.Verify(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        await TypeAsync(page);
        await EnterAsync(page);

        Mediator.Verify(m => m.Send(It.Is<StartImportCheckCommand>(c => c.DeepScan == isDeep && c.CardId == "1" && c.Source == new TypedCredentialSource("player", "hunter2")), It.IsAny<CancellationToken>()), Times.Once);
        NothingWasStarted();
    }

    [Fact]
    [Trait("Verifies", "CHECK-002")]
    public async Task AfterALoginThatWasClosedImportIsAnImportAgain()
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Deep scan").ClickAsync(new MouseEventArgs());
        await CloseAsync(page, ".sn-login");

        await PressAsync(page);
        await TypeAsync(page);
        await EnterAsync(page);

        Mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHECK-005")]
    public async Task WithNoneLeftTheDeepScanIsOffAndSaysWhenTheNextOnesCome()
    {
        Nights.Night(At(6, 25), Passes(2));
        DeepScansLeft = 0;

        var page = await WithTheOptionsAsync();

        Assert.True(ButtonThatSays(page, "Deep scan").HasAttribute("disabled"));
        Assert.False(ButtonThatSays(page, "Import and check").HasAttribute("disabled"));
        Assert.Equal("None left, next on 1 August", page.Find(".ways > span > small").TextContent);
    }

    [Theory]
    [Trait("Verifies", "CHECK-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheLastDeepScanSpentElsewhereIsSaidBeforeAnythingElse(bool isRemembered)
    {
        Nights.Night(At(6, 25), Passes(2));
        if (isRemembered) ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        (DeepScansLeft, Refusal) = (0, new ImportStartResult(ImportStartOutcome.AlreadyRunning));

        await ButtonThatSays(page, "Deep scan").ClickAsync(new MouseEventArgs());

        Assert.Equal(("None left, next on 1 August", "None left, next on 1 August", false), (Bar(page).Title, Spoken(page), IsAskingForTheLogin(page)));
        Mediator.Verify(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "CHECK-004")]
    [Trait("Verifies", "IMPORT-010")]
    [InlineData("Import and check", ImportStartOutcome.CoolingDown, "You can import again in 4 min.")]
    [InlineData("Import and check", ImportStartOutcome.AlreadyRunning, "An import is already running.")]
    [InlineData("Deep scan", ImportStartOutcome.AlreadyRunning, "An import is already running.")]
    [InlineData("Deep scan", ImportStartOutcome.CoolingDown, null)]
    public async Task ACheckWaitsAfterAnImportAndADeepScanDoesNot(string words, ImportStartOutcome why, string? says)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        Refusal = new ImportStartResult(why, TimeSpan.FromSeconds(200));

        await ButtonThatSays(page, words).ClickAsync(new MouseEventArgs());

        Assert.Equal(says ?? "Signing in to piugame.com", Bar(page).Title);
        Mediator.Verify(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(says == null ? 1 : 0));
    }

    [Theory]
    [Trait("Verifies", "CHECK-004")]
    [InlineData(ImportCheckStartOutcome.NoDeepScansLeft, "None left, next on 1 August", false)]
    [InlineData(ImportCheckStartOutcome.AlreadyRunning, "An import is already running.", false)]
    [InlineData(ImportCheckStartOutcome.CoolingDown, "You can import again in 4 min.", false)]
    [InlineData(ImportCheckStartOutcome.InvalidCredentials, "Invalid username or password.", true)]
    [InlineData(ImportCheckStartOutcome.CredentialUnlockFailed, "Import your scores", true)]
    public async Task WhateverTurnsItAwayAtThePressThePageIsFreeAgain(ImportCheckStartOutcome why, string says, bool asksForTheLogin)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        CheckAnswers = why;
        var page = await WithTheOptionsAsync();

        await ButtonThatSays(page, "Deep scan").ClickAsync(new MouseEventArgs());

        Assert.Equal((says, "Import"), (Bar(page).Title, Bar(page).Button));
        Assert.Equal((asksForTheLogin, "The first 2 passes"), (IsAskingForTheLogin(page), Headline(page)));
        Assert.Empty(page.FindAll("[data-sn-run]"));
    }

    [Fact]
    [Trait("Verifies", "CHECK-004")]
    public async Task ATypedLoginForTheLastDeepScanSpentMeanwhileSaysSo()
    {
        Nights.Night(At(6, 25), Passes(2));
        CheckAnswers = ImportCheckStartOutcome.NoDeepScansLeft;
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Deep scan").ClickAsync(new MouseEventArgs());
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.Equal(("None left, next on 1 August", false), (Bar(page).Title, IsAskingForTheLogin(page)));
        Assert.Empty(page.FindAll("[data-sn-run]"));
    }

    [Fact]
    [Trait("Verifies", "CHECK-004")]
    public async Task ASiteThatCannotBeReachedIsNoWrongPassword()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        Mediator.Setup(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("secret"));
        var page = await WithTheOptionsAsync();

        await ButtonThatSays(page, "Import and check").ClickAsync(new MouseEventArgs());

        Assert.Equal(("Could not reach PIUGAME, try again later", false), (Bar(page).Title, IsAskingForTheLogin(page)));
        Assert.Empty(page.FindAll("[data-sn-run]"));
    }

    [Fact]
    [Trait("Verifies", "CHECK-007")]
    public async Task ADeepScanTheSiteHasNoRoomForEndsOnThePage()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Deep scan").ClickAsync(new MouseEventArgs());

        await HearItFailAsync(ImportFailure.NoRoomForADeepScan);

        page.WaitForAssertion(() => Assert.Equal(("Another deep scan is running — try again in a few minutes", "Import options", "Import"), Bar(page)));
        Assert.Equal("The first 2 passes", Headline(page));
        Assert.Empty(page.FindAll("[data-sn-run]"));
    }

    [Fact]
    [Trait("Verifies", "CHECK-014")]
    public async Task TheBarSaysEachStepOfACheckAndTheSavedScoresStayOn()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Import and check").ClickAsync(new MouseEventArgs());
        await HearItReadAsync(1);
        await HearItSaveAsync(1, 1, Scored(Nights.Chart(ChartType.Single, 20)));

        await HearAsync("Reading your play data (4 of 20)", ImportStep.Counting(5, 20));
        Assert.Equal(("Counting your scores level by level (5 of 20)", Leave, "Importing"), Bar(page));
        Assert.Equal(("1 new pass", "3"), (Headline(page), Total(page)));
        Assert.Null(page.Find(".piu-importbar .track").GetAttribute("aria-valuenow"));

        await HearAsync("Re-reading level 18 (page 2)", ImportStep.Reading(7));
        Assert.Equal(("Reading page 7", "1 new pass"), (Bar(page).Title, Headline(page)));

        await HearItSaveAsync(1, 2, Scored(Nights.Chart(ChartType.Single, 18)));
        Assert.Equal(("1 of 2 saved", "2 new passes"), (Bar(page).Title, Headline(page)));
    }

    [Fact]
    [Trait("Verifies", "CHECK-014")]
    public async Task WithNothingNewYetTheHeadlineSaysWhatIsTrue()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Deep scan").ClickAsync(new MouseEventArgs());

        await HearAsync("Reading your play data", ImportStep.Counting(1, 20));
        Assert.Equal(("Importing", "Each new score switches on here."), (Headline(page), page.Find(".sn-head > .piu-lede").TextContent));

        await HearAsync("Reading every page of your best scores (page 12)", ImportStep.ReadingEveryPage(12));
        Assert.Equal(("Reading every page of your best scores (page 12)", "Reading page 12"), (Bar(page).Title, Headline(page)));
    }

    [Theory]
    [Trait("Verifies", "CHECK-015")]
    [InlineData(3, 2_851, "Added 3 scores PIUGAME had that were missing here.", "Import options")]
    [InlineData(0, 2_851, "Nothing missing", "All 2,851 scores match piugame.com. Import options")]
    public async Task TheResultStandsInTheBarOfEveryOpenPage(int added, int counted, string title, string note)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var another = Live();
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Import and check").ClickAsync(new MouseEventArgs());
        await HearItEndAsync();

        await HearTheCheckEndAsync(added, counted);

        foreach (var open in new[] { page, another })
        {
            open.WaitForAssertion(() => Assert.Equal((title, note, "Import"), Bar(open)));
            Assert.Equal("ok", open.Find(".piu-importbar").GetAttribute("data-tone"));
            Assert.StartsWith(title, Spoken(open), StringComparison.Ordinal);
            Assert.Equal("The first 2 passes", Headline(open));
        }

        Assert.Equal("Import your scores", Bar(Live()).Title);
    }

    [Fact]
    [Trait("Verifies", "CHECK-015")]
    public async Task TheResultOfAnotherMixIsNoNewsAndTheNextImportTakesItAway()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = Live();
        await HearTheCheckEndAsync(0, 700, MixEnum.Phoenix);
        Assert.Equal("Import your scores", Bar(page).Title);

        await HearTheCheckEndAsync(0, 700);
        page.WaitForAssertion(() => Assert.Equal("Nothing missing", Bar(page).Title));
        await PressAsync(page);
        await HearItEndAsync();

        page.WaitForAssertion(() => Assert.Equal("Nothing new", Bar(page).Title));
    }

    [Fact]
    [Trait("Verifies", "CHECK-015")]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task WhatACheckAddedIsInTheSessionShown()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = await WithTheOptionsAsync();
        await ButtonThatSays(page, "Import and check").ClickAsync(new MouseEventArgs());
        var added = Charts(3, level: 18);
        await HearAsync("Re-reading level 18 (page 1)", ImportStep.Reading(1));
        await HearItSaveAsync(3, 3, added.Select(chart => Scored(chart)).ToArray());
        ItIsStored(At(7, 12), Passed(added));

        await HearItEndAsync();
        await HearTheCheckEndAsync(3, 5);

        page.WaitForAssertion(() => Assert.Equal(("Added 3 scores PIUGAME had that were missing here.", "3 new passes", "5"), (Bar(page).Title, Headline(page), Total(page))));
    }
}
