using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class JacketTests : ComponentTestBase
{
    private static readonly Song Digitalis = SampleCharts.Digitalis.Song;

    [Theory]
    [InlineData(JacketShape.Wide, ArtSize.Row, "--jacket:4rem")]
    [InlineData(JacketShape.Wide, ArtSize.Card, "--jacket:12rem")]
    [InlineData(JacketShape.Square, ArtSize.Card, "--jacket:6.75rem")]
    [InlineData(JacketShape.Cover, ArtSize.Page, null)]
    [Trait("Verifies", "GAMELIB-002")]
    public void RightBehindItIsTheSongsFirstLetterInTheSameRoom(JacketShape shape, ArtSize size, string? room)
    {
        var jacket = RenderComponent<Jacket>(p => p.Add(j => j.Song, Digitalis).Add(j => j.Shape, shape).Add(j => j.Size, size));
        var (picture, instead) = (jacket.Find("img"), jacket.Find("img + [data-instead]"));

        Assert.Equal((Digitalis.ImagePath.ToString(), room), (picture.GetAttribute("src"), picture.GetAttribute("style")));
        Assert.Equal(("D", room, picture.ClassName, picture.GetAttribute("data-shape")), (instead.GetAttribute("data-first"), instead.GetAttribute("style"), instead.ClassName, instead.GetAttribute("data-shape")));
        Assert.NotNull(instead.GetAttribute("data-none"));
    }

    [Fact]
    public void NoWordsAreReadForItAndItWaitsUntilItIsOnScreenUnlessItIsAmongTheFirst()
    {
        Assert.Equal(("", "lazy"), (Attribute("alt", false), Attribute("loading", false)));
        Assert.Equal("eager", Attribute("loading", true));

        string? Attribute(string name, bool eager) => RenderComponent<Jacket>(p => p.Add(j => j.Song, Digitalis).Add(j => j.Eager, eager)).Find("img").GetAttribute(name);
    }

    [Fact]
    public void FadedItsPictureAndItsLetterFillTheSameBox()
    {
        var jacket = RenderComponent<Jacket>(p => p.Add(j => j.Song, Digitalis).Add(j => j.Fade, true).Add(j => j.Grey, true));
        var box = jacket.Find("span.piu-jacket[data-fade]");

        Assert.Equal(["art", "piu-jacket"], box.Children.Select(child => child.ClassName));
        Assert.Equal((true, "cover", "D"), (box.HasAttribute("data-off"), box.LastElementChild!.GetAttribute("data-shape"), box.LastElementChild.GetAttribute("data-first")));
    }
}
