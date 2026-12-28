using Bunit;
using Microsoft.AspNetCore.Http;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsImportBarTests : SessionsImportTestBase
{
    [Fact]
    [Trait("Verifies", "SESSIMP-001")]
    public void SomebodyElseSeesNoImportAndNothingIsAskedAboutIt()
    {
        Nights.Night(At(6, 1), Passes(2));

        var page = Live(isYours: false);

        Assert.Empty(page.FindAll("[data-sn-import], .piu-importbar, .sn-login, dialog .piu-login"));
        Mediator.Verify(m => m.Send(It.IsAny<GetLastImportQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetImportInProgressQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-001")]
    public async Task AnImportOfYoursIsNoNewsOnSomebodyElsesPage()
    {
        Nights.Night(At(6, 1), Passes(2));
        var page = Live(isYours: false);

        await HearItSaveAsync(10, 41, Scored(Nights.Chart(ChartType.Single, 20)));

        Assert.Equal("The first 2 passes", Headline(page));
        Assert.Empty(page.FindAll("[data-sn-run]"));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-001")]
    [InlineData(MixEnum.Rise, "PIU Scores Watcher records your RISE plays as you play.", "How it works", "/UploadPhoenixScores")]
    [InlineData(MixEnum.RiseArcade, "PIU Scores Watcher records your RISE plays as you play.", "How it works", "/UploadPhoenixScores")]
    [InlineData(MixEnum.XX, "XX scores import from a spreadsheet.", "Upload file", "/UploadXXScores")]
    public void TheOtherMixesSayHowPlaysComeInThere(MixEnum mix, string says, string button, string address)
    {
        (Nights, InView) = (new SkylineNights(mix), mix);
        Nights.Night(At(6, 1), Passes(2));

        var page = Live();

        Assert.Equal((says, button, address), (page.Find("[data-sn-import] p").TextContent, page.Find("[data-sn-import] a").TextContent.Trim(), page.Find("[data-sn-import] a").GetAttribute("href")));
        Assert.Empty(page.FindAll(".piu-importbar, dialog .piu-login"));
        Mediator.Verify(m => m.Send(It.IsAny<GetLastImportQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-001")]
    [InlineData(MixEnum.Phoenix2, 0)]
    [InlineData(MixEnum.Phoenix, 1)]
    public void ItNamesItsMixWhereThePageShowsAnother(MixEnum shown, int named)
    {
        Nights = new SkylineNights(shown);
        var night = Nights.Night(At(6, 1), Passes(2));
        Stored.Add(new ScoreSessionRecord(night, Reno, shown, "officialImport", null, null, At(6, 1), At(6, 1), 2, 2, 0));

        var page = Live(session: night);

        Assert.Equal(named, page.FindAll("[data-sn-import] > .piu-eyebrow").Count(mix => mix.TextContent == "Phoenix 2"));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-002")]
    [InlineData(ImportOutcome.Completed, 41, "Last import Thu 25 Jun, 11:55 pm", "41 scores from the card THREEMAIN.", "Import", null)]
    [InlineData(ImportOutcome.Completed, 1, "Last import Thu 25 Jun, 11:55 pm", "1 score from the card THREEMAIN.", "Import", null)]
    [InlineData(ImportOutcome.CredentialRejected, null, "Invalid username or password.", "piugame.com didn’t take the saved password.", "Import again", "danger")]
    [InlineData(ImportOutcome.PiuGameError, null, "piugame.com stopped answering", "Nothing was lost. Try again in a few minutes.", "Import again", "warn")]
    [InlineData(ImportOutcome.PiuScoresError, null, "PIU Scores hit an error finishing your last import.", "The error is logged and your existing scores are untouched. Try again shortly.", "Import again", "warn")]
    [InlineData(ImportOutcome.Interrupted, null, "The last import was cut short", "Everything it saved is already in. Importing again picks up the rest.", "Import again", "warn")]
    [InlineData(null, null, "The last import was cut short", "Everything it saved is already in. Importing again picks up the rest.", "Import again", "warn")]
    public void ItSaysHowTheLastImportWent(ImportOutcome? outcome, int? scores, string title, string note, string button, string? tone)
    {
        var night = Nights.Night(At(6, 25), Passes(2));
        LastRun = Ran(outcome, scores, night);
        Stored.Add(new ScoreSessionRecord(night, Reno, MixEnum.Phoenix2, "officialImport", "THREEMAIN", null, At(6, 25), At(6, 25), 2, 2, 0));

        var page = Live();

        Assert.Equal((title, $"{note} Import options", button), Bar(page));
        Assert.Equal(tone, page.Find(".piu-importbar").GetAttribute("data-tone"));
        Assert.Equal("/UploadPhoenixScores", page.Find(".piu-importbar .piu-link").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-002")]
    public void WithoutACardItSaysOnlyHowManyAndWithoutAnImportWhatToDo()
    {
        Nights.Night(At(6, 25), Passes(2));
        LastRun = Ran(ImportOutcome.Completed, 14);
        Assert.Equal("14 scores. Import options", Bar(Live()).Note);

        LastRun = null;
        Assert.Equal(("Import your scores", "Import options", "Import"), Bar(Live()));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-010")]
    public void InTheFirstResponseTheBarIsThereAndItsButtonIsOff()
    {
        Nights.Night(At(6, 25), Passes(2));
        LastRun = Ran(ImportOutcome.Completed, 14);

        var page = First();

        Assert.Equal(("Last import Thu 25 Jun, 11:55 pm", "Import"), (Bar(page).Title, Bar(page).Button));
        Assert.True(page.Find(".piu-importbar button").HasAttribute("disabled"));
        Assert.Equal("Importing needs a connection.", page.Find("[data-sn-first] [data-sn-offline]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-009")]
    [Trait("Verifies", "SESSIMP-010")]
    public void InTheFirstResponseTheLoginOfSomebodyNewTakesNothingYet()
    {
        var page = First();

        Assert.True(page.Find("[data-sn-login]").HasAttribute("inert"));
        Assert.True(page.Find("[data-sn-login] .go .piu-btn").HasAttribute("disabled"));
        Assert.All(page.FindAll("[data-sn-login] .piu-box input"), box => Assert.False(box.HasAttribute("value")));
        Assert.Equal("Importing needs a connection.", page.Find("[data-sn-login] [data-sn-offline]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    [Trait("Verifies", "SESSIMP-010")]
    public void AnImportThatRunsAlreadyIsInTheFirstResponseWithWhatItSaved()
    {
        Nights.Night(At(6, 25), Passes(5));
        ItIsStored(At(7, 12), Passes(3));
        (IsRunning, Settings["PhoenixScoreUpload__LastGameTag"]) = (true, "NIGHTJAR");

        var page = First();

        Assert.Equal(("Import from the card NIGHTJAR", "3 new passes", "8"), (Title(page), Headline(page), Total(page)));
        Assert.Equal(("Import from the card NIGHTJAR", Leave, "Importing"), Bar(page));
        Assert.Equal("true", page.Find(".piu-importbar button").GetAttribute("aria-busy"));
    }

    private IRenderedFragment First()
    {
        this.RenderStatic();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Person(Reno, "RENO"));
        ComponentFactories.AddStub<LiveSessions>();
        return RenderComponent<FirstSessions>(p => p.Add(first => first.Player, Reno).AddCascadingValue<HttpContext>(new DefaultHttpContext()));
    }
}
