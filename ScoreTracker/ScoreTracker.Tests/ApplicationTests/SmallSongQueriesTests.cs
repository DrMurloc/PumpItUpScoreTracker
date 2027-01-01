using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SmallSongQueriesTests : FilterHandlerTestBase
{
    [Fact]
    [Trait("Verifies", "DETAILS-025")]
    [Trait("Verifies", "GHOST-002")]
    public async Task AChartsSongSaysHowManyChartsItHasHadOnAnyMixAndAGhostIsNone()
    {
        var chart = AChart("Good Night", 20);
        var ghost = AChart("Good Night", 24, more: c => c.AsGhost());
        var alone = AChart("Nobody Saw It", 24, more: c => c.AsGhost());
        Seed(chart, AChart("Good Night", 3, MixEnum.Prime2), ghost, alone, AChart("Another", 9));
        var handler = new GetSongOfAChartHandler(Songs());

        Assert.Equal(("Good Night", 2), await handler.Handle(new GetSongOfAChartQuery(ghost.Id), CancellationToken.None) is { } song ? (song.Song.Name.ToString(), song.Charts) : default);
        Assert.Null(await handler.Handle(new GetSongOfAChartQuery(alone.Id), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task EverySongThatHasAChartHasOneAddressInTheSitemap()
    {
        Seed(AChart("Step", 5, more: c => c.WithArtist("KARA")), AChart("STEP", 7, more: c => c.WithArtist("SID-Sound")), AChart("Good Night", 20), AChart("Good Night", 21), AChart("Nobody Saw It", 24, more: c => c.AsGhost()));

        Assert.Equal(["/Songs/good-night", "/Songs/step-kara", "/Songs/step-sid-sound"], await new GetSongAddressesHandler(Charts.Object).Handle(new GetSongAddressesQuery(), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task EverybodyWithAPageHasOneAddressInTheSitemapSongArtistsFirst()
    {
        Seed(AChart("Step", 5, more: c => c.WithArtist("KARA").WithStepArtist("NIMGO")), AChart("Wanna", 7, more: c => c.WithArtist("KARA").WithStepArtist("NIMGO")), AChart("Mister", 9, more: c => c.WithArtist("KARA & BanYa").WithStepArtist("EXC")), AChart("Bee", 9, more: c => c.WithArtist("BanYa").WithStepArtist("ANDAMIRO")));

        Assert.Equal(["/Artists/banya", "/Artists/kara", "/StepArtists/nimgo"], await new GetArtistAddressesHandler(Songs()).Handle(new GetArtistAddressesQuery(), CancellationToken.None));
    }
}
