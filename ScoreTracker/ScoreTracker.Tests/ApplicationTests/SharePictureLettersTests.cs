using System.Linq;
using System.Threading.Tasks;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.Records;
using SkiaSharp;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SharePictureLettersTests
{
    private const string FrenchThousands = "985\u202F123";

    private static readonly SKColor Ink = SKColors.White;

    private static SKColor[] Written(string text, bool bold, SKTypeface? whatTheServerGave)
    {
        using var picture = new SKBitmap(400, 60);
        using var canvas = new SKCanvas(picture);
        canvas.Clear(SKColors.Black);
        using var letters = new ShareLetters(Ink, 32, bold, whatTheServerGave);
        letters.Draw(canvas, text, 4, 40);
        canvas.Flush();
        return picture.Pixels;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DLIMG-011")]
    public void AServerWithoutArialWritesInOurOwnLetters(bool bold)
    {
        var ours = Written("Doubles 20", bold, null);

        Assert.InRange(ours.Count(pixel => pixel == Ink), 200, 5_000);
        Assert.Equal(ours, Written("Doubles 20", bold, SKTypeface.FromFamilyName("no such letters")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DLIMG-011")]
    public void ThereAFrenchNumberHasASpaceAndNoBox(bool bold)
    {
        Assert.Equal(Written("985 123", bold, null), Written(FrenchThousands, bold, null));

        using var letters = new ShareLetters(Ink, 32, bold, null);
        Assert.Equal(letters.MeasureText("985 123"), letters.MeasureText(FrenchThousands));
        Assert.True(letters.MeasureText("\u0141ukasz") > letters.MeasureText("ukasz"));
    }

    [Theory]
    [InlineData("https://example.com/songs/conflict.png", 140, 80)]
    [InlineData("https://example.com/letters/sss.png", 1920, 1080)]
    public void AJacketIsKeptAsSmallAsItIsDrawn(string url, int width, int height)
    {
        using var kept = SkiaShareCardRenderer.AsItIsDrawn(url, new SKBitmap(1920, 1080));

        Assert.Equal((width, height), (kept!.Width, kept.Height));
    }

    [Fact]
    [Trait("Verifies", "DLIMG-011")]
    public async Task TheTextIsOnThePictureWhateverTheServerHas()
    {
        Assert.InRange(await WrittenPixels("Doubles 20") - await WrittenPixels(" "), 200, 20_000);

        static async Task<int> WrittenPixels(string title)
        {
            using var picture = SKBitmap.Decode(await new SkiaShareCardRenderer().RenderTierListCard(new TierListShareCard(title, "", "", "#101010",
                "#101010", "#101010", "#FFFFFF", "#101010", "https://example.com", null, [])));
            return picture.Pixels.Count(pixel => pixel == Ink);
        }
    }
}
