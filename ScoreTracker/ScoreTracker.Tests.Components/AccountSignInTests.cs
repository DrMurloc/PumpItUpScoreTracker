using System.Security.Authentication;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountSignInTests : AccountTestBase
{
    private const string WrongPassword = "correct-horse-battery";

    private readonly Guid _other = Guid.NewGuid();

    private Exception? _refusal;
    private ExternalLinkOutcome _outcome = new(ExternalLinkResult.Linked, null);

    public AccountSignInTests()
    {
        Logins = ["PiuGame", "Discord", "PiuGame"];
        Mediator.Setup(m => m.Send(It.IsAny<DisconnectExternalProviderCommand>(), It.IsAny<CancellationToken>())).Returns((DisconnectExternalProviderCommand command, CancellationToken _) =>
        {
            if (Logins.Contains(command.LoginProviderName) && Logins.Distinct().Count() == 1) throw new CannotRemoveLastExternalLoginException();
            Logins = Logins.Where(login => login != command.LoginProviderName).ToArray();
            return Task.CompletedTask;
        });
        Answer<GetPiuGameAccountIdentityQuery, PiuGameAccountIdentity>(query => _refusal != null ? throw _refusal : new PiuGameAccountIdentity(query.Username, "NIGHTJAR", null, [new GameCardRecord("NIGHTJAR", "77", true)]));
        Answer<LinkExternalAliasesCommand, ExternalLinkOutcome>(_ =>
        {
            if (_outcome.Result == ExternalLinkResult.Linked) Logins = [.. Logins, "PiuGame"];
            return _outcome;
        });
    }

    private static string Flat(IElement element) => string.Join(" ", Words(element).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Words(INode node) => node is IElement { ChildNodes.Length: > 0 } element
        ? $"{string.Concat(element.ChildNodes.Select(Words))}{(element.LocalName == "span" ? "" : " ")}"
        : node.TextContent;

    private static string Corner(IRenderedFragment page) => Flat(page.Find(".ac-pane figcaption [role=status]"));

    private static string[] Door(IRenderedFragment page) => page.FindAll(".ac-door > li").Select(row => $"{Flat(row.QuerySelector(".way")!)} | {Flat(row.QuerySelector(".gets")!)} | {Act(row)}").ToArray();

    private static string Act(IElement row) => row.QuerySelector(".act > small") is { } why ? Flat(why) : Flat(row.QuerySelector("[data-ask], [data-connect]")!);

    private static string? Row(IRenderedFragment page) => page.Find("[data-row=signin] .note").TextContent.Trim();

    private static ConfirmButton Asking(IRenderedFragment page, string way) => page.FindComponents<ConfirmButton>().Single(button => button.Instance.Question == $"Disconnect {way}?").Instance;

    private static Task Disconnect(IRenderedFragment page, string way) => page.InvokeAsync(() => Asking(page, way).OnConfirm.InvokeAsync());

    private static LoginFields Box(IRenderedFragment page) => page.FindComponent<LoginFields>().Instance;

    private static Task Type(IRenderedFragment page, string username, string password) => page.InvokeAsync(() => Box(page).ValueChanged.InvokeAsync(new PiuLogin(username, password)));

    private static IElement Go(IRenderedFragment page) => page.Find("[data-do=piugame]");

    private static async Task Connect(IRenderedFragment page, string password = WrongPassword)
    {
        await page.InvokeAsync(() => page.FindComponents<Dialog>().Single(dialog => dialog.Instance.Title == "Connect PIUGAME").Instance.OpenChanged.InvokeAsync(true));
        await Type(page, "nightjar", password);
        await Go(page).ClickAsync(new MouseEventArgs());
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-001")]
    [Trait("Verifies", "SIGNMETH-003")]
    public void TheWindowIsTheSignInPageWithWhatEachButtonOpensAndWhatCanBeDone()
    {
        var page = Open("/Account?tab=signin");

        Assert.Equal("Every way you connect opens this account. One you haven’t connected opens another account, or makes a new, empty one.", page.Find(".ac-lede").TextContent);
        Assert.Equal(("The sign-in page", "What each button opens"), (page.Find(".ac-pane figcaption b").TextContent, Corner(page)));
        Assert.Equal(new[]
        {
            "Sign in with Discord | NIGHTJAR | Disconnect", "Sign in with Google | Another account, or a new, empty one | Connect", "Sign in with PIUGAME | NIGHTJAR | Disconnect"
        }, Door(page));
        var connect = page.Find("[data-connect=Google]");
        Assert.Equal(("Connect Google", "/Login/Google/Link?returnUrl=%2FAccount%3Fopen%3Dsignin"), (connect.GetAttribute("aria-label"), connect.GetAttribute("href")));
        Assert.Empty(page.FindAll(".ac-pane .piu-notice"));
        Assert.Equal("Two accounts already? Merge them, and every way in opens the one you keep. Merge another account", Flat(page.Find(".ac-pane > .ac-line")));
        Assert.DoesNotContain("Facebook", page.Find(".ac-pane").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-001")]
    public void AnOldFacebookSignInStandsUnderTheOthersWhileTheAccountHoldsIt()
    {
        Logins = ["Facebook", "Google"];

        Assert.Equal(new[]
        {
            "Sign in with Discord | Another account, or a new, empty one | Connect", "Sign in with Google | NIGHTJAR | Disconnect",
            "Sign in with PIUGAME | Another account, or a new, empty one | Connect", "Sign in with Facebook | NIGHTJAR | Disconnect"
        }, Door(Open("/Account?open=signin")));
    }

    [Theory]
    [Trait("Verifies", "SIGNMETH-002")]
    [Trait("Verifies", "SIGNMETH-010")]
    [InlineData("Google", "Google", "Connect a second one, so losing it doesn’t lock you out.")]
    [InlineData("Facebook", "Facebook", "Connect a second one, so losing it doesn’t lock you out.")]
    [InlineData("PiuGame", "PIUGAME", "It depends on piugame.com being reachable. Connect a second one, so losing it doesn’t lock you out.")]
    public void ASingleWayInIsSaidOnThePageAndOnItsRowAndCannotBeDisconnected(string login, string name, string advice)
    {
        Logins = [login, login];

        var page = Open("/Account?open=signin");

        Assert.Equal($"{name} is your only way in", page.Find(".ac-pane .piu-notice b").TextContent);
        Assert.Equal(advice, Flat(page.Find(".ac-pane .piu-notice p")));
        Assert.Equal($"{name} is your only way in", Row(page));
        Assert.Equal($"Sign in with {name} | NIGHTJAR | Your only way in, so it can’t be disconnected", Assert.Single(Door(page), row => row.Contains("NIGHTJAR")));
        Assert.Empty(page.FindComponents<ConfirmButton>());
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-011")]
    public async Task DisconnectingAsksOnTheSpotNamesWhatIsLeftAndRemovesThatWay()
    {
        Logins = ["Discord", "Google", "PiuGame"];
        var page = Open("/Account?open=signin");
        var asks = Asking(page, "PIUGAME");
        Assert.Equal(("You still sign in with Discord or Google.", "Disconnect", "Keep"), (asks.Note, asks.Yes, asks.No));
        Assert.All(page.FindAll(".ac-door > li"), row => Assert.True(row.HasAttribute("data-asks")));

        await Disconnect(page, "PIUGAME");

        Mediator.Verify(m => m.Send(new DisconnectExternalProviderCommand("PiuGame"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("Sign-in method disconnected", Corner(page));
        Assert.Equal("Sign in with PIUGAME | Another account, or a new, empty one | Connect", Door(page)[2]);
        Assert.Equal("Discord, Google", Row(page));
        Assert.Equal("You still sign in with Google.", Asking(page, "Discord").Note);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-010")]
    public async Task AWayRemovedElsewhereInBetweenLeavesTheLastOneAndThePageSaysSo()
    {
        var page = Open("/Account?open=signin");
        Logins = ["Discord"];

        await Disconnect(page, "Discord");

        Assert.Equal(new[] { "Discord" }, Logins);
        Assert.Equal("Nothing changed", Corner(page));
        Assert.Equal("Sign in with Discord | NIGHTJAR | Your only way in, so it can’t be disconnected", Door(page)[0]);
        Assert.Equal("Discord is your only way in", Row(page));
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-010")]
    public async Task TwoWaysDisconnectedBeforeTheFirstAnswerLeaveOne()
    {
        var page = Open("/Account?open=signin");
        var held = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(new DisconnectExternalProviderCommand("Discord"), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await held.Task;
            Logins = Logins.Where(login => login != "Discord").ToArray();
        });

        var presses = Task.WhenAll(Disconnect(page, "Discord"), Disconnect(page, "PIUGAME"));
        Mediator.Verify(m => m.Send(new DisconnectExternalProviderCommand("PiuGame"), It.IsAny<CancellationToken>()), Times.Never);
        await page.InvokeAsync(held.SetResult);
        await presses;

        Assert.Equal(new[] { "PiuGame", "PiuGame" }, Logins);
        Assert.Equal("PIUGAME is your only way in", Row(page));
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-007")]
    [Trait("Verifies", "SIGNMETH-008")]
    public async Task ConnectingPiugameTakesBothWordsAndEmptiesTheBoxAndShowsTheWay()
    {
        Logins = ["Discord"];
        var page = Open("/Account?open=signin");
        Assert.Equal(("account-piugame", "show-modal"), (page.Find("[data-connect=PIUGAME]").GetAttribute("commandfor"), page.Find("[data-connect=PIUGAME]").GetAttribute("command")));
        Assert.Equal("Your username and password go straight to piugame.com and are never stored.", page.Find(".ac-piugame > .ac-note").TextContent);
        foreach (var (username, password) in new[] { ("", ""), ("nightjar", " "), (" ", "secret") })
        {
            await Type(page, username, password);
            Assert.True(Go(page).HasAttribute("disabled"));
        }

        await Connect(page);

        Mediator.Verify(m => m.Send(It.Is<LinkExternalAliasesCommand>(c => c.LoginProviderName == "PiuGame" && c.ExternalIds.SequenceEqual(new[] { "mbid:nightjar", "card:77" })), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("Sign-in method connected", Corner(page));
        Assert.Equal("Discord, PIUGAME", Row(page));
        Assert.Equal(new PiuLogin(), Box(page).Value);
        Assert.StartsWith("close", page.Find("#account-piugame").GetAttribute("data-wish"));
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-007")]
    public async Task WhileItRunsNothingInTheBoxAnswersAndASecondPressAsksNothing()
    {
        Logins = ["Discord"];
        var held = new TaskCompletionSource<PiuGameAccountIdentity>();
        Mediator.Setup(m => m.Send(It.IsAny<GetPiuGameAccountIdentityQuery>(), It.IsAny<CancellationToken>())).Returns(held.Task);
        var page = Open("/Account?open=signin");

        var press = Connect(page);
        Assert.True(page.Find(".ac-piugame").HasAttribute("inert"));
        Assert.All(page.FindAll("#account-piugame .foot button"), button => Assert.True(button.HasAttribute("disabled") || button.GetAttribute("aria-busy") == "true"));
        await page.InvokeAsync(() => Box(page).OnEnter.InvokeAsync());
        await page.InvokeAsync(() => held.SetResult(new PiuGameAccountIdentity("nightjar", "NIGHTJAR", null, [])));
        await press;

        Mediator.Verify(m => m.Send(It.IsAny<GetPiuGameAccountIdentityQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<LinkExternalAliasesCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    public static TheoryData<Exception, string> Refusals() => new()
    {
        { new InvalidCredentialException(), "piugame.com didn’t take that username and password." },
        { new HttpRequestException(), "Could not reach PIUGAME, try again later" },
        { new TaskCanceledException(), "Could not reach PIUGAME, try again later" },
        { new NoGameAccountAssociatedException(), "Your account is not associated with a game profile yet. Play a game on your account first, then try again." },
        { new InvalidOperationException($"asked with {WrongPassword}"), "That didn’t work." }
    };

    [Theory]
    [Trait("Verifies", "SIGNMETH-009")]
    [MemberData(nameof(Refusals))]
    public async Task ARefusedPiugameKeepsTheBoxOpenWithTheNameAndNeverThePassword(Exception refusal, string said)
    {
        Logins = ["Discord"];
        _refusal = refusal;
        var page = Open("/Account?open=signin");

        await Connect(page);

        Assert.Equal((new PiuLogin("nightjar"), said), (Box(page).Value, Box(page).Error));
        Assert.True(Go(page).HasAttribute("disabled"));
        Assert.False(page.Find(".ac-piugame").HasAttribute("inert"));
        Assert.StartsWith("open", page.Find("#account-piugame").GetAttribute("data-wish"));
        Assert.DoesNotContain(WrongPassword, page.Markup);
        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0] is LinkExternalAliasesCommand);

        await page.InvokeAsync(() => page.FindComponents<Dialog>().Single(dialog => dialog.Instance.Title == "Connect PIUGAME").Instance.OpenChanged.InvokeAsync(false));
        Assert.Equal((new PiuLogin(), (string?)null), (Box(page).Value, Box(page).Error));
    }

    [Theory]
    [Trait("Verifies", "SIGNMETH-008")]
    [Trait("Verifies", "MERGE-003")]
    [InlineData(".ac-notices button")]
    [InlineData(".ac-pane > .ac-line button")]
    public async Task APiugameOfAnotherAccountInvitesToMergeAndProvesThatAccount(string way)
    {
        Logins = ["Discord"];
        _outcome = new ExternalLinkOutcome(ExternalLinkResult.ConflictingAccount, _other);
        var page = Open("/Account?open=signin");

        await Connect(page);

        Assert.Equal("This sign-in method is connected to a different account", Corner(page));
        Assert.Equal("Discord is your only way in", Row(page));
        Assert.Equal("This sign-in method belongs to another account You can merge the two accounts. Review and merge", Flat(page.Find(".ac-notices .piu-notice")));
        Assert.True(Services.GetRequiredService<AccountProofService>().HasProof(MyId, _other));
        Assert.DoesNotContain($"{_other}", page.Markup);

        await page.Find(way).ClickAsync(new MouseEventArgs());
        Assert.Equal("Merge another account", page.Find("dialog .head h2").TextContent);
        Assert.Contains($"/Account/Merge?with={_other}", Script.Invocations["show"].Last().Arguments[0]!.ToString());
    }

    [Theory]
    [Trait("Verifies", "SIGNMETH-006")]
    [InlineData("Linked", "Sign-in method connected")]
    [InlineData("AlreadyLinked", "This sign-in method is already connected to your account")]
    [InlineData("Conflict", "This sign-in method is connected to a different account")]
    public void ComingBackFromAProviderSaysOnceHowItWent(string result, string said)
    {
        Services.GetRequiredService<LeftForThePlayer>().Leave(MyId, new SignInMethodConnected(result));

        Assert.Equal(said, Corner(Open("/Account?open=signin")));
        Assert.Equal("What each button opens", Corner(Open("/Account?open=signin")));
    }

    [Theory]
    [Trait("Verifies", "SIGNMETH-006")]
    [InlineData("?linkResult=Linked&linkProvider=Google")]
    [InlineData("?linkResult=AlreadyLinked")]
    [InlineData("?linkResult=Conflict&mergeWith=66666666-6666-6666-6666-666666666666")]
    [InlineData("?mergeWith=4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75")]
    public void ALinkResultSomebodyTypedOpensTheSettingAndClaimsNothing(string typed)
    {
        Services.GetRequiredService<LeftForThePlayer>().Leave(Guid.NewGuid(), new SignInMethodConnected("Linked"));

        var page = Open($"/Account{typed}");

        Assert.Equal("Ways to sign in", page.Find("dialog .head h2").TextContent);
        Assert.Equal("What each button opens", Corner(page));
        Assert.Empty(page.FindAll(".ac-notices"));
        Assert.DoesNotContain("66666666", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "MERGE-003")]
    public async Task OnAPhoneTheInvitationToMergeStandsInTheSheetAndOnTopOfThePageOnceItIsClosed()
    {
        TheWindowIs(wide: false);
        Logins = ["Discord"];
        _outcome = new ExternalLinkOutcome(ExternalLinkResult.ConflictingAccount, _other);
        var page = Open("/Account?open=signin");

        await Connect(page);

        Assert.Contains("This sign-in method belongs to another account", page.Find(".ac-pane > .piu-notice").TextContent);
        Assert.Empty(page.FindAll(".ac-notices"));
        await page.InvokeAsync(() => page.FindComponent<AccountPage>().Instance.Closed(0));
        Assert.Contains("This sign-in method belongs to another account", page.Find(".ac-notices").TextContent);

        await page.Find("[data-row=signin] button.title").ClickAsync(new MouseEventArgs());
        await page.Find(".ac-pane > .piu-notice button").ClickAsync(new MouseEventArgs());
        Assert.Equal("Merge another account", page.Find("dialog .head h2").TextContent);
        Assert.Contains($"/Account/Merge?with={_other}", Script.Invocations["show"].Last().Arguments[0]!.ToString());
    }

    [Theory]
    [Trait("Verifies", "MERGE-003")]
    [Trait("Verifies", "SIGNMETH-006")]
    [InlineData(true, ".ac-notices", ".ac-pane")]
    [InlineData(false, ".ac-pane", ".ac-notices")]
    public void AProviderOfAnotherAccountInvitesToMergeOnceWhereItIsSeen(bool isWide, string where, string elsewhere)
    {
        TheWindowIs(isWide);
        Services.GetRequiredService<AccountProofService>().RecordProof(MyId, _other);

        var page = Open($"/Account?linkResult=Conflict&linkProvider=Discord&mergeWith={_other}");

        Assert.Contains("This sign-in method belongs to another account", page.Find(where).TextContent);
        Assert.DoesNotContain(page.FindAll(elsewhere), part => part.TextContent.Contains("belongs to another account"));
        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0] is GetUserSignInProvidersQuery || call.Arguments[0] is GetUserByIdQuery { UserId: var asked } && asked == _other);
    }
}
