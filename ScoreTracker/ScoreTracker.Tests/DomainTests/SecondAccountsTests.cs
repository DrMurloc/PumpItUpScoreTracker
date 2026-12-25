using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SecondAccountsTests
{
    private static readonly DateTimeOffset Evening = new(2026, 10, 3, 19, 0, 0, TimeSpan.Zero);
    private static readonly Guid Old = Guid.NewGuid();
    private static readonly Guid New = Guid.NewGuid();
    private static readonly Chart Chart = new ChartBuilder().Build();

    private static RecapPlay APlay(int minute, int? score = 950_000, int? perfects = 900, bool hasADate = true)
    {
        return new RecapPlay(Chart, Evening.AddMinutes(minute), hasADate, score, null, score == null, score == null,
            false, false, perfects == null ? null : new JudgementCounts(perfects.Value, 40, 5, 2, 3));
    }

    private static IReadOnlyDictionary<Guid, Guid> Among(IEnumerable<RecapPlay> old, IEnumerable<RecapPlay> renewed,
        MixEnum mix = MixEnum.Phoenix2)
    {
        return SecondAccounts.Among(new Dictionary<Guid, PlayerScores> { [Old] = On(mix, old), [New] = On(mix, renewed) });
    }

    private static PlayerScores On(MixEnum mix, IEnumerable<RecapPlay> plays)
    {
        return new PlayerScores(new Dictionary<MixEnum, PlayerOnMix>
        {
            [mix] = new(mix, plays, new Dictionary<Guid, PassedChart>())
        }, Array.Empty<KeptRecord>(), new Dictionary<Guid, int?>(), true);
    }

    private static IEnumerable<RecapPlay> Plays(int count)
    {
        return Enumerable.Range(0, count).Select(i => APlay(3 * i));
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void TheOneWithFewerPlaysIsTheSecondAccount()
    {
        Assert.Equal(new KeyValuePair<Guid, Guid>(New, Old), Assert.Single(Among(Plays(14), Plays(10))));
        Assert.Equal(new KeyValuePair<Guid, Guid>(Old, New), Assert.Single(Among(Plays(10), Plays(14))));
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void OfThreeAccountsOnOneCardTheOneWithTheMostPlaysIsThePlayers()
    {
        var oldest = Guid.NewGuid();

        var second = SecondAccounts.Among(new Dictionary<Guid, PlayerScores>
        {
            [oldest] = On(MixEnum.Phoenix2, Plays(10)), [Old] = On(MixEnum.Phoenix2, Plays(12)),
            [New] = On(MixEnum.Phoenix2, Plays(14))
        });

        Assert.Equal(new Dictionary<Guid, Guid> { [oldest] = New, [Old] = New }, second);
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void NineSharedPlaysAreNotEnough()
    {
        Assert.Empty(Among(Plays(14), Plays(9)));
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void TheSameChartAndMomentWithAnotherScoreOrOtherPerfectsIsSomebodyElse()
    {
        Assert.Empty(Among(Plays(14), Enumerable.Range(0, 10).Select(i => APlay(3 * i, score: 940_000))));
        Assert.Empty(Among(Plays(14), Enumerable.Range(0, 10).Select(i => APlay(3 * i, perfects: 899))));
    }

    private static Guid? FirstAccountOfTheNewOne(IEnumerable<RecapPlay> old, IEnumerable<RecapPlay> renewed)
    {
        return SecondAccounts.FirstAccountOf(New, On(MixEnum.Phoenix2, renewed),
            new FinishedTogether(old.Select(play => (Old, play))));
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void SomebodyNewIsReadAsTheOneTheyShareTenPlaysWithByTheSameRules()
    {
        Assert.Equal(Old, FirstAccountOfTheNewOne(Plays(14), Plays(10)));
        Assert.Equal(Old, FirstAccountOfTheNewOne(Plays(14), Enumerable.Range(0, 10).Select(i => APlay(3 * i, perfects: null))));
        Assert.Null(FirstAccountOfTheNewOne(Plays(14), Plays(9)));
        Assert.Null(FirstAccountOfTheNewOne(Plays(14), Enumerable.Range(0, 10).Select(i => APlay(3 * i, score: 940_000))));
        Assert.Null(FirstAccountOfTheNewOne(Plays(14), Enumerable.Range(0, 10).Select(i => APlay(3 * i, perfects: 899))));

        var perfectGames = Enumerable.Range(0, 40).Select(i => APlay(3 * i, 1_000_000)).ToArray();
        Assert.Null(FirstAccountOfTheNewOne(perfectGames, perfectGames));
    }

    [Theory]
    [Trait("Verifies", "DECK-010")]
    [InlineData(1_000_000, false)]
    [InlineData(999_999, true)]
    public void TwoFriendsWithTheSamePerfectGamesAreTwoPeople(int score, bool areOnePerson)
    {
        var evening = Enumerable.Range(0, 40).Select(i => APlay(3 * i, score)).ToArray();

        Assert.Equal(areOnePerson, Among(evening.Append(APlay(900)), evening).Any());
    }

    [Theory]
    [Trait("Verifies", "DECK-010")]
    [InlineData(950_000, true)]
    [InlineData(940_000, false)]
    [InlineData(null, false)]
    public void WhereOneCopyHasNoJudgmentsTheSameScoreIsEnough(int? score, bool areOnePerson)
    {
        var judged = Enumerable.Range(0, 14).Select(i => APlay(3 * i, score == null ? null : 950_000));
        var unjudged = Enumerable.Range(0, 10).Select(i => APlay(3 * i, score, perfects: null)).ToArray();

        Assert.Equal(areOnePerson, Among(judged, unjudged).Any());
        Assert.Equal(areOnePerson, Among(unjudged, judged).Any());
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void StageBreaksAreComparedToo()
    {
        var stageBreaks = Enumerable.Range(0, 10).Select(i => APlay(3 * i, score: null)).ToArray();
        var others = Enumerable.Range(0, 10).Select(i => APlay(3 * i, score: null, perfects: 700));

        Assert.Single(Among(stageBreaks.Append(APlay(60)), stageBreaks));
        Assert.Empty(Among(stageBreaks.Append(APlay(60)), others));
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void PlaysWithoutADateAndPlaysOnAnotherMixSayNothing()
    {
        var undated = Enumerable.Range(0, 14).Select(i => APlay(3 * i, hasADate: false)).ToArray();

        Assert.Empty(Among(undated, undated));
        Assert.Empty(Among(Plays(14), Plays(14), MixEnum.Phoenix));
    }
}
