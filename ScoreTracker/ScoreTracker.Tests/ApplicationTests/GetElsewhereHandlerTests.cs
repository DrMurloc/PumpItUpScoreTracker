using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetElsewhereHandlerTests : FilterHandlerTestBase
{
    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    public async Task ASongTheMixLacksComesWithTheLastMixItWasOnAndWhoeverMadeIt()
    {
        Seed([..On("Adios", "Everglow", null, XX), ..On("Adios", "Eun Ji Won", null, NxAbsolute, Fiesta), ..On("PRiMA MATERiA", "Unknown", null, Prime, Prime2), ..On("Bust Back", "Unknown", null, Zero), ..On("Bee", "BanYa", null, Prex3, Phoenix2)]);

        var found = await Elsewhere(Phoenix2);

        Assert.Equal([("Adios", "Everglow", XX, true), ("Adios", "Eun Ji Won", Fiesta, true), ("Bust Back", null, Zero, false), ("PRiMA MATERiA", "xi", Prime2, false)],
            found.Songs.OrderBy(song => song.Song.Name).ThenByDescending(song => song.LastOn == XX).Select(song => (song.Song.Name.ToString(), song.Artist, song.LastOn, song.HasANamesake)));
        Assert.Equal("Bee", Assert.Single(found.OnTheMix).Song.Name);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    [Trait("Verifies", "GHOST-003")]
    public async Task ASongOnlyAGhostChartOfWhichIsThereIsNotElsewhereAndOneThatIsAGhostEverywhereIsNowhere()
    {
        Seed(AChart("Conflict", 20, Prime), AChart("Conflict", 21, more: c => c.AsGhost()), AChart("Midnight Sonata", 23, Rise, c => c.AsGhost()));

        Assert.Empty((await Elsewhere(Phoenix2)).Songs);
        Assert.Equal(["Conflict"], (await Elsewhere(XX)).Songs.Select(song => song.Song.Name.ToString()));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    [Trait("Verifies", "ARTIST-002")]
    public async Task SomebodyComesWithAllTheyMadeTheirOtherNamesAndTheirFirstSongs()
    {
        Seed([..On("Hypnosis", "SLAM", "NIMGO", Zero), ..On("Slam", "MAX", "NIMGO", Extra, Phoenix2), ..On("1950", "SLAM", "NIMGO", Prime, Phoenix2), ..On("Get Up", "MAX", "NIMGO", Phoenix2), ..On("Paradoxx", "SLAM & Nato", "ANDAMIRO", Fiesta)]);

        var found = await Elsewhere(Phoenix2);

        var (max, nato, nimgo) = (found.SongArtists.Single(who => who.Name == "MAX"), found.SongArtists.Single(who => who.Name == "Nato"), Assert.Single(found.StepArtists));
        Assert.Equal(("/Artists/max", 5, true, "SLAM", "SLAM & Nato", "Slam, Hypnosis, Paradoxx"), (max.Address, max.Made, max.IsOnTheMix, string.Join(", ", max.KnownAs), string.Join(", ", max.AlsoIn), Names(max)));
        Assert.Equal(("/Songs/paradoxx", 1, false, 0, 0, "Paradoxx"), (nato.Address, nato.Made, nato.IsOnTheMix, nato.KnownAs.Count, nato.AlsoIn.Count, Names(nato)));
        Assert.Equal(("NIMGO", "/StepArtists/nimgo", 4, true), (nimgo.Name.ToString(), nimgo.Address, nimgo.Made, nimgo.IsOnTheMix));
    }

    private static string Names(PersonToFind person)
    {
        return string.Join(", ", person.Songs.Select(song => song.Name));
    }

    private static Chart[] On(string song, string by, string? steps, params MixEnum[] mixes)
    {
        var id = Guid.NewGuid();
        return mixes.Select(mix => AChart(song, 12, mix, c => steps == null ? c.WithId(id).WithArtist(by) : c.WithId(id).WithArtist(by).WithStepArtist(steps))).ToArray();
    }

    private Task<Elsewhere> Elsewhere(MixEnum mix)
    {
        return new GetElsewhereHandler(Songs()).Handle(new GetElsewhereQuery(mix), CancellationToken.None);
    }
}
