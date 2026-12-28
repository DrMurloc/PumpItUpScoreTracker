using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SumSoFarTests
{
    private readonly SkylineNights _nights = new();
    private int _day;

    private void Night(int plays = 0, int arrows = 0, double hours = 0, int days = 0, int perfectGames = 0) =>
        _nights.Night(At(8, ++_day), Sums(plays, arrows, arrows, hours, days, perfectGames), _nights.New(ChartType.Single, 15));

    private IReadOnlyList<SumSoFar> UpTo(int session) => SumSoFar.UpTo(_nights.Skyline.Sessions[session], _nights.Skyline);

    private SumSoFar The(SumKind kind, int session) => UpTo(session).Single(sum => sum.Kind == kind);

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    public void EachNumberIsWhatTheSessionsUpToTheOneShownAddUpTo()
    {
        Night(plays: 20, arrows: 12_000, hours: 1.5, days: 1, perfectGames: 1);
        Night(plays: 5, arrows: 3_000, hours: .5, days: 0);
        Night(plays: 300, arrows: 400_000, hours: 40, days: 9);

        Assert.Equal([(SumKind.Arrows, 15_000, 3_000), (SumKind.Perfects, 15_000, 3_000), (SumKind.Time, 7_200, 1_800), (SumKind.Plays, 25, 5), (SumKind.Days, 1, 0), (SumKind.PerfectGames, 1, 0)],
            UpTo(1).Select(sum => (sum.Kind, sum.Total, sum.Added)));
        Assert.Equal([20, 5], The(SumKind.Plays, 1).EachSession);
    }

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    public void ANumberThatIsNothingSoFarIsNotThere()
    {
        Night(plays: 20, hours: 1, days: 1);

        Assert.Equal([SumKind.Time, SumKind.Plays, SumKind.Days], UpTo(0).Select(sum => sum.Kind));
    }

    [Theory]
    [Trait("Verifies", "SESSION-030")]
    [InlineData(1_244_015, 49_649, 1_250_000)]
    [InlineData(1_200_000, 50_000, 1_250_000)]
    [InlineData(1_250_000, 100, null)]
    [InlineData(100_000, 700_000, 750_000)]
    public void ARoundNumberIsSaidByTheSessionThatWentPastIt(int before, int added, int? past)
    {
        Night(arrows: before);
        Night(arrows: added);

        Assert.Equal(past, The(SumKind.Arrows, 1).RoundNumberPassed);
    }

    [Theory]
    [Trait("Verifies", "SESSION-030")]
    [InlineData(SumKind.Time, 36_000)]
    [InlineData(SumKind.Plays, 500)]
    [InlineData(SumKind.Days, 25)]
    [InlineData(SumKind.PerfectGames, 25)]
    public void EachNumberHasRoundOnesOfItsOwnAndAFirstSessionWentPastNone(SumKind kind, long past)
    {
        Night(plays: 499, hours: 9.9, days: 24, perfectGames: 24);
        Night(plays: 1, hours: .1, days: 1, perfectGames: 1);

        Assert.Equal(past, The(kind, 1).RoundNumberPassed);
        Assert.Null(The(kind, 0).RoundNumberPassed);
    }

    [Theory]
    [Trait("Verifies", "SESSION-030")]
    [InlineData(new[] { 10, 20, 30, 40, 50 }, 1)]
    [InlineData(new[] { 10, 60, 30, 40, 50 }, 2)]
    [InlineData(new[] { 70, 60, 30, 40, 50 }, 3)]
    [InlineData(new[] { 70, 60, 80, 40, 50 }, null)]
    [InlineData(new[] { 10, 20, 50, 40, 50 }, null)]
    [InlineData(new[] { 10, 20, 30, 50 }, null)]
    public void OneOfTheThreeLargestSaysSoOnceThereAreFiveToCompare(int[] plays, int? place)
    {
        foreach (var many in plays) Night(plays: many, days: many);

        Assert.Equal(place, The(SumKind.Plays, plays.Length - 1).PlaceAmongSessions);
        Assert.Null(The(SumKind.Days, plays.Length - 1).PlaceAmongSessions);
    }

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    [Trait("Verifies", "SESSION-031")]
    public void PlaysFromBeforeSessionsWereKeptCountInTheSumsAndNotAsASession()
    {
        _nights.BeforeSessions(At(7, 30), _nights.New(ChartType.Single, 15, 7));
        Night(plays: 20);

        var plays = The(SumKind.Plays, 1);

        Assert.Equal((27, 20), (plays.Total, plays.Added));
        Assert.Equal([20], plays.EachSession);
    }
}
