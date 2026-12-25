using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class MonogramTests : ComponentTestBase
{
    [Theory]
    [InlineData("Bay Area Pump", "BA")]
    [InlineData("Busan Arrows", "BA")]
    [InlineData("서울 스텝스", "서")]
    [InlineData("#pumplisboa", "PU")]
    [InlineData("Élan", "ÉL")]
    [InlineData("21 Club", "2C")]
    [InlineData("NorCal–Pump", "NP")]
    [InlineData("X", "X")]
    [InlineData("!!", "?")]
    [InlineData("", "?")]
    public void ItsLettersComeFromTheNameAlone(string name, string letters)
    {
        Assert.Equal(letters, Draw(name).GetAttribute("data-letters"));
    }

    [Fact]
    public void TheSameNameHasTheSameColorHoweverItIsWrittenAndEveryColorIsUsed()
    {
        Assert.Equal(Draw("Bay Area Pump").GetAttribute("data-hue"), Draw(" BAY area pump ").GetAttribute("data-hue"));
        Assert.NotEqual(Draw("Bay Area Pump").GetAttribute("data-hue"), Draw("Busan Arrows").GetAttribute("data-hue"));
        Assert.Equal(["1", "2", "3", "4", "5", "6"], Enumerable.Range(0, 60).Select(at => Draw($"Community {at}").GetAttribute("data-hue")).Distinct().Order());
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-002")]
    public void ItsLettersLieUnderItsPicture()
    {
        var mark = RenderComponent<Monogram>(p => p.Add(m => m.Name, "Set Planner").Add(m => m.Picture, "https://piu.test/tool.png").Add(m => m.Size, ArtSize.Tile)).Find(".piu-monogram");

        Assert.Equal(("SP", "--face:2rem", "true"), (mark.GetAttribute("data-letters"), mark.GetAttribute("style"), mark.GetAttribute("aria-hidden")));
        Assert.Equal("https://piu.test/tool.png", mark.QuerySelector("img")!.GetAttribute("src"));
    }

    private AngleSharp.Dom.IElement Draw(string name) => RenderComponent<Monogram>(p => p.Add(m => m.Name, name)).Find(".piu-monogram");
}
