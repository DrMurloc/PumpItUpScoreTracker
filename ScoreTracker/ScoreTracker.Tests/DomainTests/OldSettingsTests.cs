using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class OldSettingsTests
{
    [Theory]
    [InlineData("S20-S22", "level between S20-S22")]
    [InlineData("S13,S15,D19", "level in (S13, S15, D19)")]
    [InlineData("S20-S22,D21,C2", "level in (S20-S22, D21, CoOp2)")]
    [InlineData("D23", "level = D23")]
    [InlineData("", "level between S15-S18")]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void TheLevelsThatWerePickedAreTheFiltersLevels(string picked, string filter)
    {
        Assert.Equal(filter, OnlyBucketOf(Settings(3, picked)).Filter);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void WeightsAreOddsWhereTheyAreNotAllAlike()
    {
        var finals = Settings(3, "");
        (finals.LevelWeights[23], finals.LevelWeights[24], finals.LevelWeights[25]) = (45, 35, 20);
        finals.SongTypeWeights[SongType.Arcade] = 3;

        var bucket = OnlyBucketOf(finals);

        Assert.Equal((3, "level between S23-S25 and songType = 'Arcade'"), (bucket.Cards, bucket.Filter));
        Assert.Equal([(23, 45), (24, 35), (25, 20)], bucket.Odds!.Select(level => (level.Key.Number, level.Value)));

        finals.LevelWeights[25] = 400;
        Assert.Equal(99, OnlyBucketOf(finals).Odds![new FilterLevel(ChartTypeCategory.Single, 25)]);

        finals.LevelWeights[23] = finals.LevelWeights[24] = finals.LevelWeights[25] = 5;
        Assert.Null(OnlyBucketOf(finals).Odds);
    }

    [Theory]
    [InlineData("Arcade", " and songType = 'Arcade'")]
    [InlineData("Arcade,ShortCut,FullSong", " and songType <> 'Remix'")]
    [InlineData("Arcade,FullSong", " and songType in ('Arcade', 'Full Song')")]
    [InlineData("Arcade,ShortCut,FullSong,Remix", "")]
    [InlineData("", "")]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void SongTypesAreTheOnesThatWereOn(string on, string filter)
    {
        var settings = Settings(3, "S20");
        foreach (var type in settings.SongTypeWeights.Keys.ToArray())
            settings.SongTypeWeights[type] = on.Split(',').Contains(type.ToString()) ? 1 : 0;

        Assert.Equal($"level = S20{filter}", OnlyBucketOf(settings).Filter);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void EveryOtherSettingIsAConditionOfTheFilter()
    {
        var settings = Settings(3, "S20-S21");
        settings.Channels = new HashSet<Channel> { Channel.KPop, Channel.Original };
        settings.Versions = new HashSet<string> { "1.00.0", "1.01.0" };
        settings.Debut = true;
        settings.ClearStatus = false;
        settings.LetterGrades = new HashSet<PhoenixLetterGrade> { PhoenixLetterGrade.SPlus, PhoenixLetterGrade.S };

        Assert.Equal("level between S20-S21 and channel in ('Original', 'K-Pop') and version in ('1.00.0', '1.01.0') " +
                     "and debut = true and passed = false and grade in ('S', 'S+')", OnlyBucketOf(settings).Filter);

        settings.Channels.Remove(Channel.KPop);
        settings.Versions.Remove("1.00.0");
        settings.Debut = false;
        settings.ClearStatus = true;
        settings.LetterGrades.Remove(PhoenixLetterGrade.S);

        Assert.Equal("level between S20-S21 and channel = 'Original' and version = '1.01.0' and debut = false " +
                     "and passed = true and grade = 'S+'", OnlyBucketOf(settings).Filter);
    }

    [Theory]
    [InlineData("S20-S22", "level = S and scoringLevel between 20-22.9")]
    [InlineData("S20,S22,D20,D22", "level in (S, D) and scoringLevel in (20-20.9, 22-22.9)")]
    [InlineData("S20,D22,C2", "((level = S and scoringLevel between 20-20.9) or (level = D and scoringLevel between 22-22.9) " +
                              "or (level = CoOp2 and scoringLevel <> none))")]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void WithUseScoringLevelTheLevelsAreScoringLevels(string picked, string filter)
    {
        var settings = Settings(3, picked);
        settings.UseScoringLevels = true;
        settings.LevelWeights[20] = 7;

        var bucket = OnlyBucketOf(settings);

        Assert.Equal((filter, null), (bucket.Filter, bucket.Odds));
    }

    [Theory]
    [InlineData(RandomSettings.ResultsOrdering.Randomized, DrawOrder.Shuffled)]
    [InlineData(RandomSettings.ResultsOrdering.IncreasingLevel, DrawOrder.EasiestFirst)]
    [InlineData(RandomSettings.ResultsOrdering.DecreasingLevel, DrawOrder.HardestFirst)]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void TheOrderAndRepeatsAreRulesOfThePlan(RandomSettings.ResultsOrdering before, DrawOrder order)
    {
        var settings = Settings(3, "S20");
        settings.Ordering = before;

        var plan = OldSettings.ToPlan(settings);
        Assert.Equal((order, true, false), (plan.Order, plan.OneChartPerSong, plan.ChartsCanComeTwice));

        settings.AllowRepeats = true;
        plan = OldSettings.ToPlan(settings);
        Assert.Equal((order, false, true), (plan.Order, plan.OneChartPerSong, plan.ChartsCanComeTwice));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(400, 30)]
    [Trait("Verifies", "DRAWPLAN-012")]
    public void ANumberNobodyCanDealIsTheNearestThatCan(int before, int cards)
    {
        Assert.Equal(cards, OnlyBucketOf(Settings(before, "S20")).Cards);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-013")]
    public void ChartTypeMinimumsAreBucketsAndWhatIsLeftIsOneMore()
    {
        var settings = Settings(7, "S20-S21,D20-D21");
        settings.LevelWeights[21] = 2;
        settings.ChartTypeMinimums[ChartType.Single] = 3;
        settings.ChartTypeMinimums[ChartType.Double] = 3;

        var buckets = OldSettings.ToPlan(settings).Buckets;

        Assert.Equal([
            (1, 3, "level between S20-S21", true), (2, 3, "level between D20-D21", false),
            (3, 1, "level in (S20-S21, D20-D21)", true)
        ], buckets.Select(bucket => (bucket.Number, bucket.Cards, bucket.Filter, bucket.Odds != null)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-013")]
    public void OneCardFromEachOfSeveralLevelsIsOneEach()
    {
        var settings = Settings(5, "S16-S20");
        foreach (var level in Enumerable.Range(16, 5)) settings.LevelMinimums[level] = 1;

        var bucket = OnlyBucketOf(settings);

        Assert.Equal((5, "level between S16-S20", true), (bucket.Cards, bucket.Filter, bucket.OneEach));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-013")]
    public void AFolderNobodyPickedIsLeftOutAndBucketsThatAskTheSameAreOne()
    {
        var settings = Settings(7, "S16-S18");
        settings.ChartTypeMinimums[ChartType.Single] = 3;
        settings.ChartTypeMinimums[ChartType.Double] = 3;

        var bucket = OnlyBucketOf(settings);

        Assert.Equal((7, "level between S16-S18", false), (bucket.Cards, bucket.Filter, bucket.OneEach));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-013")]
    public void LevelMinimumsTakeTheLevelOnEverySideThatWasPicked()
    {
        var settings = Settings(6, "S19-S20,D20,C2");
        settings.LevelMinimums[20] = 4;
        settings.LevelMinimums[2] = 1;
        settings.LevelMinimums[23] = 1;
        settings.LevelMinimums[19] = 0;

        Assert.Equal([(4, "level in (S20, D20)"), (1, "level = CoOp2"), (1, "level in (S19-S20, D20, CoOp2)")],
            Said(settings).Order().OrderByDescending(bucket => bucket.Cards));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-013")]
    public void NamedLevelsCountWhetherTheyWerePickedOrNot()
    {
        var settings = Settings(3, "S15-S17");
        settings.ChartTypeLevelMinimums["S13"] = 2;
        settings.ChartTypeLevelMinimums["CoOp3"] = 1;

        Assert.Equal([(2, "level = S13"), (1, "level = CoOp3")], Said(settings).OrderByDescending(bucket => bucket.Cards));

        settings = Settings(3, "S23-S26");
        settings.CustomMinimums["S24,S25,S27"] = 2;
        settings.CustomMinimums["D23"] = 14;
        settings.CustomMinimums["nonsense"] = 2;

        Assert.Equal([(14, "level = D23"), (2, "level in (S24-S25, S27)")],
            Said(settings).OrderByDescending(bucket => bucket.Cards));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-013")]
    public void AMinimumOfMillionsIsThirtyCards()
    {
        var settings = Settings(3, "S25,D25");
        settings.LevelMinimums[25] = 6558895;

        Assert.Equal([(30, "level in (S25, D25)")], Said(settings));
    }

    private static IEnumerable<(int Cards, string Filter)> Said(RandomSettings settings)
    {
        return OldSettings.ToPlan(settings).Buckets.Select(bucket => (bucket.Cards, bucket.Filter));
    }

    private static DrawBucket OnlyBucketOf(RandomSettings settings)
    {
        return Assert.Single(OldSettings.ToPlan(settings).Buckets);
    }

    private static RandomSettings Settings(int count, string picked)
    {
        var settings = new RandomSettings { Count = count };
        foreach (var span in picked.Split(',').Where(span => span.Length > 0))
        {
            var ends = span.Split('-').Select(end => int.Parse(end[1..])).ToArray();
            var weights = span[0] == 'S' ? settings.LevelWeights
                : span[0] == 'D' ? settings.DoubleLevelWeights
                : settings.PlayerCountWeights;
            for (var level = ends[0]; level <= ends[^1]; level++) weights[level] = 1;
        }

        return settings;
    }
}
