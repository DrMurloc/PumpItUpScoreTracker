using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class MiddleScoreTests
{
    [Fact]
    public void HalfOfThemHaveTheMiddleScoreOrBetter()
    {
        Assert.Equal(new MiddleScore(960_000, 5), MiddleScore.Among([990_000, 900_000, 960_000, 970_000, 950_000]));
        Assert.Equal(new MiddleScore(950_000, 4), MiddleScore.Among([990_000, 900_000, 960_000, 950_000]));
        Assert.Null(MiddleScore.Among([]));
    }
}
