using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class AfterTheMorningTests
{
    private static readonly Chart[] FiveCharts = Charts(5, 20);

    private static RecapPlayerBuilder OnRise(int score)
    {
        return new RecapPlayerBuilder().Played(FiveCharts.Select(chart => new RecapPlayBuilder().On(chart).At(AMondayEvening).Build()),
            MixEnum.Rise).Passed(FiveCharts, score, MixEnum.Rise);
    }

    [Theory]
    [Trait("Verifies", "DECK-021")]
    [InlineData(null)]
    [InlineData(930_000)]
    [InlineData(990_000)]
    public void ATopScoreOnRiseIsHeldAgainstTheTwoOthersWhateverTheyHadThatMorning(int? thatMorning)
    {
        var player = OnRise(970_000).Build();
        var everybody = new EverybodyBuilder().With(OnRise(950_000), OnRise(960_000));
        if (thatMorning is { } score) everybody.With(OnRise(score).WithId(player.Id));

        var rise = player.DeckAfterTheMorningOf(everybody).Rise!;

        Assert.Equal((5, 2), (rise.TopScores, rise.HardestTopScores[0].Others));
    }
}
