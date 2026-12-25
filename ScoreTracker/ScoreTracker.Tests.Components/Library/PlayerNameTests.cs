using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PlayerNameTests : ComponentTestBase
{
    private static readonly PlayerCard PlayerEight = new("PlayerEight") { Href = "/Player/8", Country = "Brazil", Flag = "https://piu.test/brazil.png", Picture = "https://piu.test/8.png" };

    [Fact]
    [Trait("Verifies", "GAMELIB-003")]
    public void ANameLeadsToItsPlayer()
    {
        var name = Draw(PlayerEight);

        Assert.Equal("/Player/8", name.Find("a.piu-player").GetAttribute("href"));
        Assert.Equal(("PlayerEight", ", Brazil"), (name.Find(".name").TextContent, name.Find(".piu-hide").TextContent));
        Assert.Equal(("true", "P"), (name.Find(".piu-face").GetAttribute("aria-hidden"), name.Find(".piu-face").GetAttribute("data-letter")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-003")]
    public void APrivatePlayerIsOnlyANameAndNothingSaysWhy()
    {
        var name = Draw(PlayerEight with { IsPrivate = true });

        Assert.Empty(name.FindAll("a, [href]"));
        Assert.Equal("PlayerEight", name.Find("span.piu-player > .name").TextContent);
        Assert.Equal(Draw(PlayerEight, p => p.Add(n => n.Plain, true)).Markup, name.Markup);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-003")]
    [InlineData(PlayerMark.None, new string[0])]
    [InlineData(PlayerMark.You, new[] { "You" })]
    [InlineData(PlayerMark.Rival, new[] { "Rival" })]
    [InlineData(PlayerMark.Community, new[] { "In your communities" })]
    [InlineData(PlayerMark.Both, new[] { "Rival", "In your communities" })]
    public void YouIsAWordForTheReaderAloneAndTheOthersAreSignsOfTheirOwn(PlayerMark mark, string[] signs)
    {
        var name = Draw(PlayerEight, p => p.Add(n => n.Mark, mark));

        Assert.Equal(signs, name.FindAll(".piu-sign").Select(sign => sign.QuerySelector("svg")?.GetAttribute("aria-label") ?? sign.TextContent));
        Assert.Equal(mark == PlayerMark.You, name.Markup.Contains("You", StringComparison.Ordinal));
        Assert.Equal(signs.Length, name.FindAll(".piu-sign").Select(sign => sign.InnerHtml).Distinct().Count());
    }

    [Fact]
    public void TheCheckIsForANameWithoutAMark()
    {
        Assert.Equal("On PIU Scores", Draw(PlayerEight, p => p.Add(n => n.Checked, true)).Find("svg.checked").GetAttribute("aria-label"));
        Assert.Empty(Draw(PlayerEight, p => p.Add(n => n.Checked, true).Add(n => n.Mark, PlayerMark.Rival)).FindAll("svg.checked"));
    }

    [Fact]
    public void ALineUnderItKeepsItsSignsBesideTheName()
    {
        var name = Draw(PlayerEight, p => p.Add(n => n.Note, "Pass Pusher").Add(n => n.Mark, PlayerMark.You));

        Assert.Equal(("Pass Pusher", "You", true), (name.Find(".note").TextContent, name.Find(".after").TextContent, name.Find(".piu-player").HasAttribute("data-note")));
    }

    [Fact]
    public void OnTheirOwnPageALongNameMayBreakWhereAWordInItBegins()
    {
        var name = Draw(new PlayerCard("TheLongestNameOnTheBoard"), p => p.Add(n => n.Size, ArtSize.Page));

        Assert.Equal("The<wbr>Longest<wbr>Name<wbr>On<wbr>The<wbr>Board", name.Find(".name").InnerHtml.Replace("</wbr>", ""));
        Assert.True(name.Find(".piu-player").HasAttribute("data-long"));
        Assert.Equal("TheLongestNameOnTheBoard", Draw(new PlayerCard("TheLongestNameOnTheBoard")).Find(".name").InnerHtml);
    }

    [Fact]
    public void WithoutAFaceOrAFlagNothingIsLeftOfThem()
    {
        var name = Draw(PlayerEight, p => p.Add(n => n.Face, false).Add(n => n.Flag, false));

        Assert.Empty(name.FindAll("img, .piu-face, .piu-hide, [data-flag]"));
        Assert.Equal("--face:0rem", name.Find(".piu-player").GetAttribute("style"));
    }

    [Fact]
    public void WhoLeftHasNoNameAndNoPage()
    {
        var name = Draw(SamplePlayers.WhoLeft with { Href = "/Player/8", Flag = "https://piu.test/brazil.png" });

        Assert.Equal("Someone who left", name.Find("span.piu-player[data-gone] > .name").TextContent);
        Assert.Empty(name.FindAll("a, img, [data-letter]"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [InlineData("PADAWAN", "P")]
    [InlineData("#élan", "É")]
    [InlineData("하늘", "하")]
    [InlineData("--", "?")]
    public void UnderAFaceLiesTheFirstLetterOfTheName(string player, string letter)
    {
        var face = RenderComponent<PlayerFace>(p => p.Add(f => f.Player, new PlayerCard(player) { Picture = "https://piu.test/1.png" }).Add(f => f.Size, ArtSize.Card));

        Assert.Equal((letter, player, "--face:2.5rem"), (face.Find(".piu-face").GetAttribute("data-letter"), face.Find("[role=img]").GetAttribute("aria-label"), face.Find(".piu-face").GetAttribute("style")));
        Assert.Equal("https://piu.test/1.png", face.Find(".piu-face > img").GetAttribute("src"));
    }

    [Fact]
    public void AFaceBesideItsNameIsNotReadTwice()
    {
        var face = RenderComponent<PlayerFace>(p => p.Add(f => f.Player, PlayerEight).Add(f => f.Hidden, true)).Find(".piu-face");

        Assert.Equal(("true", null, null), (face.GetAttribute("aria-hidden"), face.GetAttribute("role"), face.GetAttribute("aria-label")));
    }

    private IRenderedComponent<PlayerName> Draw(PlayerCard player, Action<ComponentParameterCollectionBuilder<PlayerName>>? more = null) => RenderComponent<PlayerName>(p =>
    {
        p.Add(n => n.Player, player);
        more?.Invoke(p);
    });
}
