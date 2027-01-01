using System.Linq;
using ScoreTracker.Catalog.Domain.Patches;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RisePairsTests
{
    [Theory]
    [Trait("Verifies", "PATCH-006")]
    [InlineData("7 13 17", "7 13 17", "7>7 13>13 17>17", "")]
    [InlineData("9 12 17 21", "9 13 17", "9>9 12>13 17>17", "")]
    [InlineData("4 7 11 14", "11 14 17", "11>11 14>14", "")]
    [InlineData("12 13", "13", "13>13", "")]
    [InlineData("17 20", "18 19", "17>18 20>19", "")]
    [InlineData("15", "17", "", "15:17")]
    [InlineData("10 16", "10 14 18", "10>10", "16:14,18")]
    [InlineData("5 20", "", "", "")]
    public void SinglesPairUpInOrderOfLevelAtMostOneLevelApart(string arcade, string rise, string pairs, string open)
    {
        var found = RisePairs.Of(Levels(arcade), Levels(rise));

        Assert.Equal(pairs, string.Join(" ", found.RiseOf.Select(pair => $"{pair.Key}>{pair.Value}")));
        Assert.Equal(open, string.Join(" ", found.Open.Select(each => $"{each.Arcade}:{string.Join(",", each.Rise)}")));
    }

    private static int[] Levels(string levels) => levels.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
}
