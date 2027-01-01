using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class WhatChangedOnAMixTests : MixTestBase
{
    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Phoenix2, null, Phoenix)]
    [InlineData(Phoenix2, XX, XX)]
    [InlineData(XX, Phoenix2, Phoenix2)]
    [InlineData(Rise, null, Phoenix)]
    [InlineData(Infinity, null, Fiesta2)]
    [InlineData(FirstDanceFloor, null, SecondUltimateRemix)]
    [InlineData(Phoenix2, Phoenix2, Phoenix)]
    [InlineData(Phoenix2, Pro, Phoenix)]
    public async Task AMixIsComparedWithTheOneBeforeItOnTheMainLineUnlessAnotherOneWithSongsIsPicked(MixEnum mix, MixEnum? picked, MixEnum comparedWith)
    {
        A("Slam", ChartType.Single, Enum.GetValues<MixEnum>().Where(each => each is not (Pro or Pro2)).OrderBy(each => each.DisplayOrder()).Select(each => (each, 5)).ToArray());

        var page = await Page(mix, picked);

        Assert.Equal((comparedWith, mix), (page.Changed!.From, page.Changed.To));
        Assert.Equal(30, page.Others.Count);
        Assert.DoesNotContain(mix, page.Others);
        Assert.Equal(mix == Phoenix2 ? Rise : Phoenix2, page.Others[0]);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-005")]
    public async Task EveryChartIsCountedOnceUnderWhatsTrueOfIt()
    {
        A("Pandora", ChartType.Single, (Fiesta2, 2), (Phoenix, 2));
        A("1948", ChartType.Single, (Phoenix, 20));
        A("1948", ChartType.Double, (Phoenix, 29), (Phoenix2, 29));
        A("All I Want For X-mas", ChartType.Single, (XX, 9), (Phoenix, 9));
        A("All I Want For X-mas", ChartType.Single, (Phoenix, 15));
        A("D Gang", ChartType.Single, (XX, 11), (Phoenix, 12));
        A("About The Universe", ChartType.Single, (XX, 21), (Phoenix, 20));
        A("Trashy Innocence", ChartType.Double, (XX, 24));
        A("Same As Ever", ChartType.Double, (XX, 5), (Phoenix, 5));
        A("From Infinity", ChartType.Single, (Infinity, 7), (Phoenix, 7));
        A("A Ghost", ChartType.Single, new AMixWithIt(Phoenix, 7) { IsGhost = true });
        A("Ghost Before", ChartType.Single, new AMixWithIt(XX, 7) { IsGhost = true }, new AMixWithIt(Phoenix, 7));

        Assert.Equal(new Dictionary<MixChange, int>
        {
            [MixChange.Uprated] = 1, [MixChange.Downrated] = 1, [MixChange.NewSongs] = 3, [MixChange.NewCharts] = 1, [MixChange.Back] = 1, [MixChange.Left] = 1
        }, (await Page(Phoenix)).Changed!.Counts);
        Assert.Equal(["D Gang S12 from S11"], (await Changed(MixChange.Uprated)).Charts.Select(Said));
        Assert.Equal(["About The Universe S20 from S21"], (await Changed(MixChange.Downrated)).Charts.Select(Said));
        Assert.Equal(["1948 S20 D29", "From Infinity S7", "Ghost Before S7"], (await Changed(MixChange.NewSongs)).Songs.Select(Said));
        Assert.Equal(["All I Want For X-mas S15"], (await Changed(MixChange.NewCharts)).Charts.Select(Said));
        Assert.Equal(["Pandora S2"], (await Changed(MixChange.Back)).Songs.Select(Said));
        Assert.Equal(["Trashy Innocence D24"], (await Changed(MixChange.Left)).Songs.Select(Said));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-005")]
    public async Task ASongWhoseOtherChartWasOnAnOlderMixBringsNewChartsAndIsNoNewSong()
    {
        A("Winter", ChartType.Single, (Zero, 4));
        A("Winter", ChartType.Double, (Phoenix, 9));

        var changed = (await Page(Phoenix)).Changed!;

        Assert.Equal((0, 1), (changed.Counts[MixChange.NewSongs], changed.Counts[MixChange.NewCharts]));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-005")]
    public async Task ASongThatCameOutBesideTheMainLineIsNewAndThePageKnowsHowManyCameOverFromWhere()
    {
        A("Here First", ChartType.Single, (Phoenix2, 9));
        A("From Rise", ChartType.Single, (Rise, 9), (Phoenix2, 9));
        A("From Infinity", ChartType.Single, (Infinity, 9), (Phoenix2, 9));
        A("Stayed", ChartType.Single, (Phoenix, 9), (Phoenix2, 9));

        var changed = (await Page(Phoenix2, show: MixChange.NewSongs)).Changed!;

        Assert.Equal(["From Infinity S9", "From Rise S9", "Here First S9"], changed.Songs.Select(Said));
        Assert.Equal(new SongsFromElsewhere(2, null), changed.CameOver);
        Assert.Equal(new SongsFromElsewhere(1, Infinity), (await Page(Phoenix2, Rise, MixChange.NewSongs)).Changed!.CameOver);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-006")]
    public async Task BetweenTheTwoScalesNothingIsUpratedOrDownratedEitherWayRound()
    {
        A("Bee", ChartType.Single, new AMixWithIt(Prex3, 9) { Slot = LegacySlot.Crazy }, new AMixWithIt(Exceed, 15));
        A("Extravaganza", ChartType.Double, (Prex3, 8), (Exceed, 7));

        foreach (var (mix, from) in new[] { (Exceed, Prex3), (Prex3, Exceed) })
        {
            var changed = (await Page(mix, from, MixChange.Uprated)).Changed!;

            Assert.False(changed.AreOnOneScale);
            Assert.Equal([MixChange.NewSongs, MixChange.NewCharts, MixChange.Back, MixChange.Left], changed.Counts.Keys);
            Assert.Null(changed.Shown);
        }
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-006")]
    public async Task ACoOpHasNoLevelToGoUp()
    {
        A("Slam", ChartType.CoOp, (Prime2, 2), (XX, 3));

        Assert.Equal(0, (await Page(XX)).Changed!.Counts[MixChange.Uprated]);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-005")]
    [Trait("Verifies", "MIXPAGE-006")]
    public async Task ARestepIsCountedBesideTheOthersTheLargestFirstAndOnlyWhereNotesAreKnown()
    {
        AChartWithNotes("BEMERA", 1757, 1858, levelNow: 25);
        AChartWithNotes("Conflict", 900, 900);
        AChartWithNotes("Iolite Sky", 1012, 1000);
        AChartWithNotes("Nobody Counted", 900, null);
        AChartWithNotes("No Notes", 0, 700);

        var changed = (await Page(Phoenix2, show: MixChange.Restepped)).Changed!;

        Assert.Equal(["BEMERA S25 from S24", "Iolite Sky S24 from S24"], changed.Charts.Select(Said));
        Assert.Equal((1, 2, 2), (changed.Counts[MixChange.Uprated], changed.Counts[MixChange.Restepped], changed.NotesNobodyKnows));

        A("An Old One", ChartType.Single, (Prime2, 4), (XX, 4));
        Assert.DoesNotContain(MixChange.Restepped, (await Page(XX)).Changed!.Counts.Keys);

        void AChartWithNotes(string song, int? before, int? now, int levelNow = 24)
        {
            A(song, ChartType.Single, new AMixWithIt(Phoenix, 24) { Notes = before }, new AMixWithIt(Phoenix2, levelNow) { Notes = now });
        }
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(null, MixChange.Downrated)]
    [InlineData(MixChange.Left, MixChange.Left)]
    [InlineData(MixChange.Uprated, MixChange.Downrated)]
    [InlineData(MixChange.Restepped, MixChange.Downrated)]
    public async Task TheFirstKindWithSomethingInItIsShownUnlessOneThatHasSomethingIsAsked(MixChange? asked, MixChange shown)
    {
        A("About The Universe", ChartType.Single, (Phoenix, 21), (Phoenix2, 20));
        A("Nxde", ChartType.Single, (Phoenix, 9));

        Assert.Equal(shown, (await Page(Phoenix2, show: asked)).Changed!.Shown);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-007")]
    public async Task WholeSongsStandBeforeSingleChartsOfSongsThatStayed()
    {
        A("Nxde", ChartType.Single, (Phoenix, 9));
        A("Nxde", ChartType.Double, (Phoenix, 12));
        A("Stayed", ChartType.Single, (Phoenix, 9), (Phoenix2, 9));
        A("Stayed", ChartType.Double, (Phoenix, 15));
        A("Storm", ChartType.Single, (Fiesta, 3), (Phoenix2, 2));
        A("Extra", ChartType.Single, (Phoenix, 9), (Phoenix2, 9));
        A("Extra", ChartType.Double, (Fiesta, 9), (Phoenix2, 9));

        var (left, back) = ((await Page(Phoenix2, show: MixChange.Left)).Changed!, (await Page(Phoenix2, show: MixChange.Back)).Changed!);

        Assert.Equal((["Nxde S9 D12"], ["Stayed D15"]), (left.Songs.Select(Said).ToArray(), left.Charts.Select(Said).ToArray()), Same);
        Assert.Equal((["Storm S2"], ["Extra D9"]), (back.Songs.Select(Said).ToArray(), back.Charts.Select(Said).ToArray()), Same);
        Assert.All(left.Songs.SelectMany(song => song.Charts).Concat(left.Charts.Select(chart => chart.Chart)), chart => Assert.Equal(Phoenix, chart.Mix));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-007")]
    [InlineData(Phoenix2, Phoenix, MixChange.Uprated, "change = 'Uprated'")]
    [InlineData(Phoenix2, Phoenix, MixChange.Downrated, "change = 'Downrated' and onMix = 'Phoenix'")]
    [InlineData(Phoenix2, Phoenix, MixChange.NewSongs, "onMix <> 'Phoenix'")]
    [InlineData(Phoenix2, Phoenix, MixChange.NewCharts, "onMix <> 'Phoenix'")]
    [InlineData(Phoenix2, Phoenix, MixChange.Back, "change = 'Back'")]
    [InlineData(Phoenix2, Phoenix, MixChange.Left, "onMix <> 'Phoenix 2'")]
    [InlineData(Phoenix2, XX, MixChange.Uprated, null)]
    [InlineData(Phoenix2, XX, MixChange.Left, "onMix <> 'Phoenix 2'")]
    public async Task TheFilterBesideAKindFindsTheSameChartsAndWhereNoneDoesThereIsNone(MixEnum mix, MixEnum from, MixChange kind, string? filter)
    {
        A("Up", ChartType.Single, (XX, 10), (Phoenix, 11), (Phoenix2, 12));
        A("Down", ChartType.Single, (XX, 10), (Phoenix, 10), (Phoenix2, 9));
        A("Up And Down", ChartType.Single, (XX, 10), (Phoenix, 13), (Phoenix2, 12));
        A("Back Lower", ChartType.Double, (XX, 10), (Phoenix2, 9));
        A("New Song", ChartType.Single, (Phoenix2, 9));
        A("Up", ChartType.Double, (Phoenix2, 9));
        A("Gone", ChartType.Single, (XX, 9), (Phoenix, 9));
        A("Gone Later", ChartType.Single, (Phoenix, 9));

        var changed = (await Page(mix, from, kind)).Changed!;

        Assert.Equal(kind, changed.Shown);
        Assert.Equal(filter, changed.InTheChartList?.Filter);
        if (changed.InTheChartList is not { } listed) return;
        var found = await Ask(listed.Filter, mix: listed.On);
        Assert.Equal(listed.Charts, found.Charts.Count);
        if (kind is not (MixChange.NewSongs or MixChange.NewCharts))
            Assert.Equal(changed.Songs.SelectMany(song => song.Charts).Concat(changed.Charts.Select(chart => chart.Chart)).Select(chart => chart.Id).Order(), found.Charts.Select(chart => chart.Id).Order());
    }

    private async Task<WhatChanged> Changed(MixChange kind)
    {
        return (await Page(Phoenix, show: kind)).Changed!;
    }

    private static bool Same((string[] Songs, string[] Charts) one, (string[] Songs, string[] Charts) other)
    {
        return one.Songs.SequenceEqual(other.Songs) && one.Charts.SequenceEqual(other.Charts);
    }
}
