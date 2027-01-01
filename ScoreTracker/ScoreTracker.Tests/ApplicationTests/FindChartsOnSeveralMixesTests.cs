using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class FindChartsOnSeveralMixesTests : FilterHandlerTestBase
{
    private static readonly MixEnum[] EveryMix = Enum.GetValues<MixEnum>();

    private static readonly Chart[] Bee = ALife("Bee", ChartType.Single, (MixEnum.Premiere3, 9, LegacySlot.Crazy),
        (MixEnum.Prex3, 9, LegacySlot.Crazy), (MixEnum.Prime2, 15, null), (MixEnum.XX, 16, null),
        (MixEnum.Phoenix, 17, null), (MixEnum.Phoenix2, 17, null));

    [Theory]
    [InlineData("level = S17", new[] { MixEnum.XX, MixEnum.Phoenix2 }, MixEnum.Phoenix2)]
    [InlineData("level = S16", new[] { MixEnum.XX, MixEnum.Phoenix2 }, null)]
    [InlineData("level = S16", new[] { MixEnum.Prime2, MixEnum.XX }, MixEnum.XX)]
    [InlineData("level = Crazy9", new[] { MixEnum.Premiere3, MixEnum.Prex3 }, MixEnum.Prex3)]
    [InlineData("level = S9", new[] { MixEnum.Premiere3, MixEnum.Prex3 }, null)]
    [InlineData("level = 9", new[] { MixEnum.Premiere3, MixEnum.Prex3 }, null)]
    [InlineData("level = S", new[] { MixEnum.Premiere3, MixEnum.Prex3 }, null)]
    [InlineData("level = S9", new[] { MixEnum.Prex3 }, MixEnum.Prex3)]
    [InlineData("", new[] { MixEnum.Fiesta, MixEnum.Prex3 }, MixEnum.Prex3)]
    [Trait("Verifies", "PQL-027")]
    public async Task AChartIsFoundOnceReadOnTheNewestOfTheMixesThatHasIt(string filter, MixEnum[] mixes, MixEnum? readOn)
    {
        Seed(Bee);

        var found = await Ask(filter, mixes);

        Assert.Equal(readOn == null ? [] : [Bee.Single(chart => chart.Mix == readOn)], found.Charts);
    }

    [Fact]
    [Trait("Verifies", "PQL-027")]
    public async Task OverEveryMixEachChartIsThereOnceAndNoGhost()
    {
        var onRiseToo = ALife("Extravaganza", ChartType.Single, (MixEnum.Phoenix, 19, null), (MixEnum.Rise, 18, null));
        var onRiseAlone = AChart("1948", 28, MixEnum.Rise);
        var goneSincePhoenix = ALife("Ghost Town", ChartType.Single, (MixEnum.Phoenix, 20, null), (MixEnum.Phoenix2, 21, null));
        goneSincePhoenix[1] = goneSincePhoenix[1] with { IsGhost = true };
        var nowhere = AChart("Nowhere", 20, MixEnum.Phoenix2, chart => chart.AsGhost());
        Seed([..Bee, ..onRiseToo, onRiseAlone, ..goneSincePhoenix, nowhere]);

        Assert.Equal([Bee[^1], onRiseToo[0], onRiseAlone, goneSincePhoenix[0]], (await Ask("", EveryMix)).Charts);
        Assert.Equal([onRiseToo[0]], (await Ask("level = S19", [MixEnum.Phoenix, MixEnum.Rise])).Charts);
        Assert.Empty((await Ask("onMix = 'Phoenix 2' and song = 'Ghost Town'", EveryMix)).Charts!);
        Assert.Equal([new FilterLevel(ChartTypeCategory.Single, 17), new FilterLevel(ChartTypeCategory.Single, 19)],
            (await Ask("level in (S17, S19)", EveryMix)).Levels);
        Assert.Equal(FilterMistakeKind.CannotBeUsedYet,
            (await Ask("mix = 'XX'", EveryMix, allowMistakes: true)).Mistake!.Kind);
    }

    [Fact]
    [Trait("Verifies", "PQL-013")]
    [Trait("Verifies", "PQL-027")]
    public async Task EachChartIsAskedAboutTheMixItsReadOn()
    {
        var onNx = AChart("Chimera", 21, MixEnum.Nx, chart => chart.WithAddedIn("Release"));
        var onNx2 = AChart("Bemera", 24, MixEnum.Nx2, chart => chart.WithAddedIn("Release").WithNoteCount(1753));
        var onXx = AChart("Trashy Innocence", 24, MixEnum.XX, chart => chart.WithAddedIn("2.01.0"));
        var here = ALife("Odin", ChartType.Single, (MixEnum.XX, 22, null), (MixEnum.Phoenix2, 23, null));
        here[1] = here[1] with { NoteCount = 1234, AddedIn = new VersionStamp(MixEnum.Phoenix2, "1.01.0", null, 20) };
        SeedCatalog(Catalogs.Of([
            new VersionStamp(MixEnum.Nx, "Release", null, 10), new VersionStamp(MixEnum.Nx2, "Release", null, 10),
            new VersionStamp(MixEnum.XX, "1.01.0", null, 10), new VersionStamp(MixEnum.XX, "2.00.0", null, 20),
            new VersionStamp(MixEnum.XX, "2.01.0", null, 30), new VersionStamp(MixEnum.Phoenix2, "1.00.0", null, 10),
            new VersionStamp(MixEnum.Phoenix2, "1.01.0", null, 20)
        ], [onNx, onNx2, onXx, ..here]));
        SeedTiers(MixEnum.Phoenix2, "Pass Count", (here[1], TierListCategory.Hard));
        SeedTiers(MixEnum.Phoenix, "Pass Count", (onXx, TierListCategory.Hard));

        async Task Finds(string filter, params Chart[] charts) =>
            Assert.Equal(charts, (await Ask(filter, EveryMix)).Charts);

        await Finds("version = 'Release'", onNx, onNx2);
        await Finds("version >= '1.01.0'", onXx, here[1]);
        await Finds("version >= '2.00.0'", onXx);
        await Finds("version between '2.01.0'-'1.01.0'", onXx);
        await Finds("version <> 'Release'", onXx, here[1]);
        await Finds("noteCount = 1234", here[1]);
        await Finds("passDifficulty = 'Hard'", here[1]);
        await Finds("debut = true", onNx, onNx2, onXx);
        await Finds("debutMix = 'XX'", onXx, here[1]);
    }

    [Theory]
    [InlineData("version = '1.01'", new[] { MixEnum.Fiesta }, "version = '1.01'", "Turkey March")]
    [InlineData("version = '1.01'", new[] { MixEnum.Prime }, "version = '1.01.0'", "Hestia")]
    [InlineData("version = '1.01'", new[] { MixEnum.Fiesta, MixEnum.Prime }, "version = '1.01'", "Turkey March, Hestia")]
    [InlineData("version = 1.01", new MixEnum[0], "version = '1.01'", "Turkey March, Hestia")]
    [InlineData("version = '1.01.0'", new MixEnum[0], "version = '1.01.0'", "Hestia")]
    [InlineData("version = '1.05'", new[] { MixEnum.Fiesta, MixEnum.Prime }, "version = '1.05'", "No Rhyme, Venus")]
    [InlineData("version = '1.05'", new[] { MixEnum.Prime, MixEnum.Phoenix2 }, "version = '1.05'", "Venus")]
    [InlineData("version = '1.02'", new MixEnum[0], "version = '1.02'", "Until Defined, Sylaphz")]
    [InlineData("version = '1.02'", new[] { MixEnum.XX, MixEnum.Phoenix2 }, "version = '1.02.0'", "Until Defined, Sylaphz")]
    [InlineData("version in ('1.01', '1.02')", new MixEnum[0], "version in ('1.01', '1.02')", "Turkey March, Hestia, Until Defined, Sylaphz")]
    [InlineData("version <> '1.01'", new[] { MixEnum.Fiesta, MixEnum.Prime }, "version <> '1.01'", "No Rhyme, Venus")]
    [InlineData("version >= '1.05'", new MixEnum[0], "version >= '1.05'", "No Rhyme, Venus")]
    [InlineData("version between '1.01'-'1.05.0'", new MixEnum[0], "version between '1.01'-'1.05.0'", "Hestia, Venus")]
    [Trait("Verifies", "PQL-012")]
    [Trait("Verifies", "PQL-027")]
    public async Task EachMixLooksUpTheNameOfAnUpdateItself(string filter, MixEnum[] mixes, string kept, string songs)
    {
        SeedTheUpdatesOfFiveMixes();

        var found = await Ask(filter, mixes.Length == 0 ? EveryMix : mixes);

        Assert.Equal(kept, found.Filter);
        Assert.Equal(songs, string.Join(", ", found.Charts!.Select(chart => chart.Song.Name)));
    }

    [Theory]
    [InlineData("version = '1.01'")]
    [InlineData("version = '1.05'")]
    [InlineData("version >= '1.02'")]
    [Trait("Verifies", "PQL-012")]
    [Trait("Verifies", "PQL-027")]
    public async Task WhatsKeptOfAnUpdateFindsTheSameWhenTheMixesChangeAndChangeBack(string filter)
    {
        SeedTheUpdatesOfFiveMixes();
        MixEnum[][] choices = [[MixEnum.Fiesta], [MixEnum.Fiesta, MixEnum.Prime], EveryMix];
        var first = new List<FoundCharts>();
        foreach (var mixes in choices) first.Add(await Ask(filter, mixes));

        foreach (var (mixes, before) in choices.Zip(first).Concat(choices.Zip(first).Reverse()))
        {
            var found = await Ask(filter, mixes);
            Assert.Equal(before.Charts, found.Charts);
            filter = found.Filter;
        }

        Assert.Equal(first[0].Filter, filter);
    }

    [Fact]
    [Trait("Verifies", "PQL-013")]
    [Trait("Verifies", "PQL-027")]
    public async Task AGradeIsComparedWithTheLettersOfTheMixItWasGivenOn()
    {
        var (sOnXx, aOnXx) = (AChart("S On XX", 20, MixEnum.XX), AChart("A On XX", 20, MixEnum.XX));
        var (aa, aPlus) = (AChart("AA", 20), AChart("A Plus", 20));
        var better = ALife("SS On XX", ChartType.Single, (MixEnum.XX, 20, null), (MixEnum.Phoenix2, 20, null));
        Seed([sOnXx, aOnXx, aa, aPlus, ..better]);
        SeedLetters(MixEnum.XX, (sOnXx, ALetter(XXLetterGrade.S)), (aOnXx, ALetter(XXLetterGrade.A)),
            (better[0], ALetter(XXLetterGrade.SS)));
        SeedBests(MixEnum.Phoenix2, PlayerOne, AScore(aa, 925_000), AScore(aPlus, 905_000));

        Assert.Equal([sOnXx, aa], (await Ask("grade >= 'AA'", EveryMix, PlayerOne)).Charts);
        Assert.Equal([sOnXx, aOnXx, aa, aPlus], (await Ask("passed = true", EveryMix, PlayerOne)).Charts);
        Assert.Equal([better[1]], (await Ask("played = false", EveryMix, PlayerOne)).Charts);
    }

    [Theory]
    [InlineData("everLevel = S16 and level = S17", true)]
    [InlineData("everLevel = Crazy9", true)]
    [InlineData("everLevel = Crazy", true)]
    [InlineData("everLevel between S15-S16", true)]
    [InlineData("everLevel <> S16", false)]
    [InlineData("everLevel = S16 and everLevel = S15", true)]
    [InlineData("everLevel = S9", false)]
    [InlineData("everLevel < S15", false)]
    [InlineData("onMix = 'XX'", true)]
    [InlineData("onMix = 'The Prex 3'", true)]
    [InlineData("onMix <> 'Prex 3'", false)]
    [InlineData("onMix < 'Exceed' and onMix > 'XX'", true)]
    [InlineData("onMix between 'Exceed'-'Prime'", false)]
    [InlineData("onMix notin ('Prime', 'Fiesta')", true)]
    [InlineData("change = 'Uprated'", false)]
    [InlineData("change = none", true)]
    [Trait("Verifies", "PQL-003")]
    [Trait("Verifies", "PQL-028")]
    public async Task AChartsLifeIsTheSameOnOneMixAsOnSeveral(string filter, bool finds)
    {
        Seed(Bee);

        Assert.Equal(finds ? [Bee[^1]] : [], (await Ask(filter)).Charts);
        Assert.Equal(finds ? [Bee[^1]] : [], (await Ask(filter, [MixEnum.Phoenix2, MixEnum.XX])).Charts);
    }

    [Fact]
    [Trait("Verifies", "PQL-028")]
    public async Task AChartIsComparedWithTheLastMixOfTheMainLineThatHadIt()
    {
        var storm = ALife("Storm", ChartType.Single, (MixEnum.Fiesta2, 3, null), (MixEnum.Phoenix, 2, null),
            (MixEnum.Phoenix2, 2, null));
        var slam = ALife("Slam", ChartType.Single, (MixEnum.Prex2, 9, LegacySlot.Crazy), (MixEnum.Premiere3, 10, LegacySlot.Crazy),
            (MixEnum.Prex3, 8, LegacySlot.Hard), (MixEnum.Exceed, 12, null), (MixEnum.Exceed2, 15, null));
        var vook = ALife("Vook", ChartType.Single, (MixEnum.Fiesta2, 16, null), (MixEnum.Infinity, 20, null),
            (MixEnum.Prime, 16, null), (MixEnum.Prime2, 16, null), (MixEnum.XX, 16, null), (MixEnum.Phoenix, 17, null),
            (MixEnum.Rise, 18, null));
        var coOp = ALife("Radetzky", ChartType.CoOp, (MixEnum.Prime, 3, null), (MixEnum.Prime2, 2, null));
        var fromInfinity = ALife("Dawgs", ChartType.Single, (MixEnum.Infinity, 5, null), (MixEnum.Prime, 6, null));
        Seed([..storm, ..slam, ..vook, ..coOp, ..fromInfinity]);

        async Task Did(MixEnum mix, params (Chart[] Life, string Changes)[] charts)
        {
            foreach (var (life, changes) in charts)
            foreach (var change in new[] { "Uprated", "Downrated", "Back" })
                Assert.Equal(changes.Contains(change), (await Ask($"change = '{change}'", mix: mix)).Charts!
                    .Any(chart => chart.Id == life[0].Id));
        }

        await Did(MixEnum.Fiesta2, (storm, ""));
        await Did(MixEnum.Phoenix, (storm, "Back Downrated"), (vook, "Uprated"));
        await Did(MixEnum.Phoenix2, (storm, ""));
        await Did(MixEnum.Premiere3, (slam, "Uprated"));
        await Did(MixEnum.Prex3, (slam, ""));
        await Did(MixEnum.Exceed, (slam, ""));
        await Did(MixEnum.Exceed2, (slam, "Uprated"));
        await Did(MixEnum.Rise, (vook, "Uprated"));
        await Did(MixEnum.Infinity, (vook, "Uprated"));
        await Did(MixEnum.Prime, (fromInfinity, ""));
        await Did(MixEnum.Prime2, (coOp, ""));
        Assert.Equal([storm[1]], (await Ask("change = 'Back' and change = 'Downrated'", mix: MixEnum.Phoenix)).Charts);
        Assert.Equal([slam[^1], vook[^2]], (await Ask("change = 'Uprated'", EveryMix)).Charts);
    }

    [Fact]
    [Trait("Verifies", "PQL-028")]
    public async Task WhatOneMixHasNotGotIsFoundWhereItStillWas()
    {
        var pickMe = ALife("PICK ME", ChartType.Single, (MixEnum.Prime2, 17, null), (MixEnum.XX, 17, null));
        Seed([..Bee, ..pickMe]);

        Assert.Equal([pickMe[1]], (await Ask("onMix = 'XX' and onMix <> 'Phoenix 2'", EveryMix)).Charts);
    }

    [Theory]
    [InlineData("passedOn = 'XX' and passed = false", true, false)]
    [InlineData("passedOn <> 'XX'", false, true)]
    [InlineData("passedOn in ('Phoenix', 'Phoenix 2')", false, false)]
    [InlineData("passedOn < 'Phoenix'", true, false)]
    [InlineData("passedOn = none", false, true)]
    [InlineData("passedOn <> none", true, false)]
    [InlineData("passed = false", true, true)]
    [Trait("Verifies", "PQL-029")]
    public async Task APassElsewhereCountsAndABrokenBestDoesNot(string filter, bool goodNight, bool fourNt)
    {
        var passedOnXx = ALife("Good Night", ChartType.Single, (MixEnum.XX, 20, null), (MixEnum.Phoenix2, 20, null));
        var passedNowhere = ALife("4NT", ChartType.Single, (MixEnum.XX, 20, null), (MixEnum.Phoenix2, 20, null));
        Seed([..passedOnXx, ..passedNowhere]);
        SeedLetters(MixEnum.XX, (passedOnXx[0], ALetter(XXLetterGrade.B)), (passedNowhere[0], ALetter(XXLetterGrade.A, isBroken: true)));
        SeedBests(MixEnum.Phoenix2, PlayerOne, AScore(passedOnXx[1], 800_000, isBroken: true));
        Chart[] expected = [..goodNight ? [passedOnXx[1]] : Array.Empty<Chart>(), ..fourNt ? [passedNowhere[1]] : Array.Empty<Chart>()];

        Assert.Equal(expected, (await Ask(filter, PlayerOne)).Charts);
        Assert.Equal(expected, (await Ask(filter, [MixEnum.Phoenix2, MixEnum.Nx], PlayerOne)).Charts);
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-011")]
    [Trait("Verifies", "PQL-029")]
    public async Task WhatOnePlayerPassedIsNeverSomebodyElses()
    {
        Seed(Bee);
        SeedLetters(MixEnum.Prime2, (Bee[2], ALetter(XXLetterGrade.S)));

        Assert.Equal([Bee[^1]], (await Ask("passedOn = 'Prime 2'", EveryMix, PlayerOne)).Charts);
        Assert.Empty((await Ask("passedOn = 'Prime 2'", EveryMix, PlayerTwo)).Charts!);
        Assert.Equal([Bee[^1]], (await Ask("passedOn = none", EveryMix, PlayerTwo)).Charts);
        Assert.Empty((await Ask("passedOn = none", EveryMix, PlayerOne)).Charts!);
        var signedOut = await Ask("passedOn = 'Prime 2'", EveryMix);
        Assert.Equal([Bee[^1]], signedOut.Charts);
        Assert.Equal([new LeftOutOfAFilter("passedOn", "passedOn = 'Prime 2'")], signedOut.LeftOut);
        Assert.Equal(1, TimesEveryMixWasLaidOut);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task OnlyAFilterAboutOtherMixesReadsThePlayersBestsOnThem()
    {
        Seed(Bee);

        await Ask("passed = true", PlayerOne, MixEnum.XX);
        Scores.Verify(s => s.GetLegacyBests(new[] { MixEnum.XX }, PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        Scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        await Ask("passed = true and passedOn = none", PlayerOne, MixEnum.XX);
        Scores.Verify(s => s.GetLegacyBests(It.Is<IReadOnlyCollection<MixEnum>>(mixes =>
            mixes.Count == EveryMix.Count(mix => mix.UsesLegacyScoring())), PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        Scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), PlayerOne, It.IsAny<CancellationToken>()),
            Times.Exactly(EveryMix.Count(mix => !mix.UsesLegacyScoring())));
        Assert.Equal(0, TimesEveryMixWasLaidOut);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ANoteCountThatsLearnedShowsWithTheNextFilterAndLaysNothingOutAgain()
    {
        var (odin, rooftop) = (AChart("Odin", 22), AChart("Rooftop", 9, MixEnum.XX));
        var catalog = Catalogs.Of([..Bee, odin, rooftop]);
        SeedCatalog(catalog);
        Assert.Empty((await Ask("noteCount >= 1", EveryMix)).Charts!);

        var learned = odin with { NoteCount = 1234 };
        SeedCatalog(catalog.With(learned));
        Assert.Equal([learned], (await Ask("noteCount = 1234", EveryMix)).Charts);
        Assert.Equal([Bee[^1], rooftop], (await Ask("noteCount = none", EveryMix)).Charts);
        Assert.Equal([learned], (await Ask("level = S22 and song = 'Odin' and debut = true", EveryMix)).Charts);
        Assert.Equal([Bee[3], rooftop], (await Ask("noteCount = none", [MixEnum.XX, MixEnum.Nx])).Charts);
        Assert.Equal(1, TimesEveryMixWasLaidOut);

        SeedCatalog(Catalogs.Of([odin with { Level = 23 }]));
        Assert.Single((await Ask("level = S23", EveryMix)).Charts!);
        Assert.Equal(2, TimesEveryMixWasLaidOut);
    }

    private static Chart[] ALife(string song, ChartType type, params (MixEnum Mix, int Level, LegacySlot? Slot)[] on)
    {
        var chart = new ChartBuilder().WithSongName(song).WithType(type).WithOriginalMix(on[0].Mix).Build();
        return on.Select(each => chart with { Mix = each.Mix, Level = each.Level, Slot = each.Slot }).ToArray();
    }

    private static XXChartAttempt ALetter(XXLetterGrade letter, bool isBroken = false)
    {
        return new XXChartAttempt(letter, isBroken, null, Morning);
    }

    private static RecordedPhoenixScore AScore(Chart chart, int score, bool isBroken = false)
    {
        return new RecordedPhoenixScore(chart.Id, score, null, isBroken, Morning);
    }

    private void SeedTheUpdatesOfFiveMixes()
    {
        (MixEnum Mix, string[] Updates)[] had =
        [
            (MixEnum.Fiesta, ["1.01", "1.02", "1.05"]), (MixEnum.Prime, ["1.01.0", "1.05.0"]),
            (MixEnum.XX, ["1.02.0"]), (MixEnum.Phoenix2, ["1.00.0", "1.02.0"]), (MixEnum.Nx, ["1.05"])
        ];
        SeedCatalog(Catalogs.Of(had.SelectMany(each => each.Updates.Select((name, place) =>
                new VersionStamp(each.Mix, name, null, place))),
            AChart("Turkey March", 12, MixEnum.Fiesta, chart => chart.WithAddedIn("1.01")),
            AChart("No Rhyme", 20, MixEnum.Fiesta, chart => chart.WithAddedIn("1.05")),
            AChart("Hestia", 18, MixEnum.Prime, chart => chart.WithAddedIn("1.01.0")),
            AChart("Venus", 14, MixEnum.Prime, chart => chart.WithAddedIn("1.05.0")),
            AChart("Until Defined", 15, MixEnum.XX, chart => chart.WithAddedIn("1.02.0")),
            AChart("Sylaphz", 14, MixEnum.Phoenix2, chart => chart.WithAddedIn("1.02.0"))));
    }
}
