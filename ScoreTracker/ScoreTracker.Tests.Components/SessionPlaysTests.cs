using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SessionPlaysTests
{
    private readonly SkylineNights _nights = new();
    private readonly Dictionary<Guid, int> _phoenixBests = [];

    private SessionPlays Plays(int? session = null)
    {
        var skyline = _nights.Skyline;
        var shown = session is { } at ? skyline.Sessions[at] : skyline.Latest!;
        return SessionPlays.Of(skyline, shown, skyline.HighlightsOf(shown).ToArray(), _phoenixBests);
    }

    private IReadOnlyList<SessionPlay> All => Plays().Of(PlayKind.All);

    private void Earned(Chart chart, HighlightFlags flags, HighlightDetail? detail = null) => _nights.Earned(chart, flags, detail);

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void ThePlaysGoFromTheHardestChartDownAndOneChartsPlaysStandTogetherTheNewestFirst()
    {
        var (easy, hard) = (_nights.Chart(ChartType.Single, 15), _nights.Chart(ChartType.Double, 22));
        _nights.Night(At(8, 25), New(easy), new Play(hard.Id, ScoreEventClassification.Break), new Play(hard.Id, ScoreEventClassification.Played, 9), New(hard) with { After = 20 });

        Assert.Equal([(hard, 20), (hard, 9), (hard, 1), (easy, 0)], All.Select(play => (play.Chart, (int)(play.Play.OccurredAt - At(8, 25)).TotalMinutes)));
        Assert.Equal([0, 1, 2, 3], All.Select(play => play.At));
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void EachTabHoldsItsPlaysAndOneWithNothingInItIsNotThere()
    {
        var (old, known) = (_nights.Chart(ChartType.Single, 18), _nights.Chart(ChartType.Single, 17));
        _nights.Night(At(8, 23), New(old), New(known));
        var (fresh, again) = (_nights.Chart(ChartType.Single, 16), _nights.Chart(ChartType.Single, 20));
        _nights.Night(At(8, 25), New(fresh), Better(old), new Play(known.Id, ScoreEventClassification.Played), new Play(again.Id, ScoreEventClassification.Break), new Play(again.Id, ScoreEventClassification.Break));
        Earned(fresh, HighlightFlags.FolderDebut);

        var plays = Plays();

        Assert.Equal([PlayKind.Highlights, PlayKind.All, PlayKind.NewPasses, PlayKind.Upscores, PlayKind.PlayedBefore, PlayKind.Breaks], plays.Kinds);
        Assert.Equal([1, 5, 1, 1, 2, 2], plays.Kinds.Select(kind => plays.Of(kind).Count));
        Assert.Equal([old, known], plays.Of(PlayKind.PlayedBefore).Select(play => play.Chart));
        Assert.Equal([PlayKind.All, PlayKind.NewPasses], Plays(0).Kinds);
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(HighlightFlags.ScoreQuality90, true)]
    [InlineData(HighlightFlags.HardmodeTop50, true)]
    [InlineData(HighlightFlags.TitleProgress, false)]
    [InlineData(HighlightFlags.None, false)]
    public void APlayWithADetailAloneIsNoHighlight(HighlightFlags earned, bool isOne)
    {
        var chart = _nights.Chart(ChartType.Single, 21);
        _nights.Night(At(8, 25), New(chart));
        Earned(chart, earned, new HighlightDetail(PumbilityGain: 4));

        Assert.Equal(isOne, All.Single().IsHighlight);
    }

    [Fact]
    [Trait("Verifies", "SESSION-013")]
    public void AHighlightSitsOnThePlayThatEarnedItAndOnNoOther()
    {
        var chart = _nights.Chart(ChartType.Double, 23);
        _nights.Night(At(8, 25), [.. Enumerable.Repeat(new Play(chart.Id, ScoreEventClassification.Break), 4), New(chart), new Play(chart.Id, ScoreEventClassification.Played)]);
        Earned(chart, HighlightFlags.OfficialBoardPlacement, new HighlightDetail(OfficialPlace: 12));

        var marked = Assert.Single(All, play => play.Detail != null || play.Flags != HighlightFlags.None);
        Assert.Equal(ScoreEventClassification.NewPass, marked.Play.Classification);
    }

    [Fact]
    [Trait("Verifies", "SESSION-013")]
    public void TheNewestHighlightsSitOnTheNewestPlaysAndWhatIsOverOnTheNewest()
    {
        var chart = _nights.Chart(ChartType.Single, 21);
        _nights.Night(At(8, 25), New(chart), Better(chart));
        Earned(chart, HighlightFlags.FolderDebut, new HighlightDetail(AttemptsBeforeClear: 3));
        Earned(chart, HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 40));

        Assert.Equal([HighlightFlags.PumbilityTop50, HighlightFlags.FolderDebut], All.Select(play => play.Flags));
        Assert.Equal([40, null], All.Select(play => play.Detail!.PumbilityRank));

        Earned(chart, HighlightFlags.ScoreQuality90, new HighlightDetail(PumbilityRank: 38));

        Assert.Equal([HighlightFlags.ScoreQuality90 | HighlightFlags.FolderDebut, HighlightFlags.PumbilityTop50], All.Select(play => play.Flags));
    }

    [Fact]
    [Trait("Verifies", "SESSION-013")]
    public void AHighlightOnAChartWithoutAPassShowsNowhere()
    {
        var chart = _nights.Chart(ChartType.Single, 21);
        _nights.Night(At(8, 25), new Play(chart.Id, ScoreEventClassification.Break));
        Earned(chart, HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 40));

        Assert.Equal((HighlightFlags.None, null), (All.Single().Flags, All.Single().Detail));
    }

    [Theory]
    [Trait("Verifies", "SESSION-015")]
    [InlineData(961_000, 948_000, false, 6_000)]
    [InlineData(961_000, null, false, 6_000)]
    [InlineData(965_000, 961_000, false, null)]
    [InlineData(955_000, null, false, null)]
    [InlineData(961_000, null, true, null)]
    public void OnlyTheFirstScorePastThePhoenixBestSaysByHowMuch(int score, int? best, bool isBroken, int? over)
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _phoenixBests[chart.Id] = 955_000;
        _nights.Night(At(8, 25), Better(chart) with { Kept = row => row with { Score = score, PreviousBest = best, IsBroken = isBroken } });

        Assert.Equal(over, All.Single().OverPhoenix);
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void APassIsCountedInItsFolderAndWithinAnImportTheSiteSaysWhichOfTheFirstThreeItIs()
    {
        _nights.Night(At(8, 23), _nights.New(ChartType.Double, 24));
        var charts = Enumerable.Range(0, 4).Select(_ => _nights.Chart(ChartType.Double, 24)).ToArray();
        _nights.Night(At(8, 25), charts.Select(New).ToArray());
        Assert.Equal([2, 3, 4, 5], charts.Select(PlaceOf));

        Earned(charts[3], HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 2));
        Earned(charts[1], HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 3));
        Assert.Equal([4, 3, 5, 2], charts.Select(PlaceOf));

        Earned(charts[2], HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 3));
        Assert.Equal([5, 3, 4, 2], charts.Select(PlaceOf));

        int? PlaceOf(Chart chart) => All.Single(play => play.Chart == chart).PlaceInFolder;
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void APlayKnowsWhatCameBeforeItOnItsChart()
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _nights.Night(At(8, 6), new Play(chart.Id, ScoreEventClassification.Break));
        _nights.Night(At(8, 25), New(chart), Better(chart) with { After = 3 * 24 * 60 });

        var (again, passed) = (All[0], All[1]);

        Assert.Equal((new DateOnly(2026, 8, 6), true), (passed.FirstTriedOn, passed.WasPlayedInAnEarlierSession));
        Assert.Equal((null, false), (passed.FirstPassedOn, passed.WasPassedEarlierInTheSession));
        Assert.Equal((null, true), (again.FirstPassedOn, again.WasPassedEarlierInTheSession));
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void TheBestSoFarIsTheHighestOfWhatWasKeptAndOfThePassesBefore()
    {
        var chart = _nights.Chart(ChartType.Double, 18);
        _nights.Night(At(8, 6), New(chart).Scoring(994_292));
        _nights.Night(At(8, 25), Again(996_100), Again(998_700), Again(995_000), new Play(chart.Id, ScoreEventClassification.Break).Scoring(999_000, 994_292), Again(998_900));

        Assert.Equal([998_700, 998_700, 998_700, 996_100, 994_292], All.Select(play => play.BestSoFar));

        Play Again(int score) => new Play(chart.Id, ScoreEventClassification.Played).Scoring(score, 994_292);
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void TriesOfTheSameEveningHaveNoDay()
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _nights.Night(At(8, 25), new Play(chart.Id, ScoreEventClassification.Break), New(chart));

        Assert.Equal((true, null), (All[0].HasEarlierPlays, All[0].FirstTriedOn));
        Assert.Equal((false, null), (All[1].HasEarlierPlays, All[1].FirstTriedOn));
    }

    [Theory]
    [Trait("Verifies", "SESSION-014")]
    [InlineData(ChartType.Single, 982_000, false, 24.7)]
    [InlineData(ChartType.Single, 950_000, false, null)]
    [InlineData(ChartType.Single, 982_000, true, null)]
    [InlineData(ChartType.CoOp, 982_000, false, null)]
    public void WhatAScoreRatesIsSaidWhereItIsAboveTheLevelTheSessionBeganAt(ChartType type, int score, bool isBroken, double? rates)
    {
        var chart = _nights.Chart(type, 23);
        _nights.Night(At(8, 25), New(chart) with { Kept = row => row with { Score = score, IsBroken = isBroken } });
        Earned(chart, HighlightFlags.None, new HighlightDetail(CompetitiveBaseline: 23.02));

        Assert.Equal(rates, All.Single().Rates is { } rated ? Math.Round(rated, 1) : null);
    }
}
