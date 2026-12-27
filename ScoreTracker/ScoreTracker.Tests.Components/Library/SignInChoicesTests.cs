using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SignInChoicesTests : ComponentTestBase
{
    private readonly List<SignInWay> _letGo = [];

    public SignInChoicesTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-027")]
    public void TheyStandInOneOrderAsLinksThatBringYouBack()
    {
        Assert.Equal([
            "Sign in with Discord /Login/Discord?returnUrl=%2FPumbility%3Fpage%3D2", "Sign in with Google /Login/Google?returnUrl=%2FPumbility%3Fpage%3D2", "Sign in with PIUGAME /PiuGameLogin?returnUrl=%2FPumbility%3Fpage%3D2"
        ], LinksOf(Draw(p => p.Add(s => s.ReturnTo, "/Pumbility?page=2"))));
    }

    [Fact]
    [Trait("Verifies", "LIB-027")]
    public void WithoutAnAddressTheyBringYouBackToThisPage()
    {
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo("/Rivals/Invite/7Q4K?from=chat");

        Assert.Equal("Sign in with Discord /Login/Discord?returnUrl=%2FRivals%2FInvite%2F7Q4K%3Ffrom%3Dchat", LinksOf(Draw())[0]);
    }

    [Theory]
    [Trait("Verifies", "LIB-027")]
    [InlineData("https://example.com/")]
    [InlineData("//example.com/")]
    [InlineData("/\\example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/Login")]
    public void AnAddressThatIsNotAPathOnThisSiteIsLeftOut(string from)
    {
        Assert.Equal(["Sign in with Discord /Login/Discord", "Sign in with Google /Login/Google", "Sign in with PIUGAME /PiuGameLogin"], LinksOf(Draw(p => p.Add(s => s.ReturnTo, from))));
        Assert.Equal(["Connect Discord /Login/Discord/Link", "Connect Google /Login/Google/Link"], LinksOf(Draw(p => p.Add(s => s.ReturnTo, from).Add(s => s.Connected, Ways(SignInWay.PiuGame)))));
        Assert.Equal(["Sign in with Google /Login/Google/Verify"], LinksOf(Draw(p => p.Add(s => s.ReturnTo, from).Add(s => s.Proves, Ways(SignInWay.Google)))));
    }

    [Fact]
    [Trait("Verifies", "LIB-027")]
    public void ToProveAnotherAccountOnlyItsOwnWaysAreOfferedAndNoneSignsYouIn()
    {
        Assert.Equal(["Sign in with Google /Login/Google/Verify?returnUrl=%2FAccount%2FMerge"], LinksOf(Draw(p => p.Add(s => s.ReturnTo, "/Account/Merge").Add(s => s.Proves, Ways(SignInWay.Google)))));

        var old = Draw(p => p.Add(s => s.ReturnTo, "/Account/Merge").Add(s => s.Proves, Ways(SignInWay.PiuGame, SignInWay.Facebook, SignInWay.Discord)).Add(s => s.PiuGameOpens, "piugame"));
        Assert.Equal(["Sign in with Discord", "Sign in with Facebook", "Sign in with PIUGAME"], old.FindAll(".piu-btn").Select(way => way.TextContent));
        Assert.Equal(("piugame", "show-modal"), (old.Find("button").GetAttribute("commandfor"), old.Find("button").GetAttribute("command")));
    }

    [Fact]
    [Trait("Verifies", "LIB-027")]
    public void EachRowSaysWhetherItIsConnectedAndAnOldFacebookStandsAfterDiscord()
    {
        Assert.Equal(["Discord: Not connected, Connect Discord", "Google: Connected, Disconnect Google", "PIUGAME: Connected, Disconnect PIUGAME"], RowsOf(Draw(p => p.Add(s => s.Connected, Ways(SignInWay.PiuGame, SignInWay.Google)))));
        Assert.Equal(["Discord: Connected, Disconnect Discord", "Facebook: Connected. New accounts can’t use it, Disconnect Facebook", "Google: Not connected, Connect Google", "PIUGAME: Not connected, Connect PIUGAME"],
            RowsOf(Draw(p => p.Add(s => s.Connected, Ways(SignInWay.Discord, SignInWay.Facebook)).Add(s => s.PiuGameOpens, "piugame"))));
    }

    [Theory]
    [Trait("Verifies", "LIB-027")]
    [InlineData(SignInWay.Discord)]
    [InlineData(SignInWay.Facebook)]
    [InlineData(SignInWay.Google)]
    [InlineData(SignInWay.PiuGame)]
    public void TheLastOneCannotBeDisconnectedAndPiugameAsksForABackup(SignInWay last)
    {
        var rows = Draw(p => p.Add(s => s.Connected, Ways(last)).Add(s => s.PiuGameOpens, "piugame"));

        Assert.Empty(rows.FindAll(".piu-confirm"));
        Assert.Single(RowsOf(rows), row => row.EndsWith("This is your only sign-in method and cannot be disconnected", StringComparison.Ordinal));
        Assert.Equal(last == SignInWay.PiuGame ? 1 : 0, rows.FindAll(".piu-notice").Count);
    }

    [Fact]
    [Trait("Verifies", "LIB-027")]
    public async Task DisconnectingAsksNamesWhatIsLeftAndTellsWhichOne()
    {
        var rows = Draw(p => p.Add(s => s.Connected, Ways(SignInWay.Discord, SignInWay.Google, SignInWay.PiuGame)));
        var ask = rows.Find("[data-disconnect=Google] > .ask");

        Assert.Equal(("Disconnect Google?", "You still sign in with Discord or PIUGAME."), (ask.QuerySelector("b")!.TextContent, ask.QuerySelector("small")!.TextContent));

        await rows.Find("[data-disconnect=Google] [data-yes]").ClickAsync(new MouseEventArgs());
        Assert.Equal([SignInWay.Google], _letGo);
    }

    [Fact]
    public void PiugameWithoutItsDialogIsRefusedWhereTheSiteHasNoPageForIt()
    {
        Assert.Throws<InvalidOperationException>(() => Draw(p => p.Add(s => s.Connected, Ways(SignInWay.Discord))));
        Assert.Throws<InvalidOperationException>(() => Draw(p => p.Add(s => s.Proves, Ways(SignInWay.PiuGame))));
    }

    private static HashSet<SignInWay> Ways(params SignInWay[] ways) => [.. ways];

    private static string[] LinksOf(IRenderedFragment drawn) => drawn.FindAll("a").Select(link => $"{link.TextContent} {link.GetAttribute("href")}").ToArray();

    private static string[] RowsOf(IRenderedFragment drawn) => drawn.FindAll("li").Select(row =>
        string.Join(", ", new[] { $"{row.QuerySelector(".title")!.TextContent}: {row.QuerySelector(".note")!.TextContent}", row.QuerySelector(".acts .piu-btn")?.TextContent.Trim() }.Where(words => !string.IsNullOrEmpty(words)))).ToArray();

    private IRenderedComponent<SignInChoices> Draw(Action<ComponentParameterCollectionBuilder<SignInChoices>>? settings = null) => RenderComponent<SignInChoices>(p =>
    {
        p.Add(s => s.OnDisconnect, EventCallback.Factory.Create<SignInWay>(this, _letGo.Add));
        settings?.Invoke(p);
    });
}
