using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class GameArtTests : ComponentTestBase
{
    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [InlineData(ArtKind.Grade, "SSS+", MixEnum.Phoenix2, "letters/sssplus.png", "SSS+", "SSS+")]
    [InlineData(ArtKind.Grade, "SSS", MixEnum.XX, "letters/sss.png", "SSS", "SSS")]
    [InlineData(ArtKind.Grade, "SSS", MixEnum.Rise, "letters/Rise/sss.png", "SSS", "SSS")]
    [InlineData(ArtKind.Plate, "Marvelous Game", MixEnum.Phoenix, "plates/mg.png", "Marvelous Game", "MG")]
    [InlineData(ArtKind.Plate, "Superb Game", MixEnum.Rise, "plates/Rise/sg.png", "No Miss", "NM")]
    [InlineData(ArtKind.Plate, "No Miss", MixEnum.Rise, "plates/Rise/sg.png", "No Miss", "NM")]
    [InlineData(ArtKind.Command, "Pass SSS+", null, "commands/Pass_Grade_SSS+.png", "Pass SSS+", "Pass SSS+")]
    [InlineData(ArtKind.Command, "Pass MG", null, "commands/Pass_Plate_MG.png", "Pass MG", "Pass MG")]
    [InlineData(ArtKind.Mix, "Phoenix 2", null, "/img/mixes/phoenix2.png", "Phoenix 2", "Phoenix 2")]
    [InlineData(ArtKind.Mix, "RISE Arcade", null, "/img/mixes/rise.png", "RISE Arcade", "RISE Arcade")]
    public void ItIsTheGamesOwnFileAndRightBehindItAreItsWordsInTheSameRoom(ArtKind kind, string name, MixEnum? mix, string file, string aloud, string words)
    {
        var art = Draw(kind, name, mix);
        var (picture, instead) = (art.Find("img.piu-art"), art.Find("img + [data-instead]"));

        Assert.EndsWith(file, picture.GetAttribute("src"));
        Assert.Equal((aloud, aloud, words), (picture.GetAttribute("alt"), instead.GetAttribute("aria-label"), instead.TextContent));
        Assert.Equal((picture.GetAttribute("style"), picture.GetAttribute("data-kind")), (instead.GetAttribute("style"), instead.GetAttribute("data-kind")));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [InlineData(ArtKind.Plate, "Perfect Game", MixEnum.XX)]
    [InlineData(ArtKind.Plate, "Talented Game", MixEnum.Rise)]
    [InlineData(ArtKind.Grade, "SSS+", MixEnum.Rise)]
    [InlineData(ArtKind.Grade, "AAA", MixEnum.XX)]
    [InlineData(ArtKind.Mix, "Prime 2", null)]
    [InlineData(ArtKind.Command, "Pass", null)]
    public void WhatAMixHasNoPictureOfIsItsWholeName(ArtKind kind, string name, MixEnum? mix)
    {
        var art = Draw(kind, name, mix);

        Assert.Empty(art.FindAll("img, [data-instead]"));
        Assert.Equal(name, art.Find(".piu-art[data-words]").TextContent);
    }

    [Theory]
    [InlineData(ArtKind.Grade)]
    [InlineData(ArtKind.Plate)]
    public void AGradeAndAPlateNeedTheirMix(ArtKind kind)
    {
        Assert.Throws<InvalidOperationException>(() => Draw(kind, "SSS+", null));
    }

    [Fact]
    public void WhatIsNotReachedYetSaysSoAndWhatIsSaidBesideItIsNotReadTwice()
    {
        var off = RenderComponent<GameArt>(p => p.Add(a => a.Art, ArtKind.Grade).Add(a => a.Name, "SSS+").Add(a => a.Mix, MixEnum.Phoenix2).Add(a => a.Off, true).Add(a => a.Size, Size.Large)).Find("img");
        var flag = RenderComponent<GameArt>(p => p.Add(a => a.Art, ArtKind.Flag).Add(a => a.Name, "Brazil").Add(a => a.Picture, "https://piu.test/brazil.png").Add(a => a.Hidden, true));

        Assert.Equal(("SSS+, not reached yet", true, "large"), (off.GetAttribute("alt"), off.HasAttribute("data-off"), off.GetAttribute("data-size")));
        Assert.Equal(("https://piu.test/brazil.png", "", "true"), (flag.Find("img").GetAttribute("src"), flag.Find("img").GetAttribute("alt"), flag.Find("[data-instead]").GetAttribute("aria-hidden")));
    }

    private IRenderedComponent<GameArt> Draw(ArtKind kind, string name, MixEnum? mix) => RenderComponent<GameArt>(p => p.Add(a => a.Art, kind).Add(a => a.Name, name).Add(a => a.Mix, mix));
}
