using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsImportOptionsTests : SessionsOptionsTestBase
{
    [Fact]
    [Trait("Verifies", "SESSIMP-011")]
    [Trait("Verifies", "CHECK-001")]
    [Trait("Verifies", "IMPORT-002")]
    [Trait("Verifies", "SHEET-001")]
    public async Task TheBarOpensThemWithEveryPartInItsPlaceAndFourFoldsShut()
    {
        Nights.Night(At(6, 25), Passes(2));
        Settings["PhoenixScoreUpload__GameCards"] = TwoCards;

        var page = await WithTheOptionsAsync();

        Assert.True(AreTheOptionsOpen(page));
        Assert.Equal(["Score check", "Game Card", "Record broken scores as your best", "Password", "Recent imports", "Import without your password", "A spreadsheet of scores", "What happens to your password"], Parts(page));
        Assert.All(page.FindAll(".sn-options details"), fold => Assert.False(fold.HasAttribute("open")));
        Assert.Equal("/CommunityTools", page.Find(".sn-options > p a").GetAttribute("href"));
        Assert.StartsWith("Finds scores piugame.com has that never made it here, and adds them.", page.Find(".sn-options h3 + p").TextContent);
        Assert.Equal(("Import and check", "Deep scan", "1 left this month"), (page.Find(".sn-options .ways > button").TextContent.Trim(), page.Find(".sn-options .ways > span > button").TextContent.Trim(), page.Find(".sn-options .ways > span > small").TextContent));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-011")]
    [InlineData(null)]
    [InlineData("""{"Phoenix2":[{"GameTag":"TWELVE","Id":"1","IsActive":true}],"Phoenix":[{"GameTag":"A","Id":"2","IsActive":true},{"GameTag":"B","Id":"3","IsActive":false}]}""")]
    public async Task WithOneCardOnThisMixThereIsNoneToChoose(string? kept)
    {
        Nights.Night(At(6, 25), Passes(2));
        if (kept != null) Settings["PhoenixScoreUpload__GameCards"] = kept;

        var page = await WithTheOptionsAsync();

        Assert.Equal(["Score check", "Record broken scores as your best"], Parts(page).Take(2));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-011")]
    [Trait("Verifies", "CHECK-001")]
    public async Task SomebodyNewOpensThemFromTheLoginAndThereIsNoCheckYet()
    {
        var page = Live();

        await PressAsync(page, ".sn-login", "Import options");
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".sn-options")));

        Assert.Equal("Record broken scores as your best", Parts(page)[0]);
        Assert.Equal(("No imports yet.", "The first one shows here once it has run."), (page.Find(".sn-options summary small").TextContent, page.Find(".sn-options details p").TextContent));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-011")]
    public async Task FromTheLoginOverThePageTheyComeBackToItWithWhatWasTyped()
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);

        await PressAsync(page, ".sn-login", "Import options");
        await CloseAsync(page, ".sn-login");
        Assert.True(AreTheOptionsOpen(page));
        await CloseAsync(page, ".sn-options");

        Assert.False(AreTheOptionsOpen(page));
        Assert.StartsWith("open", page.Find("dialog:has(.sn-login)").GetAttribute("data-wish"), StringComparison.Ordinal);
        await EnterAsync(page);
        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Source == new TypedCredentialSource("player", "hunter2")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-011")]
    [Trait("Verifies", "IMPORT-003")]
    [InlineData(true)]
    [InlineData(false)]
    public void TheOldAddressOpensThemOnceThereIsASessionAndLeavesTheLoginFreeBefore(bool hasASession)
    {
        if (hasASession) Nights.Night(At(6, 25), Passes(2));

        var page = LiveFromTheOldAddress();

        Assert.Equal((hasASession, !hasASession), (page.FindAll(".sn-options").Count == 1 && AreTheOptionsOpen(page), page.FindAll(".sn-none .sn-login").Count == 1));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-012")]
    [Trait("Verifies", "CHECK-002")]
    [Trait("Verifies", "BEST-009")]
    public async Task WhileAnImportRunsWhatWouldChangeItIsOffAndSaysWhy()
    {
        Nights.Night(At(6, 25), Passes(2));
        Settings["PhoenixScoreUpload__GameCards"] = TwoCards;
        ThisDeviceRemembers();
        var page = Live();
        await PressAsync(page);

        await OpenTheOptionsAsync(page);

        Assert.All(["Import and check", "Deep scan", "Forget here", "Forget everywhere"], words => Assert.True(ButtonThatSays(page, words).HasAttribute("disabled"), words));
        Assert.All(page.FindAll(".sn-options .rows :is(select, input)"), field => Assert.True(field.HasAttribute("disabled")));
        Assert.Equal("An import is already running.", page.Find(".sn-options > section > [role=status]").TextContent);
        Assert.All(page.FindAll(".sn-options .folds :is(input, button)"), usable => Assert.False(usable.HasAttribute("disabled"), usable.TextContent));

        await HearItEndAsync();

        page.WaitForAssertion(() => Assert.False(ButtonThatSays(page, "Import and check").HasAttribute("disabled")));
        Assert.Empty(page.FindAll(".sn-options > section > [role=status]"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-012")]
    [Trait("Verifies", "CHECK-002")]
    public async Task AnImportOnAnotherMixTurnsThemOffTooUntilItEnds()
    {
        Nights.Night(At(6, 25), Passes(2));
        Refusal = new ImportStartResult(ImportStartOutcome.AlreadyRunning);
        var page = await WithTheOptionsAsync();
        Assert.True(ButtonThatSays(page, "Import and check").HasAttribute("disabled"));
        Assert.Equal("The first 2 passes", Headline(page));

        await HearAsync("Charts finished saving", mix: MixEnum.Phoenix);
        page.WaitForAssertion(() => Assert.False(ButtonThatSays(page, "Import and check").HasAttribute("disabled")));

        await HearAsync("Importing your scores…", mix: MixEnum.Phoenix);
        page.WaitForAssertion(() => Assert.Equal("An import is already running.", page.Find(".sn-options > section > [role=status]").TextContent));
        Assert.Equal("The first 2 passes", Headline(page));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-012")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenedWhileTheWidgetSignsInTheyAreOnAgainOnceThatImportIsOver(bool isTaken)
    {
        Nights.Night(At(6, 25), Passes(2));
        Refusal = new ImportStartResult(ImportStartOutcome.AlreadyRunning);
        var page = await WithTheOptionsAsync();
        Assert.True(ButtonThatSays(page, "Import and check").HasAttribute("disabled"));

        if (isTaken)
        {
            await HearItReadAsync(1);
            Refusal = null;
            await HearItEndAsync();
        }
        else
        {
            Refusal = null;
            AMomentPasses();
        }

        page.WaitForAssertion(() => Assert.False(ButtonThatSays(page, "Import and check").HasAttribute("disabled")));
        Assert.Empty(page.FindAll(".sn-options > section > [role=status]"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-012")]
    public async Task DuringAFirstImportTheyStillSayWhyWithoutACheck()
    {
        ThisDeviceRemembers();
        var page = Live();
        await PressAsync(page);

        await OpenTheOptionsAsync(page);

        Assert.Equal(("Record broken scores as your best", "An import is already running."), (Parts(page)[0], page.Find(".sn-options > section > [role=status]").TextContent));
    }

    [Fact]
    [Trait("Verifies", "IMPORT-006")]
    [Trait("Verifies", "IMPORT-016")]
    [Trait("Verifies", "MENUIMP-003")]
    public async Task AnotherCardIsReadWithARememberedPassword()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        (Settings["PhoenixScoreUpload__LastGameId"], Settings["PhoenixScoreUpload__LastGameTag"], Settings["PhoenixScoreUpload__GameCards"]) = ("1", "FIVEMAIN", TwoCards);
        var page = await WithTheOptionsAsync();
        Assert.Equal("FIVEMAIN", page.Find(".sn-options select option[data-on]").TextContent.Trim());

        await page.Find(".sn-options select").ChangeAsync(new ChangeEventArgs { Value = page.FindAll(".sn-options select option")[1].GetAttribute("value") });
        Assert.Equal(("2", "FIVEALT"), (Settings["PhoenixScoreUpload__LastGameId"], Settings["PhoenixScoreUpload__LastGameTag"]));
        await CloseAsync(page, ".sn-options");
        await PressAsync(page);

        Mediator.Verify(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.CardId == "2" && c.ExpectedGameTag == "FIVEALT" && c.Source is StoredCredentialSource), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(page.FindAll(".sn-notice"));
    }

    [Fact]
    [Trait("Verifies", "IMPORT-006")]
    public async Task TheCardsASignInFindsAreKeptForItsMixAndTheOtherMixKeepsItsOwn()
    {
        Settings["PhoenixScoreUpload__GameCards"] = """{"Phoenix":[{"GameTag":"OLD","Id":"7","IsActive":true},{"GameTag":"OLDER","Id":"8","IsActive":false}]}""";
        Cards = [new("FIVEALT", "2", false), new("FIVEMAIN", "1", true)];
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        await PressAsync(page);
        await TypeAsync(page);
        await EnterAsync(page);

        await OpenTheOptionsAsync(page);

        Assert.Equal(["FIVEALT", "FIVEMAIN"], page.FindAll(".sn-options select option").Select(card => card.TextContent.Trim()));
        Assert.Contains("OLDER", Settings["PhoenixScoreUpload__GameCards"], StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", string.Concat(Settings.Values), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-018")]
    [Trait("Verifies", "MERGE-002")]
    public async Task ACardThatAnotherAccountCarriesInvitesAMergeThatComesBackHere()
    {
        Nights.Night(At(6, 25), Passes(2));
        Settings["PhoenixScoreUpload__GameCards"] = TwoCards;
        var second = Guid.NewGuid();
        Twins.Add(("FIVEALT", Person(second, "SECOND")));
        Twins.Add(("FIVEMAIN", Person(Reno, "RENO")));
        var page = await WithTheOptionsAsync();

        await page.Find(".sn-options select").ChangeAsync(new ChangeEventArgs { Value = page.FindAll(".sn-options select option")[1].GetAttribute("value") });

        Assert.Equal("An account with game tag FIVEALT already exists, is that you?", page.Find(".sn-options .piu-notice p").TextContent);
        Assert.Equal($"/Account/Merge?with={second}&returnUrl=%2FPlayer%2F{Reno}%2FSessions", page.Find(".sn-options .piu-notice a").GetAttribute("href"));

        await page.Find(".sn-options select").ChangeAsync(new ChangeEventArgs { Value = page.FindAll(".sn-options select option")[0].GetAttribute("value") });
        Assert.Empty(page.FindAll(".piu-notice"));
    }

    [Fact]
    [Trait("Verifies", "IMPORT-018")]
    public async Task TheCardOfAFirstImportInvitesOverThePageToo()
    {
        Twins.Add(("NIGHTJAR", Person(Guid.NewGuid(), "SECOND")));
        var page = Live();
        await TypeAsync(page);

        await EnterAsync(page);

        Assert.Equal(("Signing in", "An account with game tag NIGHTJAR already exists, is that you?"), (Headline(page), page.Find(".sn-notice p").TextContent));
    }

    [Theory]
    [Trait("Verifies", "BEST-009")]
    [InlineData(MixEnum.Phoenix, null, false)]
    [InlineData(MixEnum.Phoenix2, null, true)]
    [InlineData(MixEnum.Phoenix, "True", true)]
    [InlineData(MixEnum.Phoenix2, "False", false)]
    public async Task TheBrokenScoresFollowTheMixUntilTheyAreChosen(MixEnum mix, string? chosen, bool isOn)
    {
        (Nights, InView) = (new SkylineNights(mix), mix);
        Nights.Night(At(6, 25), Passes(2));
        if (chosen != null) Settings["Universal__RecordBrokenAsBest"] = chosen;
        var page = await WithTheOptionsAsync();
        Assert.Equal(isOn, page.Find(".sn-options [role=switch]").HasAttribute("data-on"));
        Assert.Contains("A pass always wins, and a stage break never counts.", page.Find(".sn-options .piu-setting .note").TextContent);

        await page.Find(".sn-options [role=switch]").ChangeAsync(new ChangeEventArgs { Value = !isOn });

        Assert.Equal($"{!isOn}", Settings["Universal__RecordBrokenAsBest"]);
    }

    [Theory]
    [Trait("Verifies", "IMPORT-017")]
    [InlineData("Forget here", "Forgotten on this device. An import asks for it.", 0)]
    [InlineData("Forget everywhere", "Forgotten on every device. An import asks for it.", 1)]
    public async Task ThePasswordIsForgottenHereOrEverywhereAndTheNextImportAsksForIt(string how, string says, int everywhere)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        Device.Setup(d => d.Clear(It.IsAny<CancellationToken>())).Callback(() => OnDevice = null).Returns(Task.CompletedTask);
        var page = await WithTheOptionsAsync();
        Assert.Equal("Saved on this device, sealed. Only an import opens it.", page.Find(".password p").TextContent);

        await ButtonThatSays(page, how).ClickAsync(new());

        Assert.Equal(says, page.Find(".password p").TextContent);
        Assert.Empty(page.FindAll(".password button"));
        Assert.Null(OnDevice);
        Mediator.Verify(m => m.Send(It.IsAny<ForgetAllImportCredentialsCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(everywhere));
        await CloseAsync(page, ".sn-options");
        await PressAsync(page);
        Assert.True(IsAskingForTheLogin(page));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-003")]
    public async Task RecentImportsSaysWhenWhatHowItEndedAndHowMany()
    {
        Nights.Night(At(6, 25), Passes(2));
        Runs.AddRange([
            Run(ImportKind.Standard, MixEnum.Phoenix2, At(6, 25, 23, 55), ImportOutcome.Completed, TimeSpan.FromSeconds(141), 1_041),
            Run(ImportKind.Check, MixEnum.Phoenix, At(6, 24, 22, 5), ImportOutcome.PiuGameError),
            Run(ImportKind.DeepScan, MixEnum.Phoenix2, At(6, 23, 21, 0), ImportOutcome.Completed, TimeSpan.FromMinutes(75), 1),
            Run(ImportKind.Standard, MixEnum.Phoenix2, At(6, 22, 1, 5), ImportOutcome.CredentialRejected),
            Run(ImportKind.Standard, MixEnum.Phoenix2, At(6, 21, 1, 5), ImportOutcome.PiuScoresError),
            Run(ImportKind.Standard, MixEnum.Phoenix2, At(6, 20, 1, 5), ImportOutcome.Interrupted),
            Run(ImportKind.Standard, MixEnum.Phoenix2, At(6, 19, 1, 5), null)
        ]);

        var page = await WithTheOptionsAsync();

        Assert.Equal("The last 7", page.Find(".sn-options summary small").TextContent);
        Assert.Equal([
            "Thu 25 Jun, 11:55 pm|Import, Phoenix 2. Finished in 2:21|1,041 scores",
            "Wed 24 Jun, 10:05 pm|Import and check, Phoenix. phoenix.piugame.com|",
            "Tue 23 Jun, 9:00 pm|Deep scan, Phoenix 2. Finished in 1:15:00|1 score",
            "Mon 22 Jun, 1:05 am|Import, Phoenix 2. Sign-in refused|",
            "Sun 21 Jun, 1:05 am|Import, Phoenix 2. PIU Scores|",
            "Sat 20 Jun, 1:05 am|Import, Phoenix 2. Unfinished|",
            "Fri 19 Jun, 1:05 am|Import, Phoenix 2. Unfinished|"
        ], page.FindAll(".sn-options .piu-listrow").Select(row => $"{row.QuerySelector(".title")!.TextContent}|{row.QuerySelector(".note")!.TextContent}|{row.QuerySelector(".end")?.TextContent.Trim()}"));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-003")]
    public async Task TheRunThatJustEndedHereReadsJustNow()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        Runs.Add(Run(ImportKind.Standard, MixEnum.Phoenix2, At(6, 25, 23, 55), ImportOutcome.Completed, scores: 0));
        var page = Live();
        await PressAsync(page);
        await HearItEndAsync();

        await OpenTheOptionsAsync(page);

        Assert.Equal(("The last one", "Just now"), (page.Find(".sn-options summary small").TextContent, page.Find(".sn-options .piu-listrow .title").TextContent));
    }

    [Theory]
    [Trait("Verifies", "SHEET-013")]
    [InlineData(MixEnum.Phoenix, "phoenix.piugame.com")]
    [InlineData(MixEnum.Phoenix2, "piugame.com")]
    public async Task TheScriptIsBuiltForTheMixsSiteAndThePagesChosen(MixEnum mix, string site)
    {
        (Nights, InView) = (new SkylineNights(mix), mix);
        Nights.Night(At(6, 25), Passes(2));
        var page = await WithTheOptionsAsync();
        Assert.Equal(("The last", "1"), (page.FindAll(".sn-how input")[1].GetAttribute("placeholder"), page.FindAll(".sn-how input")[0].GetAttribute("value")));
        Assert.All([$"const site = \"{site}\";", "const firstPage = 1;", "const lastPage = null;"], line => Assert.Contains(line, Script(page), StringComparison.Ordinal));

        await page.FindAll(".sn-how input")[0].ChangeAsync(new ChangeEventArgs { Value = "3" });
        await page.FindAll(".sn-how input")[1].ChangeAsync(new ChangeEventArgs { Value = "5" });

        Assert.All(["const firstPage = 3;", "const lastPage = 5;"], line => Assert.Contains(line, Script(page), StringComparison.Ordinal));
        Assert.Equal("Copied. Paste it into the console.", page.Find(".sn-how [data-copy]").GetAttribute("data-said"));
        Assert.Contains($"Signed in on {site}, paste it", page.Find(".sn-how").TextContent);
        await page.FindAll(".sn-how input")[0].ChangeAsync(new ChangeEventArgs { Value = "" });
        Assert.Contains("const firstPage = 1;", Script(page), StringComparison.Ordinal);
    }

    private static string Script(IRenderedFragment page) => page.Find(".sn-how [data-copy]").GetAttribute("data-copy")!;

    private IRenderedComponent<LiveSessions> LiveFromTheOldAddress()
    {
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Person(Reno, "RENO"));
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo(SessionsAddress.Of(Reno));
        return RenderComponent<LiveSessions>(p => p.Add(page => page.Player, Reno).Add(page => page.OpensTheOptions, true));
    }
}
