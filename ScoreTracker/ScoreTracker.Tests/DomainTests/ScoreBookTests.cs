using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ScoreBookTests
{
    private const string Import = ScoreJournalEntry.OfficialImportSource;
    private const string SongList = ScoreJournalEntry.SongListSource;
    private const string Grab = "api:watcher-grab";

    private static readonly Guid Player = Guid.NewGuid();
    private static readonly DateTimeOffset OnTheOfficialSite = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));
    private static readonly DateTimeOffset AsItWasSaved = new(2026, 10, 3, 12, 40, 0, TimeSpan.Zero);

    private readonly Chart _chart = new ChartBuilder().WithLevel(20).Build();
    private readonly Chart _harder = new ChartBuilder().WithLevel(24).Build();
    private readonly ScoreBook _book;
    private bool _isNew;

    public ScoreBookTests()
    {
        var charts = new[] { _chart, _harder }.ToDictionary(c => c.Id);
        _book = new ScoreBook(RecapEditions.Year2026,
            RecapEditions.Year2026.Mixes.ToDictionary(mix => mix, _ => (IReadOnlyDictionary<Guid, Chart>)charts),
            player => player == Player && _isNew);
    }

    private PlayBuilder APlay(Chart? on = null)
    {
        return new PlayBuilder().By(Player).On(on ?? _chart).From(Import).At(OnTheOfficialSite);
    }

    private static KeptRecord ARecord(Guid chartId, MixEnum mix = MixEnum.Phoenix2, int? score = 950_000,
        bool isBroken = false, DateTimeOffset? at = null, string? source = null)
    {
        return new KeptRecord(Player, mix, chartId, score, null, isBroken, at ?? AsItWasSaved) { Source = source };
    }

    private PlayerScores Scores()
    {
        return _book.Read()[Player];
    }

    [Theory]
    [Trait("Verifies", "DECK-002")]
    [InlineData(Import, 9, true)]
    [InlineData(Import, 0, false)]
    [InlineData("api:capture-tool", 0, true)]
    [InlineData("api:watcher-grab", -5, true)]
    [InlineData("api:watcher-songlist", 9, false)]
    [InlineData(ScoreJournalEntry.ManualSource, 0, false)]
    [InlineData(ScoreJournalEntry.CsvSource, 0, false)]
    [InlineData(ScoreJournalEntry.BackfillSource, 0, false)]
    public void WhereAPlayCameFromSaysWhetherItHasADate(string source, int hoursAheadOfUtc, bool hasADate)
    {
        _book.Add(APlay().From(source).At(AsItWasSaved.ToOffset(TimeSpan.FromHours(hoursAheadOfUtc))));

        var play = Assert.Single(Scores().Mixes[MixEnum.Phoenix2].Plays);
        Assert.Equal(hasADate, play.HasADate);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void AFirstImportsOldRecordsArePassedChartsAndPlaysWithoutADate()
    {
        _book.Add(APlay().Playing(MixEnum.Phoenix).At(OnTheOfficialSite));
        _book.Add(APlay(_harder).Playing(MixEnum.Phoenix).At(AsItWasSaved));
        _book.Add(ARecord(_chart.Id, MixEnum.Phoenix));
        _book.Add(ARecord(_harder.Id, MixEnum.Phoenix));

        var onPhoenix = Scores().Mixes[MixEnum.Phoenix];
        Assert.Equal(2, onPhoenix.Plays.Count);
        Assert.Equal(_chart.Id, Assert.Single(onPhoenix.DatedPlays).Chart.Id);
        Assert.Equal(2, onPhoenix.PassedCharts.Count);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void APassUnderAHundredThousandIsLeftOutAndAFailThatLowCounts()
    {
        _book.Add(APlay().Scoring(990));
        _book.Add(ARecord(_chart.Id, score: 990));
        _book.Add(APlay(_harder).Scoring(64_000).Broken());

        var onPhoenix2 = Scores().Mixes[MixEnum.Phoenix2];
        Assert.Equal(_harder.Id, Assert.Single(onPhoenix2.Plays).Chart.Id);
        Assert.Empty(onPhoenix2.PassedCharts);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void AChartIsPassedByAPlayOrByARecordAndKeepsItsBestScore()
    {
        _book.Add(APlay().Scoring(970_000));
        _book.Add(ARecord(_chart.Id, score: 940_000));
        _book.Add(ARecord(_harder.Id, score: 910_000));
        _book.Add(ARecord(_harder.Id, MixEnum.Phoenix, isBroken: true));

        var passed = Scores().Mixes[MixEnum.Phoenix2].PassedCharts;
        Assert.Equal(970_000, passed[_chart.Id].BestScore);
        Assert.Equal(910_000, passed[_harder.Id].BestScore);
        Assert.False(Scores().Mixes.ContainsKey(MixEnum.Phoenix));
    }

    [Theory]
    [Trait("Verifies", "DECK-001")]
    [Trait("Verifies", "Y26FEAT-001")]
    [Trait("Verifies", "DECK-002")]
    [InlineData(MixEnum.Phoenix2, "2027-01-01T04:59:59Z", true)]
    [InlineData(MixEnum.Phoenix2, "2027-01-01T05:00:00Z", false)]
    [InlineData(MixEnum.Phoenix, "2027-01-01T13:59:59+09:00", true)]
    [InlineData(MixEnum.Phoenix, "2027-01-01T14:00:00+09:00", false)]
    [InlineData(MixEnum.Phoenix, "2027-01-12T20:00:00Z", true)]
    [InlineData(MixEnum.Rise, "2027-01-12T20:00:00Z", false)]
    public void ARecordFromAfterTheYearIsNoPassOfItUnlessItOnlySaysWhenItWasSaved(MixEnum mix, string recordedAt,
        bool isAPass)
    {
        _book.Add(APlay(_harder).Playing(mix));
        _book.Add(ARecord(_chart.Id, mix, at: DateTimeOffset.Parse(recordedAt)));

        Assert.Equal(isAPass, Scores().Mixes[mix].PassedCharts.ContainsKey(_chart.Id));
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-009")]
    [Trait("Verifies", "DECK-001")]
    [InlineData(SongList, true)]
    [InlineData(Grab, false)]
    [InlineData(ScoreJournalEntry.ManualSource, false)]
    public void OfWhatRiseSendsInJanuaryOnlyTheSongListIsOf2026(string source, bool counts)
    {
        var january = new DateTimeOffset(2027, 1, 12, 20, 0, 0, TimeSpan.Zero);
        _book.Add(APlay().Playing(MixEnum.Rise));
        _book.Add(APlay(_harder).Playing(MixEnum.Rise).From(source).At(january));
        _book.Add(ARecord(_harder.Id, MixEnum.Rise, at: january, source: source));

        var onRise = Scores().Mixes[MixEnum.Rise];
        Assert.Equal((counts, counts ? 2 : 1), (onRise.PassedCharts.ContainsKey(_harder.Id), onRise.Plays.Count));
        Assert.DoesNotContain(onRise.DatedPlays, play => play.Chart.Id == _harder.Id);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-009")]
    public void ASongListSentInJanuaryIsEnoughForARecapOf2026()
    {
        _book.Add(ARecord(_chart.Id, MixEnum.Rise, at: new DateTimeOffset(2027, 1, 12, 20, 0, 0, TimeSpan.Zero), source: SongList));

        Assert.True(Scores().HasARecap);
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-002")]
    [InlineData(true)]
    [InlineData(false)]
    public void TheJanuaryOfSomebodyNewCountsAndNobodyElses(bool isNew)
    {
        _isNew = isNew;
        var saturday = new DateTimeOffset(2027, 1, 9, 20, 0, 0, TimeSpan.FromHours(9));
        for (var i = 0; i < 14; i++) _book.Add(APlay().At(saturday.AddMinutes(4 * i)));
        _book.Add(ARecord(_chart.Id, at: saturday));

        var scores = _book.Read().GetValueOrDefault(Player);

        Assert.Equal(isNew, scores?.HasARecap ?? false);
        Assert.Equal(isNew ? (14, 1) : (0, 0), (scores?.Mixes.GetValueOrDefault(MixEnum.Phoenix2)?.Plays.Count ?? 0,
            scores?.Mixes.GetValueOrDefault(MixEnum.Phoenix2)?.PassedCharts.Count ?? 0));
    }

    [Fact]
    [Trait("Verifies", "DECK-001")]
    public void APassBetteredAfterTheYearCountsAsItStoodInIt()
    {
        var january = new DateTimeOffset(2027, 1, 12, 20, 0, 0, TimeSpan.FromHours(9));
        _book.Add(APlay().Scoring(910_000));
        _book.Add(ARecord(_chart.Id, score: 990_000, at: january));
        _book.Add(ARecord(_chart.Id, MixEnum.Phoenix, 990_000, at: january));
        _book.Add(ARecord(_harder.Id, MixEnum.Phoenix, 990_000, at: january));
        _book.Add(new EarlierPass(Player, _chart.Id, 930_000));

        Assert.Equal(910_000, Scores().Mixes[MixEnum.Phoenix2].PassedCharts[_chart.Id].BestScore);
        Assert.Equal(930_000, Assert.Single(Scores().Mixes[MixEnum.Phoenix].PassedCharts).Value.BestScore);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void APassWithNoScoreGivenIsStillAPass()
    {
        _book.Add(ARecord(_chart.Id, MixEnum.Phoenix, score: null));

        Assert.Null(Scores().Mixes[MixEnum.Phoenix].PassedCharts[_chart.Id].BestScore);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    [Trait("Verifies", "GHOST-002")]
    public void AGhostChartCountsForNothing()
    {
        var ghost = Guid.NewGuid();
        _book.Add(new PlayBuilder().By(Player).On(ghost).From(Import).At(OnTheOfficialSite));
        _book.Add(ARecord(ghost));
        _book.Add(new EarlierPass(Player, ghost, 950_000));

        Assert.False(_book.Read().ContainsKey(Player));
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    public void SomebodyWhoPassedAChartAndScoredInTheYearHasARecap()
    {
        _book.Add(APlay());

        Assert.True(Scores().HasARecap);
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    public void SomebodyWhoNeverPassedAChartHasNone()
    {
        for (var i = 0; i < 12; i++) _book.Add(APlay().At(OnTheOfficialSite.AddMinutes(3 * i)).Broken());

        Assert.False(Scores().HasARecap);
    }

    [Theory]
    [Trait("Verifies", "DECK-004")]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Fiesta2)]
    public void APassOnAnOlderMixIsEnoughToHaveOne(MixEnum olderMix)
    {
        _book.Add(APlay().Broken());
        _book.Add(ARecord(Guid.NewGuid(), olderMix, at: new DateTimeOffset(2019, 5, 1, 0, 0, 0, TimeSpan.Zero)));

        Assert.True(Scores().HasARecap);
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    public void SomebodyWhoOnlyScoredOnAnOlderMixThisYearHasNone()
    {
        _book.Add(ARecord(_chart.Id, MixEnum.XX));

        Assert.False(Scores().HasARecap);
    }

    [Theory]
    [Trait("Verifies", "DECK-004")]
    [InlineData("2025-12-31T20:00:00Z", false)]
    [InlineData("2026-03-01T20:00:00Z", true)]
    public void ARecordFromTheYearIsAScoreOfItWhenItsPlayIsGone(string recordedAt, bool hasARecap)
    {
        _book.Add(ARecord(_chart.Id, at: DateTimeOffset.Parse(recordedAt)));

        Assert.Equal(hasARecap, Scores().HasARecap);
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    public void APassWithNeitherADateNorAScoreIsNoScoreOfTheYear()
    {
        _book.Add(APlay().From(ScoreJournalEntry.BackfillSource).At(AsItWasSaved).WithNoScore());

        Assert.False(Scores().HasARecap);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void PassesFromBeforeTheYearStandApart()
    {
        _book.Add(new EarlierPass(Player, _chart.Id, 930_000));
        _book.Add(new EarlierPass(Player, _harder.Id, 990));

        Assert.Equal(new Dictionary<Guid, int?> { [_chart.Id] = 930_000 }, Scores().PassedOnPhoenixBefore);
        Assert.False(Scores().HasARecap);
    }
}
