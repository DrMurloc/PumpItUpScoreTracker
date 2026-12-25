using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class GateTests : ComponentTestBase
{
    [Theory]
    [InlineData(GateReason.SignIn, "Sign in to see this page", "Sign in", "/Login")]
    [InlineData(GateReason.Private, "This profile is private", "Player rankings", "/PlayerRankings")]
    [InlineData(GateReason.Gone, "This page is gone", "Go to the home page", "/")]
    [InlineData(GateReason.DeadLink, "This link doesn’t work any more", "Go to the home page", "/")]
    [InlineData(GateReason.NeverInThisMix, "This mix never had it", "See it in Phoenix 2", "/Mix/Set?mix=Phoenix2&redirectUrl=%2F")]
    [InlineData(GateReason.NotBuiltYet, "This page isn’t ready for this mix yet", "See it in Phoenix 2", "/Mix/Set?mix=Phoenix2&redirectUrl=%2F")]
    [InlineData(GateReason.NoScores, "This page starts with your first scores", "Import your scores", "/UploadPhoenixScores")]
    [InlineData(GateReason.Broken, "This page broke", "Try again", "/")]
    public void EachReasonHasWordsAPictureAndOneWayOnOfItsOwn(GateReason reason, string says, string way, string leadsTo)
    {
        var gate = RenderComponent<Gate>(p => p.Add(g => g.Reason, reason));
        var button = gate.Find(".piu-actions > a[data-kind=primary]");

        Assert.Equal((says, way, leadsTo), (gate.Find("h1").TextContent, button.TextContent, button.GetAttribute("href")));
        Assert.Single(gate.FindAll(".words > svg"));
        Assert.Empty(gate.FindAll(".back"));
    }

    [Fact]
    public void SigningInComesBackToThePageAndSaysSo()
    {
        var gate = RenderComponent<Gate>(p => p.Add(g => g.Reason, GateReason.SignIn).Add(g => g.Title, "Sign in to see your PUMBILITY").Add(g => g.Address, "/Pumbility?mix=xx&page=2"));

        Assert.Equal("/Login?returnUrl=%2FPumbility%3Fmix%3Dxx%26page%3D2", gate.Find("a").GetAttribute("href"));
        Assert.Equal("You’ll come back here after signing in.", gate.Find(".back").TextContent);
    }

    [Fact]
    public void AnotherMixLeadsBackToTheSamePage()
    {
        var gate = RenderComponent<Gate>(p => p.Add(g => g.Reason, GateReason.NotBuiltYet).Add(g => g.Address, "/WeeklyCharts"));

        Assert.Equal("/Mix/Set?mix=Phoenix2&redirectUrl=%2FWeeklyCharts", gate.Find("a").GetAttribute("href"));
        Assert.Empty(gate.FindAll(".back"));
    }

    [Fact]
    public void APagesOwnWayTakesThePlaceOfTheReasons()
    {
        var gate = RenderComponent<Gate>(p => p.Add(g => g.Reason, GateReason.DeadLink).Add(g => g.Note, "Ask a member for a new link.").Add(g => g.Actions, "<a>Browse communities</a>"));

        Assert.Equal(("Browse communities", "Ask a member for a new link."), (gate.Find(".piu-actions").TextContent, gate.Find(".note").TextContent));
    }

    [Fact]
    public void NothingInThePagesPictureCanBePressedAndItSaysThatThePlayerIsMadeUp()
    {
        var gate = RenderComponent<Gate>(p => p.Add(g => g.Reason, GateReason.SignIn).Add(g => g.Preview, "<button>Record a score</button>"));

        Assert.True(gate.Find(".piece").HasAttribute("inert"));
        Assert.Equal("What it looks like, with a made-up player", gate.Find("figcaption").TextContent);
        Assert.Empty(gate.FindAll(".words > svg"));
    }

    [Fact]
    public async Task ALandingCardSaysWhoAsksWhatYesDoesAndTakesAnAnswer()
    {
        var answers = new List<string>();
        var card = RenderComponent<LandingCard>(p => p.Add(c => c.Title, "Bay Area Pump").Add(c => c.Note, "You’ve been invited to join.\n42 members.").Add(c => c.Yes, "Accept invite & join")
            .Add(c => c.OnYes, () => answers.Add("yes")).Add(c => c.OnNo, () => answers.Add("no")));

        await card.Find("[data-kind=primary]").ClickAsync(new MouseEventArgs());
        await card.Find("[data-kind=quiet]").ClickAsync(new MouseEventArgs());

        Assert.Equal(["yes", "no"], answers);
        Assert.Equal(["Bay Area Pump", "Accept invite & join", "No thanks"], card.FindAll("h1, .piu-actions > *").Select(part => part.TextContent));
        Assert.Single(card.FindAll(".note > br"));
    }

    [Fact]
    public void SignedOutYesLeadsToSigningInAndBackToTheSameCard()
    {
        var card = RenderComponent<LandingCard>(p => p.Add(c => c.Title, "Haneul invites you to track them as a rival").Add(c => c.Yes, "Sign in to add them").Add(c => c.Address, "/Rivals/Invite/7Q4K-2M9X-BTRH"));

        Assert.Equal(["/Login?returnUrl=%2FRivals%2FInvite%2F7Q4K-2M9X-BTRH"], card.FindAll(".piu-actions > *").Select(way => way.GetAttribute("href")));
        Assert.Equal("You’ll come back here after signing in.", card.Find(".back").TextContent);
    }

    [Fact]
    public void OnceItIsDoneItSaysSoAndOffersOnlyWhatComesNext()
    {
        var card = RenderComponent<LandingCard>(p => p.Add(c => c.Title, "Bay Area Pump").Add(c => c.Note, "You’ve been invited").Add(c => c.Yes, "Join").Add(c => c.Address, "/Communities/Invite/7")
            .Add(c => c.Done, "You’re already a member of this community.").Add(c => c.Actions, "<a>Open community</a>"));

        Assert.Equal(("You’re already a member of this community.", "Open community"), (card.Find("h1").TextContent, card.Find(".piu-actions").TextContent));
        Assert.Empty(card.FindAll(".note, .back"));
    }

    [Fact]
    public void WithoutAnAnswerToNoItLeadsHome()
    {
        var card = RenderComponent<LandingCard>(p => p.Add(c => c.Title, "Shared randomizer settings").Add(c => c.Yes, "Save to my settings").Add(c => c.No, "Not now"));
        var single = RenderComponent<LandingCard>(p => p.Add(c => c.Title, "Shared randomizer settings").Add(c => c.Yes, "Save to my settings").Add(c => c.No, null));

        Assert.Equal(("Not now", "/"), (card.Find("a[data-kind=quiet]").TextContent, card.Find("a[data-kind=quiet]").GetAttribute("href")));
        Assert.Single(single.FindAll(".piu-actions > *"));
    }
}
