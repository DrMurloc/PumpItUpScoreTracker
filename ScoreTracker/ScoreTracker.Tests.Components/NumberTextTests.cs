using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Leaderboards;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class NumberTextTests : ComponentTestBase
{
    private IStringLocalizer<App> Texts => Services.GetRequiredService<IStringLocalizer<App>>();

    [Theory]
    [InlineData(LeaderboardKind.ArrowsPressed, 245_300, "245,300+")]
    [InlineData(LeaderboardKind.Plays, 1_204, "1,204+")]
    [InlineData(LeaderboardKind.DaysPlayed, 71, "71+")]
    [InlineData(LeaderboardKind.Perfects, 1_020_584, "1,020,584+")]
    [InlineData(LeaderboardKind.Bads, 6_204, "6,204+")]
    [InlineData(LeaderboardKind.Misses, 3_023, "3,023+")]
    [InlineData(LeaderboardKind.RoughGames, 88, "88+")]
    [InlineData(LeaderboardKind.StageBreaks, 211, "211+")]
    [InlineData(LeaderboardKind.MostTries, 41, "41+")]
    [InlineData(LeaderboardKind.TimePlayed, 177_179.9, "49h 12m+")]
    [InlineData(LeaderboardKind.TimePlayed, 3_600, "1h 0m+")]
    [InlineData(LeaderboardKind.TimePlayed, 3_599, "59m+")]
    [InlineData(LeaderboardKind.TimePlayed, 4_446_000, "1,235h 0m+")]
    [InlineData(LeaderboardKind.LongestStreak, 15, "≈ 15")]
    [InlineData(LeaderboardKind.PerfectGames, 3_282, "3,282")]
    [InlineData(LeaderboardKind.ChartsPassed, 544, "544")]
    [InlineData(LeaderboardKind.FullCombos, 201, "201")]
    [InlineData(LeaderboardKind.Pumbility, 17_828.4, "17,828")]
    [InlineData(LeaderboardKind.CoOp, 90.34, "90.3%")]
    [Trait("Verifies", "NUMBERS-012")]
    public void ANumberCarriesItsSign(LeaderboardKind number, double value, string expected)
    {
        Assert.Equal(expected, NumberText.Of(number, value, Texts));
    }

    [Theory]
    [InlineData(6_840_000, "1,900h+")]
    [InlineData(6_843_599, "1,900h+")]
    [InlineData(2_400, "0h+")]
    [Trait("Verifies", "BOARDS-022")]
    public void WholeHoursAreNeverMoreThanWerePlayed(double seconds, string expected)
    {
        Assert.Equal(expected, NumberText.Hours(TimeSpan.FromSeconds(seconds), Texts));
    }

    [Theory]
    [InlineData(604_203.9, "≈ 604,000")]
    [InlineData(130_500, "≈ 131,000")]
    [Trait("Verifies", "NUMBERS-012")]
    public void TheEstimateOfStepsIsRoundedToTheThousand(double estimate, string expected)
    {
        Assert.Equal(expected, NumberText.Steps(estimate));
    }
}
