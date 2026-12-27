using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class AchievementsTests
{
    private static readonly Chart[] Charts = AMadeUpYear.Charts(40, 17);

    [Fact]
    [Trait("Verifies", "Y26FEAT-001")]
    public void EveryAchievementHasARule()
    {
        Assert.Equal(Enum.GetValues<Achievement2026>().ToHashSet(), Achievements.All.Keys.ToHashSet());
        Assert.Equal(43, Achievements.All.Count);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-001")]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Phoenix, false)]
    [InlineData(MixEnum.Rise, false)]
    public void OnlyWhatWasDoneOnPhoenix2EarnsOne(MixEnum mix, bool isAny)
    {
        var plays = new[]
        {
            new RecapPlayBuilder().On(Charts[0]).Failed(), new RecapPlayBuilder().On(Charts[0]).Scoring(1_000_000)
        }.InSessionsOf(9);
        var player = new RecapPlayerBuilder().From("Peru").Played(plays, mix).Passed(Charts[0], 1_000_000, mix);

        Assert.Equal(isAny, AMadeUpYear.AchievementsOf(player).Count > 0);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-001")]
    public void OneNobodyHoldsIsCountedToo()
    {
        IReadOnlyDictionary<Achievement2026, Achieved> Holding(params Achievement2026[] held) =>
            held.ToDictionary(one => one, _ => new Achieved(null, null, null, null));

        var holders = Achievements.HoldersAmong([Holding(Achievement2026.TacoCat), Holding(Achievement2026.TacoCat, Achievement2026.NewShoes)]);

        Assert.Equal(43, holders.Count);
        Assert.Equal((2, 1, 0), (holders[Achievement2026.TacoCat], holders[Achievement2026.NewShoes],
            holders[Achievement2026.Twinsies]));
    }

    private static RecapPlayerBuilder AlwaysSinglesOf(ChartType also = ChartType.Single, bool isPlayedInShortCuts = false)
    {
        var charts = Charts.Concat(AMadeUpYear.Charts(40, 17, also)).Select(chart => isPlayedInShortCuts
            ? chart with { Song = chart.Song with { Type = SongType.ShortCut } }
            : chart).ToArray();
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(80, i => charts[i * 7 % 80])
            .Select(play => play.Failed()).InSessionsOf(1000));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-013")]
    public void OneOfOneIsAPairOfBadgesNobodyElseHoldsTogether()
    {
        var pair = AlwaysSinglesOf(isPlayedInShortCuts: true).Build();
        var held = new[] { Badge2026.WhatsTheOtherPadFor, Badge2026.PlacesToBe };

        Assert.All(held, badge => Assert.True(badge.IsHeldBy(pair)));
        Assert.NotNull(Achievement2026.OneOfOne.DoneBy(pair));
        Assert.NotNull(Achievement2026.OneOfOne.DoneBy(pair, AlwaysSinglesOf(), AlwaysSinglesOf(ChartType.Double, true)));
        Assert.Null(Achievement2026.OneOfOne.DoneBy(pair, AlwaysSinglesOf(isPlayedInShortCuts: true)));
    }
    [Fact]
    [Trait("Verifies", "Y26FEAT-013")]
    public void ABadgeAboutRiseMakesNoPair()
    {
        var player = Charts.Take(5).Aggregate(AlwaysSinglesOf(), (builder, chart) =>
            builder.Passed(chart, 940_000).Passed(chart, 960_000, MixEnum.Rise)).Build();

        Assert.True(Badge2026.WhatsTheOtherPadFor.IsHeldBy(player));
        Assert.True(Badge2026.LookNoFeet.IsHeldBy(player));
        Assert.Null(Achievement2026.OneOfOne.DoneBy(player));
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    public void TheDayToldIsTheUtcDate()
    {
        var player = new RecapPlayerBuilder().Played(new RecapPlay[]
        {
            new RecapPlayBuilder().On(Charts[0]).Scoring(1_000_000)
                .At(new DateTimeOffset(2026, 9, 22, 5, 0, 0, TimeSpan.FromHours(9)))
        });

        Assert.Equal(new DateOnly(2026, 9, 21), Achievement2026.ACoolMillion.DoneBy(player)!.Day);
    }
}
