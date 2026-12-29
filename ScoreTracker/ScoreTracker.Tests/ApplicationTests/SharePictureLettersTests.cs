using System.Linq;
using System.Threading.Tasks;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.Records;
using SkiaSharp;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SharePictureLettersTests
{
    private const string Ink = "#FFFFFF";

    [Theory]
    [InlineData("barlow-condensed-700", 700)]
    [InlineData("barlow-condensed-600", 600)]
    [Trait("Verifies", "DLIMG-011")]
    public void AServerWithoutArialGetsOurOwnLetters(string ours, int weight)
    {
        Assert.All(new[] { null, SKTypeface.FromFamilyName("no such letters") }.Where(given => given?.FamilyName != "Arial"),
            given => Assert.Equal(("Barlow", weight), Named(SkiaShareCardRenderer.ArialOr(ours, given))));

        static (string, int) Named(SKTypeface letters) => (letters.FamilyName, letters.FontWeight);
    }

    [Fact]
    [Trait("Verifies", "DLIMG-011")]
    public async Task TheTextIsThereWhateverTheServerHas()
    {
        Assert.InRange(await WrittenPixels("Doubles 20") - await WrittenPixels(" "), 200, 20_000);

        static async Task<int> WrittenPixels(string title)
        {
            using var picture = SKBitmap.Decode(await new SkiaShareCardRenderer().RenderTierListCard(new TierListShareCard(title, "", "", "#101010",
                "#101010", "#101010", Ink, "#101010", "https://example.com", null, [])));
            return picture.Pixels.Count(pixel => pixel == SKColor.Parse(Ink));
        }
    }
}
