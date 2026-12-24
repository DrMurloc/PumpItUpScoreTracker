using ScoreTracker.Web.Components.Recaps.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SmallCopiesTests
{
    private const string Site = "https://piuimages.arroweclip.se/";

    [Theory]
    [InlineData("songs/LogIn.png", "small/songs/LogIn.webp")]
    [InlineData("avatars/4f617606e775.png", "small/avatars/4f617606e775.webp")]
    [InlineData("avatars/p2/4f617606e775.png", "small/avatars/4f617606e775.webp")]
    [InlineData("avatars%2f4f617606e775.png", "small/avatars/4f617606e775.webp")]
    [InlineData("avatars%2Fp2%2F4f617606e775.png", "small/avatars/4f617606e775.webp")]
    public void APictureOnTheImageSiteHasASmallCopy(string picture, string small)
    {
        Assert.Equal(Site + small, SmallCopies.Of(new Uri(Site + picture)));
    }

    [Theory]
    [InlineData(Site + "difficulty/Phoenix2/s20.png")]
    [InlineData(Site + "songs/LogIn.jpg")]
    [InlineData("https://example.com/songs/LogIn.png")]
    [InlineData("/kit/faces/58.webp")]
    public void AnythingElseHasNone(string picture)
    {
        Assert.Null(SmallCopies.Of(new Uri(picture, UriKind.RelativeOrAbsolute)));
    }
}
