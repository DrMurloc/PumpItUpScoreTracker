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
            false, false, perfects == null ? null : new JudgementCounts(perfects.Value, 40, 5, 2, 3)) { IsFromAnImport = true };
    }

    private static IReadOnlyDictionary<Guid, Guid> Among(IEnumerable<RecapPlay> old, IEnumerable<RecapPlay> renewed,
        MixEnum mix = MixEnum.Phoenix2)
    {
        return Among(new RecapPlayerBuilder().WithId(Old).Played(old, mix), new RecapPlayerBuilder().WithId(New).Played(renewed, mix));
    }

    private static IReadOnlyDictionary<Guid, Guid> Among(params RecapPlayer[] accounts)
    {
        var crowd = new EverybodyBuilder().WithCharts(Chart).With(accounts).Build().Crowd;
        return SecondAccounts.Among(crowd.People, crowd.Charts.All);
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

        var second = Among(new RecapPlayerBuilder().WithId(oldest).Played(Plays(10)), new RecapPlayerBuilder().WithId(Old).Played(Plays(12)),
            new RecapPlayerBuilder().WithId(New).Played(Plays(14)));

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
    public void OnlyPlaysFromOfficialImportsSayWhoIsOnePerson()
    {
        var sent = Plays(14).Select(play => play with { IsFromAnImport = false }).ToArray();

        Assert.Empty(Among(sent, Plays(10)));
        Assert.Empty(Among(Plays(10), sent));
        Assert.Empty(Among(sent, sent));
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
