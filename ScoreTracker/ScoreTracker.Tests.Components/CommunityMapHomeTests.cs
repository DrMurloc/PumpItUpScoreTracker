using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.CommunityMap;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityMapHomeTests : CommunityMapTestBase
{
    private const string UnitedStates = Places.UnitedStates;
    private const string AsksForACountry = "You’re not on the map yet. Pick your country, and your light comes on.";
    private const string AsksForAState = "Where in the United States? Pick your state, and your light goes on there.";
    private const string OnlyMembersSeeTheName = "Your light comes on there. Your profile is private, so only members there see your name.";

    private readonly Dictionary<string, string> _settings = [];
    private User _account = null!;

    public CommunityMapHomeTests()
    {
        UiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string key, CancellationToken _, Guid? _) => _settings.GetValueOrDefault(key));
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, string value, CancellationToken _) => _settings[key] = value).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _account);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateUserCommand save, CancellationToken _) => _account = (_account with { Name = save.newName, IsPublic = save.newIsPublic })
                .LivingIn(save.newCountry, save.newState is { } pick ? pick.State : _account.State)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        Add("World", 400);
        Add("Example Crew", 9);
    }

    private UpdateUserCommand[] Saves => Mediator.Invocations.Select(call => call.Arguments[0]).OfType<UpdateUserCommand>().ToArray();

    private void Me(bool isPublic = true, string? country = null, string? state = null, bool isInACommunity = false)
    {
        SignIn(isPublic, country, state);
        _account = CurrentUser.Object.User;
        if (isInACommunity) Add("My Crew", 9, role: CommunityRole.Member, yours: new BoardPlaceRecord(5, 9));
        if (country != null) Add(country, 9, role: CommunityRole.Member);
        if (state != null) Add(UsState.From(state).Name, 9, role: CommunityRole.Member);
    }

    private static string? Words(IElement? element) => element == null ? null : string.Join(" ", element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string? Asked(IRenderedFragment page) => Words(page.FindAll(".piu-askbar p").SingleOrDefault());

    private static string? Waiting(IRenderedFragment page) => page.FindAll(".piu-lightmap > .waiting b").SingleOrDefault()?.TextContent;

    private static string? YourLight(IRenderedFragment page) => page.Find(".piu-lightmap").GetAttribute("data-you");

    private static string[] Yours(IRenderedFragment page) => page.FindAll(".cm-mine .words").Select(words => Words(words)!).ToArray();

    private static bool IsOpen(IRenderedFragment page, string dialog = HomeDialog.Name) => page.Find($"#{dialog}").GetAttribute("data-wish")?.StartsWith("open", StringComparison.Ordinal) == true;

    private static bool WasClosed(IRenderedFragment page, string dialog = HomeDialog.Name) => page.Find($"#{dialog}").GetAttribute("data-wish")?.StartsWith("close", StringComparison.Ordinal) == true;

    private static string[] Homes(IRenderedFragment page) => page.FindAll(".cm-lands button > span:not(.cm-code)").Select(home => home.TextContent).ToArray();

    private static string Title(IRenderedFragment page) => page.Find($"#{HomeDialog.Name} h2").TextContent;

    private static Task Pick(IRenderedFragment page, string home, int clicks = 1) =>
        page.FindAll(".cm-lands button").Single(button => button.QuerySelector("span:not(.cm-code)")!.TextContent == home).ClickAsync(new MouseEventArgs { Detail = clicks });

    private static Task Turn(IRenderedFragment page, bool isOpen, string dialog = HomeDialog.Name) =>
        page.InvokeAsync(() => page.FindComponents<Dialog>().Single(each => each.Instance.Id == dialog).Instance.OpenChanged.InvokeAsync(isOpen));

    private static Task Press(IRenderedFragment page, string button, string dialog) =>
        page.FindAll($"#{dialog} .piu-btn").Single(each => each.TextContent.Trim() == button).ClickAsync(new MouseEventArgs());

    private string[] Said() => JSInterop.Invocations["PIU.toast"].Select(toast => (string)toast.Arguments[1]!.GetType().GetProperty("Words")!.GetValue(toast.Arguments[1])!).ToArray();

    private async Task<IRenderedFragment> OpenTheDialog()
    {
        var page = Open();
        await Turn(page, true);
        return page;
    }

    [Theory]
    [InlineData(true, null, null, true, false, AsksForACountry, true, null, "Set your country")]
    [InlineData(true, null, null, true, true, null, false, "Set your country", "Set your country")]
    [InlineData(true, null, null, false, false, AsksForACountry, false, null, "Set your country")]
    [InlineData(true, null, null, false, true, AsksForACountry, false, null, "Set your country")]
    [InlineData(false, null, null, true, false, AsksForACountry, true, null, "Set your country")]
    [InlineData(false, null, null, true, true, null, false, "Set your country", "Set your country")]
    [InlineData(false, null, null, false, true, AsksForACountry, false, null, "Set your country")]
    [InlineData(true, UnitedStates, null, true, false, AsksForAState, true, null, "Set your state")]
    [InlineData(true, UnitedStates, null, true, true, null, false, "Set your state", "Set your state")]
    [InlineData(true, UnitedStates, null, false, false, AsksForAState, true, null, "Set your state")]
    [InlineData(false, UnitedStates, null, false, true, null, false, "Set your state", "Set your state")]
    [InlineData(true, UnitedStates, "OR", true, false, null, false, null, null)]
    [InlineData(true, "Peru", null, false, false, null, false, null, null)]
    [InlineData(false, "Peru", null, true, false, null, false, null, null)]
    [InlineData(false, "Peru", null, false, true, null, false, null, null)]
    [Trait("Verifies", "CMAP-015")]
    [Trait("Verifies", "CMAP-016")]
    public void WhoeverIsNowhereOnTheMapIsAskedAndNobodyElse(bool isPublic, string? country, string? state, bool isInACommunity, bool saidNotNow, string? asked, bool canWait, string? small, string? waiting)
    {
        Me(isPublic, country, state, isInACommunity);
        if (saidNotNow) _settings[HomeQuestion.NotNowSettingKey] = "true";

        var page = Open();

        Assert.Equal(asked, Asked(page));
        Assert.Equal(canWait, page.FindAll(".piu-askbar [data-not-now]").Count > 0);
        Assert.Equal(small == null ? null : $"{small}Your light goes on there", Yours(page).FirstOrDefault(yours => yours.Contains("Your light")));
        Assert.Equal(small != null, Yours(page).FirstOrDefault()?.StartsWith("Set your", StringComparison.Ordinal) == true);
        Assert.Equal(waiting, Waiting(page));
        Assert.All(page.FindAll(".piu-askbar .piu-btn, [data-cm-waits], .piu-lightmap > .waiting"), way => Assert.Equal((HomeDialog.Name, "show-modal"), (way.GetAttribute("commandfor"), way.GetAttribute("command"))));
        Assert.Equal(asked != null || small != null, page.FindAll($"#{HomeDialog.Name}").Count > 0);
    }

    [Fact]
    [Trait("Verifies", "CMAP-015")]
    public void AVisitorIsAskedForNoCountry()
    {
        var page = Open();

        Assert.Equal("Every light is a player. Sign in to find yours.", Asked(page));
        Assert.Empty(page.FindAll($"[data-cm-asks], .waiting, #{HomeDialog.Name}, #{GoPublicDialog.Name}"));
        Mediator.Verify(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(null, "Peru", null)]
    [InlineData("Peru", null, AsksForACountry)]
    [Trait("Verifies", "CMAP-015")]
    public void AnOldSignInAsksNobodyWhoHasAnswered(string? signedInWith, string? account, string? asked)
    {
        Me(country: signedInWith);
        _account = _account.LivingIn(account, null);

        var page = Open();

        Assert.Equal((asked, account), (Asked(page), YourLight(page)));
    }

    [Fact]
    [Trait("Verifies", "CMAP-015")]
    public void AWaitingLightForAStateIsOnTheWholeMapAndInsideTheUnitedStates()
    {
        Me(country: UnitedStates);

        var page = Open($"/Communities?place={UnitedStates}");

        Assert.Equal(UnitedStates, page.Find(".waiting").GetAttribute("data-also"));
        Assert.False(page.Find(".waiting").HasAttribute("hidden"));
        Assert.Equal(MapGroup.NotSetKey, YourLight(page));
        Assert.Equal("1", page.Find($"[data-of={MapGroup.NotSetKey}]").GetAttribute("data-lights"));
    }

    [Theory]
    [InlineData(UnitedStates, null, "Set your state")]
    [InlineData(UnitedStates, "OR", null)]
    [InlineData("Peru", null, null)]
    [Trait("Verifies", "CMAP-015")]
    public void NotSetsCardAsksWhoeverIsInIt(string country, string? state, string? offered)
    {
        Me(country: country, state: state);
        if (country != UnitedStates) Add(UnitedStates, 9);
        NotSet = new CountedPlayersRecord(4, Of());

        Assert.Equal(offered == null ? [] : [offered], Buttons(Card(Open(), "Not set")));
    }

    [Fact]
    [Trait("Verifies", "CMAP-016")]
    public async Task NotNowMakesItOneSmallCardOnEveryDevice()
    {
        Me(isInACommunity: true);
        var page = Open();

        await page.Find(".piu-askbar [data-not-now]").ClickAsync(new MouseEventArgs());

        Assert.Null(Asked(page));
        Assert.Equal(["Set your countryYour light goes on there", "My Crew #5of 9"], Yours(page));
        Assert.Equal("Set your country", Waiting(page));
        Assert.Equal(["Set your countryYour light goes on there", "My Crew #5of 9"], Yours(Open()));
    }

    [Fact]
    [Trait("Verifies", "CMAP-017")]
    public async Task ACountryNobodyWasFromIsSavedAndTheLightIsOnThereAtOnce()
    {
        Me(isInACommunity: true);
        _account = _account with { Name = "NIGHTJAR II", IsPublic = false };
        var page = await OpenTheDialog();
        Assert.Equal(("Set your country", OnlyMembersSeeTheName), (Title(page), page.Find(".cm-say").TextContent));
        Assert.Equal(Homes(page).Order(StringComparer.CurrentCultureIgnoreCase), Homes(page));

        await Pick(page, "Mongolia");

        Assert.Equal([new UpdateUserCommand("NIGHTJAR II", false, "Mongolia")], Saves);
        Assert.Equal(["Mongolia is your country, and your light is on there."], Said());
        Assert.True(WasClosed(page));
        Assert.Equal(("Mongolia", null, null), (YourLight(page), Asked(page), Waiting(page)));
        Assert.Equal(["My Crew #5of 9", "Mongolia 1 member"], Yours(page));
        Assert.Equal("1", page.Find(".places[data-level=Asia] [data-of=Mongolia]").GetAttribute("data-lights"));
        Assert.Equal("Asia", Group(page, "Mongolia").GetProperty("parent").GetString());
        Assert.Equal("Mongolia", Card(page, "Mongolia").QuerySelector("h2")!.TextContent);
        Assert.Equal(1, Numbers(page).GetProperty("turn").GetProperty("number").GetInt32());
        CurrentUser.Verify(c => c.SetScopedUser(It.Is<User>(me => me.Country == "Mongolia")));
        Assert.Single(JSInterop.Invocations["refreshLogin"]);
    }

    [Theory]
    [InlineData(true, "Your light comes on there, and you’re on its ranking too. Like your country, everyone can see it.")]
    [InlineData(false, OnlyMembersSeeTheName)]
    [Trait("Verifies", "CMAP-017")]
    public async Task TheUnitedStatesAskForTheStateNextAndTheLightWaitsUntilThatIsAnswered(bool isPublic, string says)
    {
        Me(isPublic, isInACommunity: true);
        var page = await OpenTheDialog();
        if (isPublic) Assert.Equal("Your light comes on there, and you’re on its ranking.", page.Find(".cm-say").TextContent);

        await Pick(page, UnitedStates);

        Assert.Equal(("Set your state", says), (Title(page), page.Find(".cm-say").TextContent));
        page.HasWhatItsScriptLooksFor("dialog [data-cm-asking][tabindex='-1']");
        Assert.Equal(Places.States.Select(state => state.Name), Homes(page));
        Assert.False(WasClosed(page));
        Assert.Null(YourLight(page));

        await Pick(page, "Oregon");

        Assert.Equal([new UpdateUserCommand("NIGHTJAR", isPublic, UnitedStates), new UpdateUserCommand("NIGHTJAR", isPublic, UnitedStates, new StatePick(UsState.From("OR")))], Saves);
        Assert.Equal(["Oregon is your state, and your light is on there."], Said());
        Assert.Equal(("Oregon", null, null), (YourLight(page), Asked(page), Waiting(page)));
        Assert.Equal(["My Crew #5of 9", "United States 1 member", "Oregon 1 member"], Yours(page));
        Assert.True(WasClosed(page));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "CMAP-016")]
    [Trait("Verifies", "CMAP-017")]
    public async Task TheStateCanBeSkippedAndTheCountryStays(bool isSaid)
    {
        Me();
        var page = await OpenTheDialog();
        await Pick(page, UnitedStates);

        if (isSaid) await Press(page, "Not now", HomeDialog.Name);
        else await Turn(page, false);

        Assert.Equal([new UpdateUserCommand("NIGHTJAR", true, UnitedStates)], Saves);
        Assert.Equal((MapGroup.NotSetKey, "Set your state"), (YourLight(page), Waiting(page)));
        Assert.Equal(["United States of America is your country, and your light is on there."], Said());
        Assert.Equal((isSaid ? null : AsksForAState, isSaid ? 2 : 1), (Asked(page), Yours(page).Length));
        Assert.Equal(isSaid, _settings.ContainsKey(HomeQuestion.NotNowSettingKey));

        await Turn(page, true);
        Assert.Empty(page.FindAll($"#{HomeDialog.Name} .piu-actions"));
    }

    [Fact]
    [Trait("Verifies", "CMAP-017")]
    public async Task ClosingTheWindowWhileThePickIsBeingSavedBringsTheLightAllTheSame()
    {
        Me();
        var saved = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await saved.Task;
            _account = _account.LivingIn(UnitedStates, null);
        });
        var page = await OpenTheDialog();

        var pick = Pick(page, UnitedStates);
        await Turn(page, false);
        Assert.Null(YourLight(page));
        saved.SetResult();
        await pick;

        Assert.Equal((MapGroup.NotSetKey, AsksForAState), (YourLight(page), Asked(page)));
    }

    [Fact]
    [Trait("Verifies", "CMAP-017")]
    public async Task OfTwoQuickPicksOnlyTheFirstIsSaved()
    {
        Me();
        var saved = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).Returns(saved.Task);
        var page = await OpenTheDialog();

        var first = Pick(page, "Peru");
        await Pick(page, "Brazil");
        await Pick(page, "Spain", clicks: 2);
        saved.SetResult();
        await first;

        Assert.Equal([new UpdateUserCommand("NIGHTJAR", true, "Peru")], Saves);
    }

    [Fact]
    [Trait("Verifies", "CMAP-017")]
    public async Task TheSecondPressOfADoubleClickPicksNoState()
    {
        Me();
        var page = await OpenTheDialog();
        await Pick(page, UnitedStates);

        await Pick(page, "Alabama", clicks: 2);

        Assert.Null(_account.State);
        Assert.Equal("Set your state", Title(page));
    }

    [Theory]
    [InlineData("Canada", null, "Canada", "Canada is your country, and your light is on there.")]
    [InlineData(UnitedStates, "TX", "Oregon", "Oregon is your state, and your light is on there.")]
    [Trait("Verifies", "CMAP-017")]
    public async Task APickInAnOlderTabTakesNothingWithItThatWasNotAskedAbout(string country, string? state, string light, string said)
    {
        Me(country: UnitedStates);
        var page = await OpenTheDialog();
        _account = (_account with { Name = "NIGHTJAR II", IsPublic = false }).LivingIn(country, state == null ? null : UsState.From(state));

        await Pick(page, "Oregon");

        Assert.Equal(("NIGHTJAR II", false, country), (_account.Name.ToString(), _account.IsPublic, _account.Country.ToString()));
        Assert.Equal((light, said), (YourLight(page), Assert.Single(Said())));
    }

    [Fact]
    [Trait("Verifies", "CMAP-017")]
    public async Task APickThatCouldNotBeSavedSaysSoAndLeavesThePageAsItWas()
    {
        Me(isInACommunity: true);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = await OpenTheDialog();

        await Pick(page, UnitedStates);

        Assert.Equal(["Something went wrong."], Said());
        Assert.Equal((AsksForACountry, null, "Set your country"), (Asked(page), YourLight(page), Title(page)));
        Assert.False(WasClosed(page));
        Assert.Empty(JSInterop.Invocations["refreshLogin"]);
        CurrentUser.Verify(c => c.SetScopedUser(It.IsAny<User>()), Times.Never);
    }

    [Theory]
    [InlineData(null, "ote", "Côte d’Ivoire")]
    [InlineData(null, "united", "United Kingdom,United Nations,United States of America")]
    [InlineData(null, "atlantis", "")]
    [InlineData(UnitedStates, "or", "California,Colorado,Florida,Georgia,New York,North Carolina,North Dakota,Oregon")]
    [InlineData(UnitedStates, "tx", "Texas")]
    public async Task AHomeIsFoundByItsNameAndAStateByItsLettersToo(string? country, string find, string found)
    {
        Me(country: country);
        Add("Côte d’Ivoire", 3, Of(played: 2));
        var page = await OpenTheDialog();

        await page.Find($"#{HomeDialog.Name} input[type=search]").ChangeAsync(new() { Value = find });

        Assert.Equal(found, string.Join(",", Homes(page)));
        Assert.Equal(found.Length == 0 ? "No country is called “atlantis”." : null, page.FindAll(".cm-none").FirstOrDefault(none => none.Closest("dialog") != null)?.TextContent);
        if (found == "Côte d’Ivoire") Assert.Equal("2", page.Find(".cm-lands small").TextContent);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("Peru", false)]
    [Trait("Verifies", "CMAP-015")]
    public void TheWayFromACommunitysPageOpensTheQuestionIfItIsStillOne(string? country, bool isOpen)
    {
        Me(country: country);

        var page = Open(HomeQuestion.AddressOf(HomeStep.Country));

        Assert.Equal(isOpen, page.FindAll($"#{HomeDialog.Name}").Count > 0 && IsOpen(page));
    }

    [Theory]
    [InlineData(false, "Peru", true)]
    [InlineData(true, "Peru", false)]
    [Trait("Verifies", "CMAP-018")]
    public void OnlyWorldsCardAndTheCardOfThePlayersOwnCountryOfferToGoPublic(bool isPublic, string country, bool isOffered)
    {
        Me(isPublic, country);
        Add("Latin America", 9, role: CommunityRole.Member);
        Add("Spain", 9);

        var page = Open();

        Assert.Equal(isOffered ? ["World", "Peru"] : [], page.FindAll($"[data-cm-card] [commandfor={GoPublicDialog.Name}]").Select(button => button.Closest("[data-cm-card]")!.GetAttribute("aria-label")!));
        if (!isOffered) return;
        Assert.Equal("Your profile is private: you count here, and only members see your name. Communities: Go public", Words(Card(page, "Peru").QuerySelector(".off")));
        Assert.Equal(["Join by going public"], Buttons(Card(page, "World")));
        Assert.Equal(["World shows public profiles only, and yours is private.", "Anyone can open your page and see your scores and progress.", "You join the World community.",
            "Community tools can read your scores. You can turn that off right after.", "If you were public before, whoever followed you sees your progress again."], page.FindAll($"#{GoPublicDialog.Name} p").Select(p => p.TextContent));
        var stay = page.FindAll($"#{GoPublicDialog.Name} .piu-btn").Single(button => button.TextContent.Trim() == "Stay private");
        Assert.Equal((GoPublicDialog.Name, "close"), (stay.Closest("dialog")!.Id, stay.GetAttribute("command")));
        Assert.Empty(Saves);
    }

    [Theory]
    [InlineData("Peru", null, "Peru")]
    [InlineData(UnitedStates, "OR", "Oregon")]
    [InlineData(null, null, null)]
    [Trait("Verifies", "CMAP-018")]
    public async Task GoingPublicDoesWhatItDoesOnTheAccountPage(string? country, string? state, string? to)
    {
        Me(isPublic: false, country, state);
        _account = _account with { Name = "NIGHTJAR II" };
        var page = Open();
        await Turn(page, true, GoPublicDialog.Name);

        await Press(page, "Make Public", GoPublicDialog.Name);

        Assert.Equal([new UpdateUserCommand("NIGHTJAR II", true, country)], Saves);
        Mediator.Verify(m => m.Send(new SetShareWithAllToolsCommand(true), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["Account made Public"], Said());
        Assert.True(WasClosed(page, GoPublicDialog.Name));
        Assert.Empty(page.FindAll($"[data-cm-card] [commandfor={GoPublicDialog.Name}]"));
        Assert.Equal((1, to), (Numbers(page).GetProperty("turn").GetProperty("number").GetInt32(), Numbers(page).GetProperty("turn").GetProperty("to").GetString()));
        Assert.Single(JSInterop.Invocations["refreshLogin"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "CMAP-018")]
    public async Task GoingPublicThatFailsSaysSoAndShowsWhatWasSaved(bool isPublicSaved)
    {
        Me(isPublic: false, "Peru");
        if (isPublicSaved) Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        else Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open();
        await Turn(page, true, GoPublicDialog.Name);

        await Press(page, "Make Public", GoPublicDialog.Name);

        Assert.Equal(["Something went wrong."], Said());
        Assert.Equal(isPublicSaved ? 0 : 2, page.FindAll($"[data-cm-card] [commandfor={GoPublicDialog.Name}]").Count);
        Assert.Equal(isPublicSaved, WasClosed(page, GoPublicDialog.Name));
        Mediator.Verify(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>()), isPublicSaved ? Times.Once : Times.Never);
    }
}
