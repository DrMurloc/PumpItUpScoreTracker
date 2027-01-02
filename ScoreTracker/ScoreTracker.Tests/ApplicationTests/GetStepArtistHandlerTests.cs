using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetStepArtistHandlerTests : PeopleTestBase
{
    private static readonly MixEnum[] EveryMix = Enum.GetValues<MixEnum>();

    private Chart _hard = null!;
    private Chart _easy = null!;
    private Chart _gone = null!;
    private Chart _old = null!;

    private void SeedNimgo()
    {
        _hard = A("Paradoxx", "SLAM & Nato", "EXC & NIMGO", ChartType.Double, (Prime, 25), (Phoenix2, 26));
        _easy = A("1950", "SLAM", "NIMGO", (Prime, 18), (Phoenix2, 19));
        _gone = A("Accident", "MAX", "NIMGO", (Phoenix, 20));
        _old = A("Old One", "BanYa", "NIMGO", (Prex3, 9));
        A("Pair", "NIMGO", "NIMGO", ChartType.CoOp, (Phoenix2, 2));
        A("Alone", "PODA", "MANWOL", (Phoenix2, 21));
        A("Nobody's", "PODA", null, (Phoenix2, 21));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    public async Task APageSaysHowManyChartsOnWhichLevelsAndWhichIsTheHardest()
    {
        SeedNimgo();

        var page = (await At("nimgo")).Page!;
        var all = (await At("nimgo", EveryMix)).Page!;

        Assert.Equal(("NIMGO", 5, 5, 1, 2003, 2026, 0), (page.Name.ToString(), page.Charts, page.Songs, page.WithOthers, page.From, page.To, page.HaveMadeMore));
        Assert.Equal(("Paradoxx", 26), (page.Hardest.Song.Name.ToString(), (int)page.Hardest.Level));
        Assert.Equal(("NIMGO", 1, null, "Pair"), (page.SameName!.Name.ToString(), page.SameName.Made, page.SameName.Address, page.OnlySongOfTheName!.Name.ToString()));
        Assert.Equal(["D26 1", "S19 1"], Levels(page));
        Assert.Equal(["D26 1", "S19 1", "S20 1"], Levels(all));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "ARTIST-006")]
    public async Task ThePageTakesTheYearAChartCameItselfAndTheListTheYearOfItsMix()
    {
        foreach (var song in new[] { "First", "Second" }) CameWithAnUpdate(A(song, "Somebody", "LATER", (XX, 9), (Phoenix, 9)), new DateOnly(song == "First" ? 2020 : 2022, 5, 1));
        A("With The Mix", "Somebody", "BOTH", (XX, 9));
        CameWithAnUpdate(A("After It", "Somebody", "BOTH", (XX, 9)), new DateOnly(2021, 5, 1));

        var (later, both) = ((await At("later")).Page!, (await At("both")).Page!);
        var list = await PeopleHandler().Handle(new GetPeopleListQuery(Listed.StepArtists, EveryMix, null), CancellationToken.None);

        Assert.Equal(((2020, 2022), (2019, 2021)), ((later.From, later.To), (both.From, both.To)));
        Assert.All(list.People, person => Assert.Equal((2019, 2019), (person.From, person.To)));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-003")]
    public async Task SomebodyWithOneChartLeadsToItsSongAndAChartNobodyIsCreditedForIsNobodys()
    {
        SeedNimgo();

        Assert.Equal((null, "/Songs/alone"), ((await At("manwol")).Page, (await At("manwol")).LeadsTo));
        Assert.Equal((null, null), ((await At("unknown")).Page, (await At("unknown")).LeadsTo));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData(null, null, null, "Here 3 All 5", "Here")]
    [InlineData("level >= S19", null, null, "Fits 1 Here 3 All 5", "Fits")]
    [InlineData("level >= S19", null, WayToLook.All, "Fits 1 Here 3 All 5", "All")]
    [InlineData("artist = 'MAX'", Phoenix, null, "Fits 1 Here 1 All 5", "Fits")]
    [InlineData(null, XX, null, "Here 0 All 5", "All")]
    public async Task ItOpensOnTheFirstWayThatHasSomething(string? filter, MixEnum? mix, WayToLook? way, string ways, string now)
    {
        SeedNimgo();

        var page = (await At("nimgo", mix is { } looked ? [looked] : null, filter, way)).Page!;

        Assert.Equal((ways, now), (string.Join(' ', page.Ways.Select(each => $"{each.Way} {each.Count}")), $"{page.Way}"));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    public async Task MostPlayedCountsThisPersonsChartsAloneOnTheMixTheyAreReadOnAndOnceADay()
    {
        SeedNimgo();
        HavePlayed(Phoenix2, (_hard, 12), (_easy, 312));
        HavePlayed(Phoenix, (_gone, 88));
        Scores.Setup(s => s.GetLegacyPlayerCounts(Prex3, It.IsAny<CancellationToken>())).ReturnsAsync([new ChartScoreAggregate(_old.Id, 90)]);

        var here = (await At("nimgo")).Page!;
        var all = (await At("nimgo", way: WayToLook.All)).Page!;
        await At("nimgo", [Phoenix2], "level >= S19");
        var theirs = (await At("nimgo", reader: PlayerOne)).Page!;

        Assert.Equal(["1950", "Paradoxx", "Pair"], here.MostPlayed.Select(chart => chart.Chart.Song.Name.ToString()));
        Assert.Equal(["1950 Phoenix2", "Old One Prex3", "Accident Phoenix", "Paradoxx Phoenix2", "Pair Phoenix2"], all.MostPlayed.Select(chart => $"{chart.Chart.Song.Name} {chart.Chart.Mix}"));
        Assert.Equal([Prime, Phoenix2], all.MostPlayed[0].Life.Select(on => on.Mix));
        Assert.Equal(here.MostPlayed.Select(chart => chart.Chart), theirs.MostPlayed.Select(chart => chart.Chart));
        Scores.Verify(s => s.GetChartScoreAggregates(Phoenix2, It.Is<IReadOnlyCollection<Guid>>(charts => charts.Count == 3), It.IsAny<CancellationToken>()), Times.Once);
        Scores.Verify(s => s.GetChartScoreAggregates(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Scores.Verify(s => s.GetChartScoreAggregates(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    [Trait("Verifies", "ARTIST-007")]
    public async Task APlayersOwnBestsAndStatesAreTheirsAndNobodyElseGetsThem()
    {
        SeedNimgo();
        SeedBests(Phoenix2, PlayerOne, new RecordedPhoenixScore(_easy.Id, 971_204, null, false, Morning));

        var theirs = (await At("nimgo", reader: PlayerOne)).Page!;
        var nobodys = (await At("nimgo")).Page!;

        Assert.Equal((3, 1), (theirs.ChartsOnTheMix, theirs.PassedOnTheMix));
        Assert.Equal(971_204, theirs.MostPlayed.Single(chart => chart.Chart.Id == _easy.Id).Life[^1].My!.PhoenixScore);
        Assert.Equal([_easy.Id], theirs.Theirs!.Passed);
        Assert.Equal((null, null), (nobodys.PassedOnTheMix, nobodys.Theirs));
        Assert.All(nobodys.MostPlayed.SelectMany(chart => chart.Life), on => Assert.Null(on.My));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    public async Task WhatTheyAskForStandsBesideEverybodyFromTenChartsWithKnownSkillsOn()
    {
        for (var at = 0; at < 10; at++) HasSkills(A($"Bracket Song {at}", "Somebody", "BRACKETEER", (Phoenix2, 20)), at < 6 ? ["bracket"] : ["run", "twists"]);
        for (var at = 0; at < 20; at++) HasSkills(A($"Run Song {at}", "Somebody", "RUNNER", (Phoenix2, 20)), at < 15 ? ["run"] : ["jump"]);
        for (var at = 0; at < 9; at++) HasSkills(A($"Few {at}", "Somebody", "NEWCOMER", (Phoenix2, 20)), "hands");
        A("No Skills Known", "Somebody", "BRACKETEER", (Phoenix2, 20));

        var page = (await At("bracketeer")).Page!;

        Assert.Equal(["bracket 60 15 more", "run 40 49 less", "jump 0 13 less", "hands 0 23 less"], page.Skills.Select(skill => $"{skill.Badge.Key} {skill.Share * 100:0} {skill.Everybodys * 100:0} {(skill.IsLess ? "less" : "more")}"));
        Assert.Empty((await At("newcomer")).Page!.Skills);
    }

    private Task<ArtistAtAnAddress<StepArtistPage>> At(string address, IReadOnlyList<MixEnum>? mixes = null, string? filter = null, WayToLook? way = null, Guid? reader = null) =>
        StepArtistHandler().Handle(new GetStepArtistQuery(address, Phoenix2, reader) { Mixes = mixes, Filter = filter, Way = way }, CancellationToken.None);

    private static IEnumerable<string> Levels(StepArtistPage page) => page.Levels.Select(level => $"{level.Key.Type.GetShortHand()}{level.Key.Level} {level.Value}").Order();
}
