using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Moq;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Account.Settings;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountAndOtherPlayersTests : AccountTestBase
{
    private const string Gap = "You aren’t here for them";

    private static readonly DateTimeOffset LastImport = new(2026, 12, 22, 18, 0, 0, TimeSpan.Zero);

    private User? _stored;

    public AccountAndOtherPlayersTests()
    {
        Board = new BoardAroundYou(
            new[] { Row(110, "stepmode", Figures(17_803), "Chile"), Row(111, "Tomas", Figures(17_764)) },
            new[] { Row(113, "KESTREL9", Figures(17_709), "Chile"), Row(114, "Marta", Figures(17_688)) },
            true, 112, new PlayerFigures { Pumbility = 17_738.4, ChartsPassed = 2198, CompetitiveLevel = 21.634, Playstyle = RecapPlayerType.BalancedPlayer },
            new[] { Name.From("NorCal Pump"), Name.From("Step Club") });
        Answer<GetUserByIdQuery, User?>(_ => _stored);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>()))
            .Callback((MediatR.IRequest command, CancellationToken _) =>
            {
                var to = (UpdateUserCommand)command;
                _stored = (_stored ?? Me) with { Name = to.newName, IsPublic = to.newIsPublic, Country = to.newCountry };
            }).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>()))
            .Callback((MediatR.IRequest command, CancellationToken _) =>
            {
                IShareWithAllTools = ((SetShareWithAllToolsCommand)command).Share;
                Tools = IShareWithAllTools ? new[] { "Arrow Count", "Chart Digger" } : Array.Empty<string>();
            }).Returns(Task.CompletedTask);
    }

    private static PlayerFigures Figures(double pumbility) => new() { Pumbility = pumbility };

    private static string Corner(IRenderedFragment page) => page.Find(".ac-pane figcaption [role=status]").TextContent.Trim();

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string Answer(IRenderedFragment page, string row) => page.Find($"[data-row={row}] .note").TextContent.Trim();

    private static string[] OnTheBoard(IRenderedFragment page) => page.FindAll(".ac-pane .piu-board > :is(.row, .says)")
        .Select(row => row.QuerySelector(".place") is { } place ? $"{place.TextContent} {row.QuerySelector(".name")!.TextContent}" : row.TextContent.Trim()).ToArray();

    private static string[] Cells(IElement row) => row.QuerySelectorAll(".cell").Select(cell => cell.ChildNodes.LastOrDefault()?.TextContent.Trim() ?? "").ToArray();

    private UserUpdate[] Saved => Mediator.Invocations.Select(call => call.Arguments[0]).OfType<UpdateUserCommand>()
        .Select(command => new UserUpdate(command.newName.ToString(), command.newIsPublic, command.newCountry?.ToString())).ToArray();

    private string[] Changes => Mediator.Invocations.Select(call => call.Arguments[0]).Select(command => command switch
    {
        UpdateUserCommand to => to.newIsPublic ? "public" : "private",
        SetShareWithAllToolsCommand to => to.Share ? "sharing on" : "sharing off",
        _ => null
    }).OfType<string>().ToArray();

    private static Task Turn(IRenderedFragment page, bool isOn) => page.InvokeAsync(() => page.FindComponent<Switch>().Instance.ValueChanged.InvokeAsync(isOn));

    private bool Says(string words) => JSInterop.Invocations.Any(call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains(words));

    private static Task Type(IRenderedFragment page, string name) => page.InvokeAsync(() => page.FindComponent<TextField>().Instance.ValueChanged.InvokeAsync(name));

    private static Task Leave(IRenderedFragment page) => page.Find(".ac-fields .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());

    private static Task Undo(IRenderedFragment page) => page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

    private static Task Country(IRenderedFragment page, string? country) => page.InvokeAsync(() => page.FindComponent<Select<string?>>().Instance.ValueChanged.InvokeAsync(country));

    private static Task Press(IRenderedFragment page, string words) =>
        page.FindAll(".ac-pane .piu-btn").Single(button => button.TextContent.Trim() == words).ClickAsync(new MouseEventArgs());

    private static Task Look(IRenderedFragment page, BorrowedEyes eyes) => page.InvokeAsync(() => page.FindComponent<Segmented<BorrowedEyes>>().Instance.ValueChanged.InvokeAsync(eyes));

    private static Task Pick(IRenderedFragment page, bool isPublic) => page.InvokeAsync(() => page.FindComponent<ChoiceCards<bool>>().Instance.ValueChanged.InvokeAsync(isPublic));

    [Fact]
    [Trait("Verifies", "ACCOUNT-024")]
    public void YouStandAmongTheTwoAboveAndTheTwoBelowWithTheFiguresOfTheBoard()
    {
        var page = Open("/Account?open=name");

        Assert.Equal(("On the PUMBILITY leaderboard", "Others see this"), (Heading(page), Corner(page)));
        Assert.Equal(new[] { "110 stepmode", "111 Tomas", "112 NIGHTJAR", "113 KESTREL9", "114 Marta" }, OnTheBoard(page));
        var you = page.Find(".ac-pane .row[data-mark=you]");
        Assert.Equal(new[] { "2,198", "21.63", "17,738" }, Cells(you)[1..]);
        Assert.Equal("https://example.invalid/nightjar.png", you.QuerySelector(".piu-face img")!.GetAttribute("src"));
        Assert.Equal(new[] { "ch", null, "br", "ch", null }, page.FindAll(".ac-pane .row").Select(row => row.QuerySelector(".flag")?.GetAttribute("src")![^6..^4]));
        Assert.True(page.Find(".ac-around").HasAttribute("inert"));
        Mediator.Verify(m => m.Send(new GetBoardAroundYouQuery(MixEnum.Phoenix2, BorrowedEyes.You, true), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-024")]
    public void OnAnOlderMixItIsNetScoreWithItsCounts()
    {
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.XX);
        Board = Board with { Yours = new PlayerFigures { Legacy = new LegacyScoreTotals(MyId, 463_118_204, 400, 412, 390, 38, 104, 121, 88) } };

        var page = Open("/Account?open=name");

        Assert.Equal("On the Net Score leaderboard", Heading(page));
        Assert.Equal(new[] { "SSS / SS / S / A", "Net Score" }, page.FindAll(".ac-pane .head .cell").Select(cell => cell.TextContent.Trim()));
        Assert.Equal(new[] { "38 / 104 / 121 / 88", "463,118,204" }, Cells(page.Find(".ac-pane .row[data-mark=you]")));
        Assert.Equal("/UploadXXScores", page.Find(".ac-pane .ac-from > a").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-024")]
    public void ANewPlayerStandsThereWithoutAPlaceAndTheirFirstImportIsTheThingToDo()
    {
        Me = Me with { IsPublic = false, Country = null };
        Board = Board with { Below = Array.Empty<LeaderboardRow>(), Place = null, Yours = new PlayerFigures(), Communities = Array.Empty<Name>() };

        var page = Open("/Account?open=name");

        Assert.Equal(new[] { "110 stepmode", "111 Tomas", "– NIGHTJAR" }, OnTheBoard(page));
        Assert.Equal(new[] { "", "", "", "–" }, Cells(page.Find(".ac-pane .row[data-mark=you]")));
        Assert.Equal("Those who can see you see this", Corner(page));
        Assert.StartsWith("Your place and your PUMBILITY", page.Find(".ac-pane .ac-from p").TextContent.Trim());
        Assert.EndsWith("come with your first import.", page.Find(".ac-pane .ac-from p").TextContent.Trim());
        Assert.Equal("primary", page.Find(".ac-pane .ac-from > a").GetAttribute("data-kind"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-024")]
    [InlineData(MixEnum.Phoenix2, "officialImport", MixEnum.Phoenix2, 112, "Your place is from your last import, 22 Dec 2026 UTC.")]
    [InlineData(MixEnum.Phoenix2, "officialImport", MixEnum.Phoenix, 112, "")]
    [InlineData(MixEnum.Phoenix2, "manual", MixEnum.Phoenix2, 112, "")]
    [InlineData(MixEnum.Phoenix, "officialImport", MixEnum.Phoenix2, 112, "")]
    [InlineData(MixEnum.XX, "officialImport", MixEnum.Phoenix2, 112, "Your place is from the scores you uploaded.")]
    [InlineData(MixEnum.Phoenix2, "officialImport", MixEnum.Phoenix, null, "You’re not on this board yet. It starts with your first scores on Phoenix 2.")]
    [InlineData(MixEnum.Phoenix, "officialImport", MixEnum.Phoenix, null, "")]
    public void UnderTheBoardStandsWhereYourPlaceIsFrom(MixEnum inView, string source, MixEnum mix, int? place, string line)
    {
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(inView);
        Board = Board with { Place = place };
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreSessionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Session(source, mix, LastImport), Session(source, mix, LastImport.AddDays(-9)), Session("manual", MixEnum.Phoenix2, LastImport.AddDays(1)) });
        Mediator.Setup(m => m.Send(It.IsAny<GetMixesWithScoresQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new MixScoreCount(MixEnum.Phoenix2, 0, true), new MixScoreCount(MixEnum.Phoenix, 12, true) });

        var page = Open("/Account?open=name");

        Assert.Equal(line, page.Find(".ac-pane .ac-from p").TextContent.Trim());
        Assert.Equal("secondary", page.Find(".ac-pane .ac-from > a").GetAttribute("data-kind"));

        static ScoreSessionRecord Session(string source, MixEnum mix, DateTimeOffset at) => new(Guid.NewGuid(), MyId, mix, source, null, null, at, at, 3, 2, 1);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-003")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task WhatYouTypeStandsOnTheBoardAndIsSavedWhenYouLeaveTheBox()
    {
        var page = Open("/Account?open=name");
        Assert.Equal((100, "Most people use their game tag."), (page.FindComponent<TextField>().Instance.MaxLength, page.FindComponent<TextField>().Instance.Note));

        await Type(page, "  StepQueen ");

        Assert.Contains("112 StepQueen", OnTheBoard(page));
        Assert.Empty(Saved);
        Assert.Equal("NIGHTJAR, Brazil", Answer(page, "name"));

        await Leave(page);

        Assert.Equal(new UserUpdate("StepQueen", true, "Brazil"), Assert.Single(Saved));
        Assert.Equal(("SavedUndo", "StepQueen, Brazil", "StepQueen"), (Corner(page), Answer(page, "name"), page.FindComponent<TextField>().Instance.Value));
        Assert.Equal("StepQueen", Assert.Single(Script.Invocations["wear"]).Arguments[0]);

        await Undo(page);

        Assert.Equal(new UserUpdate("NIGHTJAR", true, "Brazil"), Saved[^1]);
        Assert.Equal(("Put back", "NIGHTJAR"), (Corner(page), page.FindComponent<TextField>().Instance.Value));
        Assert.Contains("112 NIGHTJAR", OnTheBoard(page));
        Assert.Equal("NIGHTJAR", Script.Invocations["wear"][^1].Arguments[0]);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-003")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyNameGoesBackToTheOldOne(string nothing)
    {
        var page = Open("/Account?open=name");

        await Type(page, nothing);
        Assert.Equal(nothing, page.FindComponent<TextField>().Instance.Value);
        Assert.Contains("112 NIGHTJAR", OnTheBoard(page));
        await Leave(page);

        Assert.Equal("NIGHTJAR", page.FindComponent<TextField>().Instance.Value);
        Assert.True(Says("Enter a username"));
        Assert.Empty(Saved);
        Assert.Equal("Others see this", Corner(page));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-003")]
    [InlineData("NIGHTJAR ", 0)]
    [InlineData("Nightjar", 1)]
    [InlineData("tooLong", 0)]
    public async Task OnlyAnotherNameOfAHundredLettersAtMostIsSaved(string typed, int saves)
    {
        var name = typed == "tooLong" ? new string('x', 101) : typed;
        var page = Open("/Account?open=name");

        await Type(page, name);
        await page.InvokeAsync(() => page.FindComponent<TextField>().Instance.OnEnter.InvokeAsync());

        Assert.Equal(saves, Saved.Length);
        Assert.Equal(name.Trim(), page.FindComponent<TextField>().Instance.Value.Trim());
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-005")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ACountryIsSavedAsSoonAsItIsPickedAndOneUndoGoesBackToTheFirst()
    {
        var page = Open("/Account?open=name");
        var countries = page.FindComponent<Select<string?>>().Instance;
        Assert.Equal(new[] { "Brazil", "Chile", "United States of America" }, countries.Items.Select(country => country.Words));
        Assert.All(countries.Items, country => Assert.NotNull(country.Picture));
        Assert.Equal(("No country", "Brazil"), (countries.NoneWords, countries.Value));

        await Country(page, "Chile");
        Assert.Equal("https://example.invalid/ch.png", page.Find(".ac-pane .row[data-mark=you] .flag").GetAttribute("src"));
        await Country(page, null);

        Assert.Equal(new[] { new UserUpdate("NIGHTJAR", true, "Chile"), new UserUpdate("NIGHTJAR", true, null) }, Saved);
        Assert.Null(page.Find(".ac-pane .row[data-mark=you]").QuerySelector(".flag"));
        Assert.Equal("NIGHTJAR", Answer(page, "name"));

        await Undo(page);

        Assert.Equal("Brazil", Saved[^1].Country);
        Assert.Equal("NIGHTJAR, Brazil", Answer(page, "name"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-004")]
    public void ALockedNameCannotBeChangedAndSaysWhyWhileTheCountryCan()
    {
        Me = Me with { IsContentLocked = true };

        var page = Open("/Account?open=name");

        Assert.True(page.Find(".ac-fields input").HasAttribute("disabled"));
        Assert.Contains("Your account is content-locked. Message an admin if you have questions.", page.Find(".ac-fields .piu-field").TextContent);
        Assert.DoesNotContain("Most people use their game tag.", page.Markup);
        Assert.False(page.Find(".ac-fields select").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ANameThatCouldNotBeSavedIsSaidAndTheOldOneStands()
    {
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=name");

        await Type(page, "StepQueen");
        await Leave(page);

        Assert.True(Says("That didn’t work."));
        Assert.Equal(("NIGHTJAR", "NIGHTJAR, Brazil"), (page.FindComponent<TextField>().Instance.Value, Answer(page, "name")));
        Assert.Contains("112 NIGHTJAR", OnTheBoard(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task SeenByLendsTheEyesOfAnyoneOfEachOfYourCommunitiesAndYourOwn()
    {
        Me = Me with { IsPublic = false };
        var page = Open("/Account?open=visibility");
        Assert.Equal(new[] { "Anyone", "NorCal Pump", "Step Club", "You" }, page.FindComponent<Segmented<BorrowedEyes>>().Instance.Items.Select(eyes => eyes.Words));
        Assert.Equal(("The PUMBILITY leaderboard, as anyone sees it", ""), (Heading(page), Corner(page)));
        Assert.Equal(new[] { "110 stepmode", "111 Tomas", Gap, "113 KESTREL9", "114 Marta" }, OnTheBoard(page));

        await Look(page, BorrowedEyes.Of("NorCal Pump"));
        Assert.Equal("The PUMBILITY leaderboard, as NorCal Pump sees it", Heading(page));
        Assert.Contains("112 NIGHTJAR", OnTheBoard(page));

        await Look(page, BorrowedEyes.You);
        Assert.Equal("The PUMBILITY leaderboard, as you see it", Heading(page));

        Assert.Equal(new[] { BorrowedEyes.Anyone, BorrowedEyes.Of("NorCal Pump"), BorrowedEyes.You }.Select(eyes => new GetBoardAroundYouQuery(MixEnum.Phoenix2, eyes, false)),
            Mediator.Invocations.Select(call => call.Arguments[0]).OfType<GetBoardAroundYouQuery>());
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-008")]
    public async Task PickingPrivateChangesNothingYetAndSaysWhatWouldFollowWithTheToolsCounted()
    {
        (ToolsIConnected, Tools, IShareWithAllTools) = (new[] { "PIU Tracker", "Rank Bot" }, new[] { "A", "B", "C", "D" }, true);
        var page = Open("/Account?open=visibility");
        Assert.Equal(new[] { "Public|Everyone, signed in or not.|Now", "Private|Only you, members of your communities, and players who have you as a rival.|" },
            page.FindAll(".ac-cards .piu-card-choice").Select(card => $"{card.QuerySelector("b")!.TextContent}|{card.QuerySelector("p")!.TextContent}|{card.QuerySelector(".picture")?.TextContent}"));
        Assert.Equal("Pick the other one to see what would change. Nothing changes until you say so.", page.Find(".ac-pane > .ac-note").TextContent);
        await Look(page, BorrowedEyes.You);

        await Pick(page, false);

        Assert.Contains(Gap, OnTheBoard(page));
        Assert.Equal("Going private", page.Find(".ac-ask h3").TextContent);
        Assert.Equal(new[]
        {
            "Your scores and progress stop showing to everyone else.", "Members of your communities and players who have you as a rival still see you.", "You leave the World community.",
            "4 tools stop reading your scores. The 2 you connected yourself go on."
        }, page.FindAll(".ac-ask li").Select(li => li.TextContent));
        Assert.Equal(new[] { "Make Private", "Stay public" }, page.FindAll(".ac-ask .piu-btn").Select(button => button.TextContent.Trim()));
        Assert.Equal("Now", page.FindAll(".piu-card-choice")[0].QuerySelector(".picture")!.TextContent);
        Assert.Equal("Public, so everyone", Answer(page, "visibility"));

        await Press(page, "Stay public");

        Assert.Empty(page.FindAll(".ac-ask"));
        Assert.True(page.FindComponent<ChoiceCards<bool>>().Instance.Value);
        Assert.Contains("112 NIGHTJAR", OnTheBoard(page));
        Assert.Empty(Saved);
        Mediator.Verify(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-008")]
    [InlineData(0, 0, null)]
    [InlineData(0, 2, null)]
    [InlineData(1, 0, "1 tool stops reading your scores.")]
    [InlineData(1, 1, "1 tool stops reading your scores. The one you connected yourself goes on.")]
    [InlineData(2, 3, "2 tools stop reading your scores. The 3 you connected yourself go on.")]
    public async Task OnlyToolsThatStopAreCounted(int stop, int goOn, string? line)
    {
        (Tools, ToolsIConnected) = (Enumerable.Range(0, stop).Select(n => $"Shared {n}").ToArray(), Enumerable.Range(0, goOn).Select(n => $"Own {n}").ToArray());
        var page = Open("/Account?open=visibility");

        await Pick(page, false);

        Assert.Equal(line, page.FindAll(".ac-ask li").Skip(3).SingleOrDefault()?.TextContent);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-008")]
    [Trait("Verifies", "ACCOUNT-009")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task GoingPrivateTurnsSharingOffWithTheSamePressAndHasNoUndo()
    {
        (ToolsIConnected, Tools, IShareWithAllTools) = (new[] { "Rank Bot" }, new[] { "Arrow Count" }, true);
        var page = Open("/Account?open=visibility");
        await Pick(page, false);

        await Press(page, "Make Private");

        Assert.Equal(new UserUpdate("NIGHTJAR", false, "Brazil"), Assert.Single(Saved));
        Mediator.Verify(m => m.Send(new SetShareWithAllToolsCommand(false), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(("Account made Private", "Private", "1 tool reading now"), (Corner(page), Answer(page, "visibility"), Answer(page, "tools")));
        Assert.Empty(page.FindAll("[data-undo], .ac-ask"));
        Assert.Equal("Now", page.FindAll(".piu-card-choice")[1].QuerySelector(".picture")!.TextContent);
        Assert.Contains(Gap, OnTheBoard(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-008")]
    [Trait("Verifies", "ACCOUNT-009")]
    [Trait("Verifies", "SIGNIN-012")]
    public async Task SharingIsStoredOffBeforeTheAccountIsStoredPrivateAndTheSignInIsRefreshedLast()
    {
        (Tools, IShareWithAllTools) = (new[] { "Arrow Count" }, true);
        JSInterop.SetupModule("./js/helpers.js").SetupVoid("refreshLogin").SetException(new JSException("Failed to fetch"));
        var page = Open("/Account?open=visibility");
        await Pick(page, false);

        await Press(page, "Make Private");

        Assert.Equal(new[] { "sharing off", "private" }, Changes);
        Assert.Equal((false, false), (_stored!.IsPublic, IShareWithAllTools));
        Assert.Equal(("Account made Private", "Private", "Nothing is shared with tools"), (Corner(page), Answer(page, "visibility"), Answer(page, "tools")));
        Assert.False(Says("That didn’t work."));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-008")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task GoingPrivateIsFinishedAlsoWhenThePageIsLeftWhileSharingIsStillBeingTurnedOff()
    {
        var turningOff = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>())).Returns(turningOff.Task);
        var page = Open("/Account?open=visibility");
        await Pick(page, false);
        var pressed = Press(page, "Make Private");

        ThePageIsLeft();
        turningOff.SetResult();
        await pressed;

        Assert.Equal(new[] { "sharing off", "private" }, Changes);
        Assert.False(_stored!.IsPublic);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-009")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task WhereOnlySharingCouldBeTurnedOffThePageShowsWhatIs()
    {
        (Tools, IShareWithAllTools) = (new[] { "Arrow Count" }, true);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=visibility");
        await Pick(page, false);

        await Press(page, "Make Private");

        Assert.True(Says("That didn’t work."));
        Assert.Equal(("Public, so everyone", "Nothing is shared with tools", ""), (Answer(page, "visibility"), Answer(page, "tools"), Corner(page)));
        Assert.Equal("Going private", page.Find(".ac-ask h3").TextContent);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-009")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task WhereSharingCouldNotBeTurnedOffThePlayerStaysPublic()
    {
        (Tools, IShareWithAllTools) = (new[] { "Arrow Count" }, true);
        Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=visibility");
        await Pick(page, false);

        await Press(page, "Make Private");

        Assert.True(Says("That didn’t work."));
        Assert.Empty(Saved);
        Assert.Equal(("Public, so everyone", "1 tool reading now", ""), (Answer(page, "visibility"), Answer(page, "tools"), Corner(page)));
        Assert.Equal("Going private", page.Find(".ac-ask h3").TextContent);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-003")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ANameAndItsUndoLeaveWhoCanSeeYouAsItIsStored()
    {
        var page = Open("/Account?open=name");
        _stored = Me with { IsPublic = false };

        await Type(page, "StepQueen");
        await Leave(page);
        Assert.Equal(("StepQueen, Brazil", "Private"), (Answer(page, "name"), Answer(page, "visibility")));
        await Undo(page);

        Assert.Equal(new[] { new UserUpdate("StepQueen", false, "Brazil"), new UserUpdate("NIGHTJAR", false, "Brazil") }, Saved);
        Assert.Equal(("NIGHTJAR, Brazil", "Private"), (Answer(page, "name"), Answer(page, "visibility")));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-005")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ACountryIsSavedWithTheNameAndTheRestAsTheyAreStored()
    {
        var page = Open("/Account?open=name");
        _stored = Me with { Name = "StepQueen", IsPublic = false };

        await Country(page, "Chile");
        Assert.Equal(("StepQueen, Chile", "Private"), (Answer(page, "name"), Answer(page, "visibility")));
        await Undo(page);

        Assert.Equal(new UserUpdate("StepQueen", false, "Chile"), Saved[0]);
        Assert.All(Saved, saved => Assert.False(saved.IsPublic));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-009")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SharingIsTurnedOnOnlyWhereTheStoredAccountIsPublicAlsoByUndo(bool byUndo)
    {
        IShareWithAllTools = byUndo;
        var page = Open("/Account?open=tools");
        _stored = Me with { IsPublic = false };

        if (byUndo)
        {
            await Turn(page, false);
            await Undo(page);
        }
        else await Turn(page, true);

        Assert.Equal(byUndo ? new[] { "sharing off" } : Array.Empty<string>(), Changes);
        Assert.False(IShareWithAllTools);
        Assert.Empty(page.FindComponents<Switch>());
        Assert.Empty(page.FindAll("[data-undo]"));
        Assert.Contains("Sharing with all tools needs a public profile", page.Find(".ac-pane .piu-notice").TextContent);
        Assert.Equal(("Private", "Nothing is shared with tools", "Tools, not players"), (Answer(page, "visibility"), Answer(page, "tools"), Corner(page)));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-008")]
    [Trait("Verifies", "ACCOUNT-009")]
    public async Task GoingPublicTurnsSharingOnAndTheSwitchStandsOn()
    {
        Me = Me with { IsPublic = false };
        var page = Open("/Account?open=visibility");
        await Pick(page, true);
        Assert.Contains("112 NIGHTJAR", OnTheBoard(page));
        Assert.Equal("Going public", page.Find(".ac-ask h3").TextContent);
        Assert.Equal(new[]
        {
            "Anyone can open your page and see your scores and progress.", "You join the World community.", "Community tools can read your scores. You can turn that off right after.",
            "If you were public before, whoever followed you sees your progress again."
        }, page.FindAll(".ac-ask li").Select(li => li.TextContent));

        await Press(page, "Make Public");

        Assert.Equal(new UserUpdate("NIGHTJAR", true, "Brazil"), Assert.Single(Saved));
        Assert.Equal(("Account made Public", "Public, so everyone", "2 tools reading now"), (Corner(page), Answer(page, "visibility"), Answer(page, "tools")));
        await page.Find("[data-row=tools] button.title").ClickAsync(new MouseEventArgs());
        Assert.True(page.FindComponent<Switch>().Instance.Value);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task WhereOnlyHalfOfItCouldBeSavedThePageShowsWhatIs()
    {
        Me = Me with { IsPublic = false };
        Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=visibility");
        await Pick(page, true);

        await Press(page, "Make Public");

        Assert.True(Says("That didn’t work."));
        Assert.Equal(("Public, so everyone", "Nothing is shared with tools", ""), (Answer(page, "visibility"), Answer(page, "tools"), Corner(page)));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task GoingPublicThatCouldNotBeSavedIsSaidAndThePlayerStaysPrivate()
    {
        Me = Me with { IsPublic = false };
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=visibility");
        await Pick(page, true);

        await Press(page, "Make Public");

        Assert.True(Says("That didn’t work."));
        Assert.Equal(("Private", ""), (Answer(page, "visibility"), Corner(page)));
        Assert.Equal("Going public", page.Find(".ac-ask h3").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-009")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task CommunityToolsListsWhoReadsYouAndWhyAndTheSwitchIsSavedAtOnce()
    {
        (ToolsIConnected, Tools, IShareWithAllTools) = (new[] { "Rank Bot" }, new[] { "Arrow Count" }, true);
        var page = Open("/Account?open=tools");
        Assert.Equal(("Reading your scores now", "Tools, not players"), (Heading(page), Corner(page)));
        Assert.Equal(new[] { "Rank Bot: You connected it yourself", "Arrow Count: Through sharing with all tools" }, Listed());
        Assert.Contains("Share my scores with community tools", page.Find(".piu-setting").TextContent);
        Assert.Equal("/CommunityTools", page.Find(".ac-acts a").GetAttribute("href"));

        await page.InvokeAsync(() => page.FindComponent<Switch>().Instance.ValueChanged.InvokeAsync(false));

        Mediator.Verify(m => m.Send(new SetShareWithAllToolsCommand(false), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(new[] { "Rank Bot: You connected it yourself" }, Listed());
        Assert.Equal(("SavedUndo", "1 tool reading now"), (Corner(page), Answer(page, "tools")));

        await Undo(page);

        Assert.True(IShareWithAllTools);
        Assert.Equal(3, Listed().Length);
        Assert.Equal("Put back", Corner(page));

        string[] Listed() => page.FindAll(".ac-tools li").Select(li => $"{li.QuerySelector("b")!.TextContent}: {li.QuerySelector("small")!.TextContent}").ToArray();
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-009")]
    public async Task APrivatePlayerIsOfferedToGoPublicWhichOpensTheOtherSettingWithPublicPicked()
    {
        Me = Me with { IsPublic = false };
        var page = Open("/Account?open=tools");
        Assert.Equal("No tool can read your scores.", page.Find(".ac-none").TextContent.Trim());
        Assert.Empty(page.FindAll(".piu-setting"));
        var notice = page.Find(".ac-pane .piu-notice");
        Assert.Equal(("Sharing with all tools needs a public profile", "You can still connect to a single tool with an invite link from its maker. That works either way."),
            (notice.QuerySelector("b")!.TextContent, notice.QuerySelector("p")!.TextContent));
        Assert.Equal("/CommunityTools", notice.QuerySelector("a")!.GetAttribute("href"));

        await Press(page, "Go public");

        Assert.Equal("visibility", page.Find(".ac-list [data-open]").GetAttribute("data-row"));
        Assert.Contains("/Account?open=visibility", Assert.Single(Script.Invocations["show"]).Arguments[0]!.ToString());
        Assert.True(page.FindComponent<ChoiceCards<bool>>().Instance.Value);
        Assert.Equal("Going public", page.Find(".ac-ask h3").TextContent);
        Assert.Empty(Saved);
        Assert.Equal("Private", Answer(page, "visibility"));

        await page.Find("[data-row=tools] button.title").ClickAsync(new MouseEventArgs());
        await page.Find("[data-row=visibility] button.title").ClickAsync(new MouseEventArgs());
        Assert.Empty(page.FindAll(".ac-ask"));
    }

    private sealed record UserUpdate(string Name, bool IsPublic, string? Country);
}
