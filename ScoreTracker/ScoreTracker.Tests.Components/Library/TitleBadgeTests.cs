using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TitleBadgeTests : ComponentTestBase
{
    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void EveryLevelHasThePictureTheSiteShowsForItToday(MixEnum mix)
    {
        foreach (var level in Phoenix2PumbilityLevel.All(mix).Where(level => level.IsRanked))
        {
            var name = PumbilityLevelLabel.Of(level, "");
            var today = RenderComponent<PumbilityLevelBadge>(p => p.Add(b => b.Level, level)).Find("img").GetAttribute("src");

            Assert.All([name, name.Replace("[P.B] ", "")], written => Assert.Equal((written, today), (written, Draw(written, mix).Find("img.gem").GetAttribute("src"))));
        }
    }

    [Theory]
    [InlineData("[S] EXPERT LV.1", MixEnum.Phoenix2)]
    [InlineData("[P.B] DIAMOND", MixEnum.Phoenix2)]
    [InlineData("DIAMOND LV.6", MixEnum.Phoenix2)]
    [InlineData("DIAMOND LV.4", MixEnum.Phoenix)]
    [InlineData("The Master", MixEnum.Phoenix)]
    [InlineData("SPECIALIST", MixEnum.XX)]
    public void EveryOtherTitleIsItsWords(string name, MixEnum mix)
    {
        var badge = Draw(name, mix);

        Assert.Equal(name, badge.Find(".piu-titlebadge > .name").TextContent);
        Assert.Empty(badge.FindAll("img, svg"));
    }

    [Fact]
    public void AMixWithoutTitlesDrawsNothing()
    {
        Assert.Equal("", Draw("DIAMOND LV.4", MixEnum.Prime2).Markup.Trim());
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-002")]
    public void RightBehindThePictureIsAStoneInItsColorWithItsLevelThatIsReadTheSame()
    {
        var alone = Draw("DIAMOND LV.4", MixEnum.Phoenix2);
        var stone = alone.Find("img.gem + svg.gem[data-instead]");

        Assert.Equal(("DIAMOND LV.4", "DIAMOND LV.4", "diamond", "4"), (alone.Find("img").GetAttribute("alt"), stone.GetAttribute("aria-label"), stone.GetAttribute("data-gem"), stone.TextContent));
        Assert.Empty(alone.FindAll(".name"));
    }

    [Fact]
    public void WithItsNameBesideItThePictureIsNotReadTwice()
    {
        var badge = RenderComponent<TitleBadge>(p => p.Add(b => b.Name, "ABYSS ABSOLUTE").Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.ShowName, true).Add(b => b.Href, "/Titles").Add(b => b.Size, Size.Small));

        Assert.Equal(("", "true", "ABYSS ABSOLUTE"), (badge.Find("a[href='/Titles'] > img").GetAttribute("alt"), badge.Find("svg").GetAttribute("aria-hidden"), badge.Find(".name").TextContent));
        Assert.Equal(("small", "no"), (badge.Find("a").GetAttribute("data-size"), badge.Find("a").GetAttribute("translate")));
    }

    private IRenderedComponent<TitleBadge> Draw(string name, MixEnum mix) => RenderComponent<TitleBadge>(p => p.Add(b => b.Name, name).Add(b => b.Mix, mix));
}
