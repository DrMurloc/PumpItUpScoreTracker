using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetSongArtistHandlerTests : PeopleTestBase
{
    private Chart _paradoxx = null!;

    private void SeedMax()
    {
        A("1950", "SLAM", "NIMGO", (Prime, 18), (Phoenix2, 19));
        _paradoxx = A("Paradoxx", "SLAM & Nato", "EXC & NIMGO", (Prime, 25), (Phoenix2, 26));
        A("Paradoxx", "SLAM & Nato", "ANDAMIRO", ChartType.Double, (Prime, 24));
        A("Accident", "MAX", "EXC", (Fiesta, 20), (Prime, 20));
        A("Shub Niggurath", "Nato", "EXC", (Prime2, 24), (Phoenix2, 24));
        A("4NT", "PODA", "MAX", (Phoenix2, 21));
        A("Another", "Nobody Else", "MAX", (Phoenix2, 5));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-005")]
    public async Task APageSaysWhatTheyMadeOnWhichMixesWithWhomAndWhoSteppedIt()
    {
        SeedMax();

        var page = (await At("max")).Page!;

        Assert.Equal(("MAX", "/Artists/max", "SLAM, SLAM & Nato"), (page.Name.ToString(), page.Address, string.Join(", ", page.AlsoAs)));
        Assert.Equal((3, 4, 1, 2010, 2014, 2, 0), (page.Songs, page.Charts, page.WithOthers, page.From, page.To, page.SongsOnTheMix, page.HaveMadeMore));
        Assert.Equal(["Fiesta: Accident", "Prime: 1950*, Paradoxx*"], page.Came.Select(mix => $"{mix.Mix}: {string.Join(", ", mix.Songs.Select(song => $"{song.Song.Name}{(song.IsOnTheMix ? "*" : "")}"))}"));
        Assert.Equal(["EXC 2 /StepArtists/exc", "NIMGO 2 /StepArtists/nimgo"], page.Steppers.Select(Said));
        Assert.Equal(["Nato 1 /Artists/nato"], page.Others.Select(Said));
        Assert.Equal("MAX 2 /StepArtists/max", Said(page.SameName!));
        Assert.Null(page.AlwaysWith);
        Assert.Equal((1, null), ((await At("nato")).Page!.HaveMadeMore, (await At("nato")).Page!.SameName));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-005")]
    public async Task SomebodyWhoIsOnEveryOneOfThemIsSaid()
    {
        A("THE REVOLUTION", "MAX & DOOM", "CONRAD", (Prime, 20));
        A("Rage of Fire", "MAX & DOOM & CanBlaster", "CONRAD", (Prime2, 20));
        A("1950", "MAX", "NIMGO", (Prime, 18));

        var page = (await At("doom")).Page!;

        Assert.Equal(("MAX", Prime2, 0), (page.AlwaysWith.ToString(), page.LastOn, page.SongsOnTheMix));
        Assert.Equal(["MAX 2 /Artists/max", "CanBlaster 1 "], page.Others.Select(Said));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-003")]
    public async Task APageBeginsAtTwoSongsAndSomebodyWithOneLeadsToIt()
    {
        SeedMax();

        Assert.Equal((null, "/Songs/4nt"), ((await At("poda")).Page, (await At("PODA")).LeadsTo));
        Assert.Equal((null, null), ((await At("nobody")).Page, (await At("nobody")).LeadsTo));
        Assert.Equal((null, null), ((await At("slam-nato")).Page, (await At("slam-nato")).LeadsTo));
        Assert.NotNull((await At("MaX")).Page);
    }

    [Fact]
    [Trait("Verifies", "ARTIST-003")]
    public async Task WhereTwoWouldShareAnAddressTheOneWithFewerHasATwoBehindIt()
    {
        A("One", "YENA!", null, (XX, 5));
        A("Two", "Yena", null, (XX, 5));
        A("Three", "Yena", null, (XX, 5));
        A("Four", "Yena", null, (XX, 5));
        A("Five", "YENA!", null, (XX, 5));

        Assert.Equal(("Yena", "YENA!"), ((await At("yena")).Page!.Name.ToString(), (await At("yena-2")).Page!.Name.ToString()));
        Assert.Null((await At("yena-3")).Page);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData("phoenix2", null, null, "Here 2 All 3", "Here", "1950: S19|Paradoxx: S26")]
    [InlineData("phoenix2", null, WayToLook.All, "Here 2 All 3", "All", "Accident: S20|1950: S19|Paradoxx: S26 D24")]
    [InlineData("phoenix2", "level = S26", null, "Fits 1 Here 2 All 3", "Fits", "Paradoxx: S26")]
    [InlineData("phoenix2", "level = S3", null, "Fits 0 Here 2 All 3", "Here", "1950: S19|Paradoxx: S26")]
    [InlineData("phoenix2", "mkae = 5", null, "Fits 0 Here 2 All 3", "Here", "1950: S19|Paradoxx: S26")]
    [InlineData("phoenix2", "level = S26", WayToLook.Here, "Fits 1 Here 2 All 3", "Here", "1950: S19|Paradoxx: S26")]
    [InlineData("phoenix2", null, WayToLook.Fits, "Here 2 All 3", "Here", "1950: S19|Paradoxx: S26")]
    [InlineData("nx", null, null, "Here 0 All 3", "All", "Accident: S20|1950: S19|Paradoxx: S26 D24")]
    [InlineData("prime", null, null, "Here 3 All 3", "Here", "Accident: S20|1950: S18|Paradoxx: S25 D24")]
    [InlineData("all", null, null, "All 3", "All", "Accident: S20|1950: S19|Paradoxx: S26")]
    [InlineData("all", "level = D24", null, "Fits 1 All 3", "Fits", "Paradoxx: D24")]
    public async Task ItOpensOnTheFirstWayThatHasSomethingAndSaysHowManyTheOthersHave(string mixes, string? filter, WayToLook? way, string ways, string now, string songs)
    {
        SeedMax();

        var page = (await At("max", mixes: mixes switch { "phoenix2" => null, "nx" => [Nx], "prime" => [Prime], _ => Enum.GetValues<MixEnum>() }, filter: filter, way: way)).Page!;

        Assert.Equal((ways, now), (string.Join(' ', page.Ways.Select(each => $"{each.Way} {each.Count}")), $"{page.Way}"));
        Assert.Equal(songs, string.Join('|', page.Shown.Select(song => $"{song.Song.Name}: {string.Join(' ', song.Charts.Select(chart => chart.DifficultyString))}")));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-007")]
    [Trait("Verifies", "ARTIST-009")]
    public async Task APlayerReadsHowManyOfTheChartsOnTheMixTheyPassedAndNobodyElseAsksForAnything()
    {
        SeedMax();
        SeedBests(Phoenix2, PlayerOne, new RecordedPhoenixScore(_paradoxx.Id, 950_000, null, false, Morning));
        Scores.Invocations.Clear();

        var nobodys = (await At("max")).Page!;
        var asked = Scores.Invocations.Count;
        var theirs = (await At("max", reader: PlayerOne)).Page!;

        Assert.Equal((2, null, null, 0), (nobodys.ChartsOnTheMix, nobodys.PassedOnTheMix, nobodys.Theirs, asked));
        Assert.Equal((2, 1), (theirs.ChartsOnTheMix, theirs.PassedOnTheMix));
        Assert.Equal([_paradoxx.Id], theirs.Theirs!.Passed);
        Assert.Equal(0, TimesEveryMixWasLaidOut);
    }

    [Fact]
    [Trait("Verifies", "ARTIST-008")]
    [Trait("Verifies", "DETAILS-025")]
    public async Task ACreditLeadsToEverybodyInItWhoHasAPage()
    {
        SeedMax();

        var song = (await SongHandler().Handle(new GetSongsAtAddressQuery("paradoxx", Phoenix2, null), CancellationToken.None)).Page!;
        var alone = (await SongHandler().Handle(new GetSongsAtAddressQuery("4nt", Phoenix2, null), CancellationToken.None)).Page!;
        var chart = (await new Catalog.Application.GetSongOfAChartHandler(Songs()).Handle(new GetSongOfAChartQuery(_paradoxx.Id), CancellationToken.None))!;
        var onACard = (await At("nato")).Page!.Shown.Single(each => each.Song.Name == "Paradoxx");

        Assert.Equal("[SLAM](/Artists/max) & [Nato](/Artists/nato)", Written(song.Credit));
        Assert.Equal(("PODA", "[MAX](/StepArtists/max)"), (Written(alone.Credit), Written(alone.StepsCredit)));
        Assert.Equal(("[SLAM](/Artists/max) & [Nato](/Artists/nato)", "[EXC](/StepArtists/exc) & [NIMGO](/StepArtists/nimgo)"), (Written(chart.Credit), Written(chart.StepsCredit)));
        Assert.Equal(["MAX 3 /Artists/max", "Nato 2 /Artists/nato"], chart.Artists.Select(Said));
        Assert.Equal([("MAX", "/Artists/max"), ("Nato", "/Artists/nato")], song.MoreByItsArtists.Select(theirs => (theirs.Artist.ToString(), theirs.Address)));
        Assert.Equal("[SLAM](/Artists/max) & [Nato](/Artists/nato)", Written(onACard.Credit));
    }

    private Task<ArtistAtAnAddress<SongArtistPage>> At(string address, IReadOnlyList<MixEnum>? mixes = null, string? filter = null, WayToLook? way = null, Guid? reader = null) =>
        SongArtistHandler().Handle(new GetSongArtistQuery(address, Phoenix2, reader) { Mixes = mixes, Filter = filter, Way = way }, CancellationToken.None);

    private static string Said(PersonInShort person) => $"{person.Name} {person.Made} {person.Address}";

    private static string Written(IEnumerable<CreditPiece> credit) => string.Concat(credit.Select(piece => piece.Address == null ? piece.Words : $"[{piece.Words}]({piece.Address})"));
}
