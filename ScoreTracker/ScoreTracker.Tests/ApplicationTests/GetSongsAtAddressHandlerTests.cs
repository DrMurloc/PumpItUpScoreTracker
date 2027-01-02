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
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetSongsAtAddressHandlerTests : FilterHandlerTestBase
{
    private static readonly MixEnum[] FromZeroToPhoenix2 = [Zero, Nx, Nx2, NxAbsolute, Fiesta, FiestaEx, Fiesta2, Prime, Prime2, XX, Phoenix, Phoenix2];

    private readonly List<Chart> _charts = [];
    private readonly List<VersionStamp> _versions = [.. FromZeroToPhoenix2.Append(Premiere3).Append(Prex3).Append(Exceed).Append(Exceed2).Append(Infinity).Select((mix, at) => new VersionStamp(mix, "1.00.0", new DateOnly(YearOf(mix), 1, 1), 10))];

    [Fact]
    [Trait("Verifies", "SONGPAGE-004")]
    public async Task ASongHasEveryChartItEverHadEachOnTheMixInViewOrElseTheNewestThatHadItWithYourBests()
    {
        var single = A("Good Night", ChartType.Single, (XX, 19), (Phoenix, 20), (Phoenix2, 21));
        var performance = A("Good Night", ChartType.DoublePerformance, (Prime2, 3), (XX, 3));
        A("Another", ChartType.Single, (Phoenix2, 5));
        SeedLetters(XX, (single, Letter(XXLetterGrade.SS)));
        SeedBests(Phoenix2, PlayerOne, new RecordedPhoenixScore(single.Id, 971_204, null, false, Morning));

        var page = await Page("good-night", Phoenix2, PlayerOne);
        var theirs = await Page("good-night", Phoenix2, PlayerTwo);

        Assert.Equal([(single.Id, Phoenix2, 21), (performance.Id, XX, 3)], page.Charts.Select(chart => (chart.Chart.Id, chart.Chart.Mix, (int)chart.Chart.Level)));
        Assert.Equal([(XX, 19), (Phoenix, 20), (Phoenix2, 21)], page.Charts[0].Life.Select(on => (on.Mix, on.Level)));
        Assert.Equal((XXLetterGrade.SS, null, 971_204), (page.Charts[0].Life[0].My!.LegacyGrade, page.Charts[0].Life[1].My, page.Charts[0].Life[2].My!.PhoenixScore));
        Assert.All(theirs.Charts.SelectMany(chart => chart.Life), on => Assert.Null(on.My));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-009")]
    public async Task ForNobodyItAsksForNothingButTheCatalog()
    {
        A("Good Night", ChartType.Single, (XX, 19), (Phoenix2, 21));

        await Page("good-night");

        Assert.Empty(Scores.Invocations);
        Assert.Empty(TierLists.Invocations);
        Assert.Empty(Metrics.Invocations);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-002")]
    public async Task AnAddressTwoShareOffersBothAndEachLeadsToTheOther()
    {
        A(new ASong("Step") { By = "KARA" }, ChartType.Single, (Fiesta2, 5), (Prime, 5));
        A(new ASong("STEP") { By = "SID-Sound" }, ChartType.Single, (Prime2, 7), (Phoenix2, 7));

        var both = await At("step");

        Assert.Null(both.Page);
        Assert.Equal(["SID-Sound", "KARA"], both.SharedBy.Select(song => song.Song.Artist.ToString()));
        Assert.Equal(["/Songs/step-sid-sound"], (await Page("step-kara")).Twins.Select(twin => twin.Song.PagePath()));
        Assert.Equal((null, 0), ((await At("step-nobody")).Page, (await At("step-nobody")).SharedBy.Count));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-003")]
    [InlineData("most-mixes", SongRarityKind.OnMoreMixes, 0)]
    [InlineData("nearly-as-many", SongRarityKind.OnMoreMixes, 1)]
    [InlineData("many-charts", SongRarityKind.MoreCharts, 0)]
    [InlineData("restless", SongRarityKind.ChangedLevelMoreOften, 0)]
    [InlineData("one-of-a-kind", SongRarityKind.OneChartOnOneMix, 0)]
    [InlineData("fastest", SongRarityKind.Faster, 0)]
    [InlineData("slowest", SongRarityKind.Slower, 0)]
    public async Task ItsSentenceIsTheRarestThingThatsTrueOfIt(string song, SongRarityKind kind, int others)
    {
        SeedRareOnes();

        var rarity = (await Page(song)).Rarity!;

        Assert.Equal((kind, others), (rarity.Kind, rarity.Others));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-003")]
    public async Task HowLongItWasAwayIsCountedInYearsOfTheMainLineAndWhereNothingIsRareThereIsNoSentence()
    {
        SeedRareOnes();
        A("Storm", ChartType.Single, (Zero, 2), (Fiesta2, 3), (Infinity, 3), (Phoenix, 2));
        A("Storm", ChartType.Double, (Phoenix, 9));

        var storm = (await Page("storm")).Rarity!;

        Assert.Equal((SongRarityKind.AwayForLonger, 0, 11), (storm.Kind, storm.Others, storm.Years));
        Assert.Null((await Page("usual-3")).Rarity);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-003")]
    public async Task ItLeadsToItsOtherCutsAndHasTheChannelOfTheMixInViewOrElseOfItsLast()
    {
        A("Slam", ChartType.Single, (XX, 9), (Phoenix, 10));
        A(new ASong("Slam (FULL SONG)") { Type = SongType.FullSong }, ChartType.Single, (Infinity, 17));
        A(new ASong("Slam - SHORT CUT -") { Type = SongType.ShortCut }, ChartType.Single, (Prime2, 7));
        A("Slammer", ChartType.Single, (Phoenix, 10));
        foreach (var at in Enumerable.Range(0, _charts.Count).Where(at => _charts[at].Mix == Phoenix)) _charts[at] = _charts[at] with { Song = _charts[at].Song with { Channel = Channel.KPop } };

        var page = await Page("slam", Phoenix2);

        Assert.Equal(["Slam - SHORT CUT -", "Slam (FULL SONG)"], page.OtherCuts.Select(cut => cut.Song.Name.ToString()));
        Assert.Equal(["Slam"], (await Page("slam-full-song")).OtherCuts.Where(cut => cut.Song.Type == SongType.Arcade).Select(cut => cut.Song.Name.ToString()));
        Assert.Equal(Channel.KPop, page.Song.Channel);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-006")]
    public async Task UnderItStandWhatItsArtistsMadeAndWhatCameWithTheSameUpdate()
    {
        var update = new VersionStamp(Prime2, "1.04.0", new DateOnly(2017, 5, 1), 40);
        A(new ASong("Good Night") { By = "Dreamcatcher", Update = update }, ChartType.Single, (Prime2, 9), (Phoenix2, 9));
        A(new ASong("Chase Me") { By = "Dreamcatcher" }, ChartType.Single, (Prime2, 9));
        A(new ASong("BOCA") { By = "Dreamcatcher & Somebody" }, ChartType.Single, (XX, 9), (Phoenix, 9), (Phoenix2, 9));
        A(new ASong("Arrived Then Too") { Update = update }, ChartType.Single, (Prime2, 4));
        A(new ASong("An Old One") { Update = update }, ChartType.Single, (Prime, 4), (Prime2, 4));
        A("There From The Start", ChartType.Single, (Prime2, 4));
        A(new ASong("There From The Start") { Update = update }, ChartType.Double, (Prime2, 6));
        A(new ASong("4NT") { By = "PODA" }, ChartType.Single, (Phoenix2, 9));

        var page = await Page("good-night");

        Assert.Equal([("Dreamcatcher", "BOCA, Chase Me")], page.MoreByItsArtists.Select(theirs => (theirs.Artist.ToString(), string.Join(", ", theirs.Songs.Select(song => song.Song.Name)))));
        Assert.Equal((Prime2, update, false), (page.CameWith!.Mix, page.CameWith.Update, page.CameWith.IsTheMixsFirst));
        Assert.Equal(["Arrived Then Too"], page.CameWith.Songs.Select(song => song.Song.Name.ToString()));
        Assert.Empty(Assert.Single((await Page("4nt")).MoreByItsArtists).Songs);
        Assert.True((await Page("4nt")).CameWith!.IsTheMixsFirst);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-006")]
    public async Task ASongCameWithTheFirstOfItsUpdatesThoughNobodyKnowsThatOnesDay()
    {
        var (first, later) = (new VersionStamp(Fiesta, "1.06", null, 20), new VersionStamp(Fiesta, "1.10", new DateOnly(2011, 1, 1), 30));
        A(new ASong("Moonlight") { Update = first }, ChartType.Single, (Fiesta, 4));
        A(new ASong("Moonlight") { Update = later }, ChartType.Double, (Fiesta, 9));

        Assert.Equal(first, (await Page("moonlight")).CameWith!.Update);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-008")]
    public async Task ASongsOnlyChartStandsOnTheMixItWasLastOn()
    {
        A("Wanna - FULL SONG -", ChartType.Single, (Fiesta2, 17), (Infinity, 18));

        var only = Assert.Single((await Page("wanna-full-song")).Charts).Chart;

        Assert.Equal((Infinity, 18), (only.Mix, (int)only.Level));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-005")]
    public async Task WhatHappenedToStorm()
    {
        A("Storm", ChartType.Single, (Zero, 2), (Nx, 2), (Nx2, 2), (NxAbsolute, 2), (Fiesta, 3), (FiestaEx, 3), (Fiesta2, 3), (Phoenix, 2), (Phoenix2, 2));
        A("Always There", ChartType.Single, FromZeroToPhoenix2.Select(mix => (mix, 5)).ToArray());

        Assert.Equal(
        [
            "Zero: ArrivesWith 2", "Nx, Nx2, NxAbsolute: ", "Fiesta: Uprated 3 from 2", "FiestaEx, Fiesta2: ", "Prime, Prime2, XX: not there",
            "Phoenix: Downrated 2 from 3", "Phoenix2: "
        ], await Story("storm"));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-005")]
    public async Task AChartThatWentBeforeItsSongDidIsBackAfterABreakWhenTheSongIs()
    {
        A("My Friend", ChartType.Single, (Zero, 4), (Nx, 4), (Nx2, 4), (Fiesta, 4));
        A("My Friend", ChartType.DoublePerformance, (Nx, 6), (Fiesta, 6));
        A("Always There", ChartType.Single, FromZeroToPhoenix2.Select(mix => (mix, 5)).ToArray());

        Assert.Equal(["Zero: ArrivesWith 4", "Nx: New 6", "Nx2: Gone 6", "NxAbsolute: not there", "Fiesta: BackAfterABreak 6"], await Story("my-friend"));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-005")]
    public async Task AChartComesGoesAndComesBackAndOneFromBesideTheMainLineJoins()
    {
        A("Slam", ChartType.Single, (Fiesta, 9), (Fiesta2, 9), (Infinity, 9), (Prime, 9));
        A("Slam", ChartType.Double, (Fiesta, 15), (FiestaEx, 15), (Infinity, 16), (Prime, 15));
        A("Slam", ChartType.HalfDouble, (Infinity, 12), (Prime, 12));
        A("Slam", ChartType.CoOp, (Fiesta, 2), (Prime, 3));
        A("Slam", ChartType.SinglePerformance, (Infinity, 3));

        Assert.Equal(
        [
            "Fiesta: ArrivesWith 9 15 2", "FiestaEx: Gone 9 2", "Fiesta2: Back 9, Gone 15", "Infinity: New 3 12", "Prime: Joins 12, Back 15 3"
        ], await Story("slam"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    [Trait("Verifies", "SONGPAGE-005")]
    public async Task OnTheOldScaleALevelIsReRatedAndFromThereToExceedItHasANewScale()
    {
        A(new ASong("Bee") { Slots = [LegacySlot.Hard, LegacySlot.Crazy] }, ChartType.Single, (Premiere3, 8), (Prex3, 9), (Exceed, 12), (Exceed2, 13));

        Assert.Equal(["Premiere3: ArrivesWith 8", "Prex3: Rerated 9 from 8", "Exceed: NewScale 12 from 9", "Exceed2: Uprated 13 from 12"], await Story("bee"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    [Trait("Verifies", "SONGPAGE-005")]
    public async Task AChartThatWasntOnExceedHasItsNewScaleOnTheMixItCameBackOnWithTheSameNumberToo()
    {
        A("Long Way", ChartType.Single, (Exceed, 3), (Zero, 3), (Fiesta, 4));
        A("Long Way", ChartType.Double, (Prex3, 7), (Zero, 9), (Fiesta, 8));
        A(new ASong("Long Way") { Slots = [LegacySlot.Crazy] }, ChartType.Single, (Prex3, 12), (Fiesta, 12));
        A("Always There", ChartType.HalfDouble, new[] { Prex3, Exceed, Exceed2 }.Concat(FromZeroToPhoenix2).Select(mix => (mix, 5)).ToArray());

        Assert.Equal(["Prex3: ArrivesWith 12 7", "Exceed: New 3, Gone 12 7", "Exceed2: not there", "Zero: BackAfterABreak 9, NewScale 9 from 7", "Nx, Nx2, NxAbsolute: not there", "Fiesta: BackAfterABreak 12, NewScale 12 from 12, Uprated 4 from 3, Downrated 8 from 9"],
            await Story("long-way"));
    }

    private void SeedRareOnes()
    {
        foreach (var name in Enumerable.Range(1, 24).Select(at => $"Usual {at}"))
        {
            A(name, ChartType.Single, (XX, 9), (Phoenix, 10), (Phoenix2, 10));
            A(name, ChartType.Double, (XX, 9), (Phoenix, 10), (Phoenix2, 10));
        }

        A("Most Mixes", ChartType.Single, FromZeroToPhoenix2.Select(mix => (mix, 5)).ToArray());
        A("Nearly As Many", ChartType.Single, FromZeroToPhoenix2.Skip(1).Select(mix => (mix, 5)).ToArray());
        for (var level = 1; level <= 11; level++) A("Many Charts", ChartType.Single, (Phoenix, level), (Phoenix2, level));
        A("Restless", ChartType.Single, (Prime, 3), (Prime2, 4), (XX, 5), (Phoenix, 6));
        A("Restless", ChartType.Single, (Phoenix, 4), (Phoenix2, 4));
        A("One Of A Kind", ChartType.Single, (Prime, 3));
        A(new ASong("Fastest") { Bpm = 400 }, ChartType.Single, (Phoenix, 9), (Phoenix2, 9));
        A(new ASong("Fastest") { Bpm = 400 }, ChartType.Double, (Phoenix, 9), (Phoenix2, 9));
        A(new ASong("Slowest") { Bpm = 60 }, ChartType.Single, (Phoenix, 9), (Phoenix2, 9));
        A(new ASong("Slowest") { Bpm = 60 }, ChartType.Double, (Phoenix, 9), (Phoenix2, 9));
    }

    private async Task<string[]> Story(string address)
    {
        return (await Page(address)).Story.Select(line => $"{string.Join(", ", line.Mixes)}: {(line.WasThere ? string.Join(", ", line.Events.Select(In)) : "not there")}").ToArray();

        static string In(SongStoryEvent what)
        {
            return $"{what.What} {string.Join(" ", what.Charts.Select(chart => chart.Before == null ? $"{chart.Chart.Level}" : $"{chart.Chart.Level} from {chart.Before.Level}"))}";
        }
    }

    private async Task<SongPage> Page(string address, MixEnum mix = Phoenix2, Guid? reader = null)
    {
        return (await At(address, mix, reader)).Page!;
    }

    private Task<SongsAtAnAddress> At(string address, MixEnum mix = Phoenix2, Guid? reader = null)
    {
        SeedCatalog(Catalogs.Of(_versions, _charts.ToArray()));
        return SongHandler().Handle(new GetSongsAtAddressQuery(address, mix, reader), CancellationToken.None);
    }

    private Chart A(string song, ChartType type, params (MixEnum Mix, int Level)[] on)
    {
        return A(new ASong(song), type, on);
    }

    private Chart A(ASong song, ChartType type, params (MixEnum Mix, int Level)[] on)
    {
        var id = Guid.NewGuid();
        for (var at = 0; at < on.Length; at++)
        {
            var (mix, level) = on[at];
            var chart = new ChartBuilder().WithId(id).WithSongName(song.Name).WithArtist(song.By).WithSongType(song.Type).WithType(type)
                .WithOriginalMix(on[0].Mix).WithMix(mix).WithLevel(level);
            if (song.Bpm is { } bpm) chart.WithBpm(bpm, bpm);
            if (at < song.Slots.Length) chart.WithSlot(song.Slots[at]);
            _charts.Add(chart.Build() with { AddedIn = song.Update?.Mix == mix ? song.Update : _versions.First(version => version.Mix == mix) });
        }

        return _charts[^1];
    }

    private static XXChartAttempt Letter(XXLetterGrade grade)
    {
        return new XXChartAttempt(grade, false, null, Morning);
    }

    private static int YearOf(MixEnum mix)
    {
        return mix switch { Premiere3 => 2003, Prex3 => 2003, Exceed or Exceed2 => 2004, Zero => 2006, Nx => 2006, Nx2 => 2007, NxAbsolute => 2008, Fiesta => 2010, FiestaEx => 2011, Fiesta2 => 2012, Infinity => 2013, Prime => 2014, Prime2 => 2016, XX => 2019, Phoenix => 2023, _ => 2026 };
    }

    private sealed record ASong(string Name)
    {
        public string By { get; init; } = $"The maker of {Name}";

        public SongType Type { get; init; }

        public decimal? Bpm { get; init; }

        public VersionStamp? Update { get; init; }

        public LegacySlot[] Slots { get; init; } = [];
    }
}
