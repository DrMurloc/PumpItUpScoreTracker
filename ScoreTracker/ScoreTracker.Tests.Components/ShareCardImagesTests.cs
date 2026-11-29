using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ShareCardImagesTests
{
    [Fact]
    public void AModernMixKeepsItsPerMixBubbleArt()
    {
        Assert.Equal("https://piuimages.arroweclip.se/difficulty/Phoenix2/s23.png",
            ShareCardImages.DifficultyBubble(MixEnum.Phoenix2, ChartType.Single, DifficultyLevel.From(23)));
        Assert.Equal("https://piuimages.arroweclip.se/difficulty/Phoenix/coop3.png",
            ShareCardImages.DifficultyBubble(MixEnum.Phoenix, ChartType.CoOp, DifficultyLevel.From(3)));
    }

    [Fact]
    public void TheSetsThatPredatePerMixArtAreServedFlat()
    {
        Assert.Equal("https://piuimages.arroweclip.se/difficulty/d21.png",
            ShareCardImages.DifficultyBubble(MixEnum.XX, ChartType.Double, DifficultyLevel.From(21)));
        Assert.Equal("https://piuimages.arroweclip.se/difficulty/s18.png",
            ShareCardImages.DifficultyBubble(MixEnum.Prime2, ChartType.Single, DifficultyLevel.From(18)));
        Assert.Equal("https://piuimages.arroweclip.se/difficulty/sp3.png",
            ShareCardImages.DifficultyBubble(MixEnum.Phoenix, ChartType.SinglePerformance, DifficultyLevel.From(3)));
    }

    [Fact]
    [Trait("Verifies", "DLIMG-011")]
    public void AChartThePageDrawsAsALegacyChipHasNoBubble()
    {
        Assert.Null(ShareCardImages.DifficultyBubble(ChartOf(MixEnum.Nx2, ChartType.Single, 7, LegacySlot.Crazy)));
        Assert.Null(ShareCardImages.DifficultyBubble(ChartOf(MixEnum.Zero, ChartType.HalfDouble, 9)));
        Assert.Null(ShareCardImages.DifficultyBubble(ChartOf(MixEnum.Fiesta2, ChartType.CoOp, 15, players: 2)));
    }

    [Fact]
    [Trait("Verifies", "DLIMG-011")]
    public void AModernChartCarriesItsOwnBubble()
    {
        Assert.Equal("https://piuimages.arroweclip.se/difficulty/Phoenix2/d26.png",
            ShareCardImages.DifficultyBubble(ChartOf(MixEnum.Phoenix2, ChartType.Double, 26)));
    }

    private static Chart ChartOf(MixEnum mix, ChartType type, int level, LegacySlot? slot = null, int? players = null) =>
        new(Guid.NewGuid(), mix,
            new Song(Name.From("Song"), SongType.Arcade, new Uri("https://piu.test/i.png"), TimeSpan.FromMinutes(2),
                Name.From("Artist"), 180),
            type, DifficultyLevel.From(level), mix, null, null, slot, players);
}
