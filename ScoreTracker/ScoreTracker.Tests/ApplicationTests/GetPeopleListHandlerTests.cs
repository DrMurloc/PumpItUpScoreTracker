using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetPeopleListHandlerTests : PeopleTestBase
{
    private static readonly MixEnum[] EveryMix = Enum.GetValues<MixEnum>();

    private void SeedSomePeople()
    {
        A("Beethoven Virus", "BanYa", "ANDAMIRO", (NxAbsolute, 7), (Phoenix2, 9));
        A("Bee", "BanYa", "EXC", (Prime, 17), (Phoenix2, 18));
        A("Bee", "BanYa", "EXC", ChartType.Double, (Phoenix2, 20));
        A("Old One", "BanYa", "WINDFORCE", (Prex3, 9));
        A("1950", "SLAM", "NIMGO", (Prime, 18), (Phoenix2, 19));
        A("Paradoxx", "SLAM & Nato", "EXC & NIMGO", (Prime, 25), (Phoenix2, 26));
        A("Accident", "MAX", "NIMGO", (Fiesta, 20), (Phoenix2, 20));
        A("4NT", "PODA", null, (Phoenix2, 21));
        A("Solfeggietto", "Unknown", "Unknown", (Phoenix2, 22));
        A("Nobody Knows", "V.A.", null, (Phoenix2, 23));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [InlineData(Listed.SongArtists, "MAX 3, 2010 to 2014|BanYa 2, 2008 to 2014|Fiverwater 1, only Solfeggietto|Nato 1, only Paradoxx|PODA 1, only 4NT")]
    [InlineData(Listed.StepArtists, "EXC 3, 2014 to 2026|NIMGO 3, 2010 to 2014")]
    public async Task EverybodyIsListedOnceWithWhatFitsAndNobodyAndTheMakerOfTheGameAreNot(Listed of, string people)
    {
        SeedSomePeople();

        var page = await List(of);

        Assert.Equal(people, string.Join('|', page.People.Select(Said)));
        Assert.Equal((page.People.Count, page.People.Count, 3), (page.Count, page.EachList[of], page.MostOfOne));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    public async Task ASongByTwoStandsUnderBothAndAPersonShowsTheOldestOfTheirSongsAndTheLevelsOfTheirCharts()
    {
        SeedSomePeople();

        var makers = await List(Listed.SongArtists, filter: "song = 'Paradoxx'");
        var all = await List(Listed.SongArtists, EveryMix);
        var steps = await List(Listed.StepArtists, filter: "song = 'Bee'");

        Assert.Equal(["MAX 1, 2014", "Nato 1, only Paradoxx"], makers.People.Select(Said));
        Assert.Equal(["Old One", "Beethoven Virus", "Bee"], all.People.Single(person => person.Name == "BanYa").Songs.Select(song => song.Name.ToString()));
        Assert.Equal([((ChartType.Single, 18), 1), ((ChartType.Double, 20), 1)], steps.People.Single().Levels.Select(level => (level.Key, level.Value)));
        Assert.Empty(all.People[0].Levels);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [InlineData(Listed.SongArtists, PeopleListSort.Made, "MAX BanYa Fiverwater Nato PODA", "Fiverwater Nato PODA BanYa MAX")]
    [InlineData(Listed.SongArtists, PeopleListSort.Name, "BanYa Fiverwater MAX Nato PODA", "PODA Nato MAX Fiverwater BanYa")]
    [InlineData(Listed.SongArtists, PeopleListSort.First, "Fiverwater PODA Nato MAX BanYa", "BanYa MAX Nato Fiverwater PODA")]
    [InlineData(Listed.StepArtists, PeopleListSort.First, "EXC NIMGO", "NIMGO EXC")]
    public async Task EachSortRunsItsOwnWayFirstAndEqualsGoByName(Listed of, PeopleListSort sort, string first, string turned)
    {
        SeedSomePeople();

        Assert.Equal(first, string.Join(' ', (await List(of, sort: sort)).People.Select(person => person.Name)));
        Assert.Equal(turned, string.Join(' ', (await List(of, sort: sort, isTurnedRound: true)).People.Select(person => person.Name)));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-002")]
    [Trait("Verifies", "ARTIST-001")]
    [InlineData(Listed.SongArtists, "slam", "MAX as SLAM", null)]
    [InlineData(Listed.SongArtists, "max", "MAX", null)]
    [InlineData(Listed.SongArtists, "nato", "Nato", null)]
    [InlineData(Listed.SongArtists, "slam nato", "", null)]
    [InlineData(Listed.SongArtists, "paradoxx", "", null)]
    [InlineData(Listed.SongArtists, "nimgo", "", null)]
    [InlineData(Listed.SongArtists, "unknown", "", null)]
    [InlineData(Listed.SongArtists, "fiverwatr", "Fiverwater", "fiverwater")]
    [InlineData(Listed.StepArtists, "nimgo", "NIMGO", null)]
    [InlineData(Listed.StepArtists, "andamiro", "", null)]
    public async Task SomebodyIsFoundByTheirNameAndByACreditThatsTheirsAlone(Listed of, string text, string people, string? meant)
    {
        SeedSomePeople();

        var page = await List(of, text: text);

        Assert.Equal(people, string.Join(", ", page.People.Select(person => $"{person.Name}{(person.As == null ? "" : $" as {person.As}")}")));
        Assert.Equal((page.People.Count, meant), (page.Count, page.Meant));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-002")]
    [Trait("Verifies", "CHLIST-025")]
    public async Task EveryNumberBesideTheListsCountsThePeopleWhoAreCalledThat()
    {
        SeedSomePeople();
        var paradoxx = A("Paradoxx", "SLAM & Nato", "EXC", (Phoenix2, 24));
        SeedBests(Phoenix2, PlayerOne, new RecordedPhoenixScore(paradoxx.Id, 950_000, null, false, Morning));

        var page = await List(Listed.SongArtists, text: "nato", filter: "level >= S20");
        var onCharts = await ListHandler().Handle(new GetChartListQuery([Phoenix2], null) { Text = "nato" }, CancellationToken.None);
        var numbers = await NumbersHandler().Handle(new GetMixNumbersQuery(EveryMix, PlayerOne) { Of = Listed.SongArtists, Text = "slam" }, CancellationToken.None);
        var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(Phoenix2, null, "level >= S20") { Of = Listed.SongArtists, PlainSearch = "nato" }, CancellationToken.None);

        Assert.Equal((1, 1, 0), (page.Count, page.EachList[Listed.SongArtists], page.EachList[Listed.StepArtists]));
        Assert.Equal((1, 4), (Assert.Single(page.Conditions).CountWithout, page.CountWithoutText));
        Assert.Equal((2, 1, 1), (onCharts.EachList[Listed.Charts], onCharts.EachList[Listed.Songs], onCharts.EachList[Listed.SongArtists]));
        Assert.Equal((1, 1, 0, 1), (numbers.Charts[Phoenix2], numbers.Charts[Prime], numbers.Charts.GetValueOrDefault(NxAbsolute), numbers.Passed![Phoenix2]));
        Assert.Equal(1, options.Count);
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "CHLIST-010")]
    public async Task TheSongsOfSomebodyWhoIsOnlyOnOtherMixesAreFoundByTheirNameAlone()
    {
        SeedSomePeople();
        A("Windforce Song", "Somebody Else", "EXC", (Prex3, 5));

        var songs = await SongListHandler().Handle(new GetSongListQuery(EveryMix, null, Phoenix2) { Text = "windforce", FoundAs = Listed.StepArtists }, CancellationToken.None);

        Assert.Equal(("Old One", 1), (songs.Songs.Single().Song.Name.ToString(), songs.EachList[Listed.StepArtists]));
    }

    private Task<PeopleListPage> List(Listed of, IReadOnlyCollection<MixEnum>? mixes = null, string? text = null, string? filter = null, PeopleListSort sort = default, bool isTurnedRound = false) =>
        PeopleHandler().Handle(new GetPeopleListQuery(of, mixes ?? [Phoenix2], null) { Text = text, Filter = filter, Sort = sort, IsTurnedRound = isTurnedRound }, CancellationToken.None);

    private static string Said(PersonInAList person) =>
        $"{person.Name} {person.Made}, {(person.OnlySong is { } only ? $"only {only.Name}" : person.From == person.To ? $"{person.From}" : $"{person.From} to {person.To}")}";
}
