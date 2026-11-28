using Bunit;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PumbilityLevelBadgeTests : ComponentTestBase
{
    [Fact]
    public void ALowRungBadgePadsItsFileName()
    {
        var cut = RenderComponent<PumbilityLevelBadge>(p => p
            .Add(x => x.Level, Phoenix2PumbilityLevel.From(MixEnum.Phoenix2, 11_050)));

        var img = cut.Find("img");
        Assert.Equal("https://piuimages.arroweclip.se/pumbility/p2/pumbility_03.png",
            img.GetAttribute("src"));
    }

    [Fact]
    public void AHighRungBadgeIsStillTwoDigits()
    {
        var cut = RenderComponent<PumbilityLevelBadge>(p => p
            .Add(x => x.Level, Phoenix2PumbilityLevel.From(MixEnum.Phoenix2, 17_602.69)));

        Assert.Equal("https://piuimages.arroweclip.se/pumbility/p2/pumbility_24.png",
            cut.Find("img").GetAttribute("src"));
    }

    [Fact]
    public void TheAltTextNamesTheRung()
    {
        var cut = RenderComponent<PumbilityLevelBadge>(p => p
            .Add(x => x.Level, Phoenix2PumbilityLevel.From(MixEnum.Phoenix2, 17_602.69)));

        Assert.Equal("PUMBILITY level [P.B] DIAMOND LV.4", cut.Find("img").GetAttribute("alt"));
    }

    [Fact]
    public void TheCapstoneAltCarriesNoLevelNumber()
    {
        var cut = RenderComponent<PumbilityLevelBadge>(p => p
            .Add(x => x.Level, Phoenix2PumbilityLevel.From(MixEnum.Phoenix2, 20_100)));

        Assert.Equal("PUMBILITY level ABYSS ABSOLUTE", cut.Find("img").GetAttribute("alt"));
    }

    [Fact]
    public void AMissingFileHidesTheImageInsteadOfBreakingIt()
    {
        var cut = RenderComponent<PumbilityLevelBadge>(p => p
            .Add(x => x.Level, Phoenix2PumbilityLevel.From(MixEnum.Phoenix2, 17_602.69)));

        Assert.Equal("this.style.display='none'", cut.Find("img").GetAttribute("onerror"));
    }

    [Fact]
    public void NoRungRendersNothing()
    {
        var cut = RenderComponent<PumbilityLevelBadge>(p => p
            .Add(x => x.Level, (Phoenix2PumbilityLevel?)null));

        Assert.Empty(cut.Markup.Trim());
    }
}
