using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlayPolicyTests
{
    private const string Tool = "api:capture-tool";
    private const string SongList = "api:watcher-songlist";

    private static readonly DateTimeOffset ImportStarted = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset BeforeTheImport = ImportStarted.AddHours(-3);
    private static readonly DateTimeOffset AsItWasSaved = ImportStarted.AddSeconds(40);
    private static readonly JudgementCounts Judged = new(900, 40, 5, 2, 3);
    private static readonly Chart Chart = new ChartBuilder().WithMix(MixEnum.Phoenix2).WithLevel(22)
        .WithNoteCount(1000).Build();

    private static KeptRow Kept(string source, DateTimeOffset at, JudgementCounts? judgements = null,
        bool isBroken = false, bool isStageBroken = false, DateTimeOffset? sessionStartedAt = null,
        bool hasOlderPass = false, Guid? chartId = null)
    {
        var play = new PlayBuilder().On(chartId ?? Chart.Id).From(source).At(at);
        if (judgements != null) play.Judged(judgements);
        if (isBroken) play.Broken();
        if (isStageBroken) play.StageBroken();
        return new KeptRow(play, sessionStartedAt, hasOlderPass);
    }

    private static StoredScores Classify(params KeptRow[] rows)
    {
        return PlayPolicy.Classify(Array.Empty<RecordedPhoenixScore>(), rows,
            new Dictionary<Guid, Chart> { [Chart.Id] = Chart });
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void ARecentPlayAnImportReadIsAPlay()
    {
        var stored = Classify(Kept(ScoreJournalEntry.OfficialImportSource, BeforeTheImport, Judged,
            sessionStartedAt: ImportStarted));

        Assert.Single(stored.Plays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void ABestListScoreKeptAtItsCardsDateIsAPlay()
    {
        var stored = Classify(Kept(ScoreJournalEntry.OfficialImportSource, BeforeTheImport,
            sessionStartedAt: ImportStarted));

        Assert.Single(stored.Plays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void ABestListScoreKeptAtTheTimeItWasSavedIsNoPlay()
    {
        var stored = Classify(Kept(ScoreJournalEntry.OfficialImportSource, AsItWasSaved,
            sessionStartedAt: ImportStarted));

        Assert.Empty(stored.Plays);
        Assert.Empty(stored.EarlierJudgedPlays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void AnImportsStageBreaksAndJudgedPlaysArePlaysEvenWithNoStoredSession()
    {
        var stored = Classify(
            Kept(ScoreJournalEntry.OfficialImportSource, BeforeTheImport, isBroken: true, isStageBroken: true),
            Kept(ScoreJournalEntry.OfficialImportSource, BeforeTheImport.AddMinutes(4), Judged),
            Kept(ScoreJournalEntry.OfficialImportSource, BeforeTheImport.AddMinutes(8)));

        Assert.Equal(new[] { BeforeTheImport, BeforeTheImport.AddMinutes(4) },
            stored.Plays.Select(p => p.OccurredAt));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void EveryPlayAToolSendsIsAPlayButASongListItRead()
    {
        var stored = Classify(
            Kept(Tool, BeforeTheImport, Judged, sessionStartedAt: BeforeTheImport.AddMinutes(-1)),
            Kept(Tool, BeforeTheImport.AddMinutes(4), isBroken: true,
                sessionStartedAt: BeforeTheImport.AddMinutes(-1)),
            Kept(SongList, BeforeTheImport.AddMinutes(8), sessionStartedAt: BeforeTheImport.AddMinutes(9)));

        Assert.Equal(new[] { BeforeTheImport, BeforeTheImport.AddMinutes(4) },
            stored.Plays.Select(p => p.OccurredAt));
        Assert.Contains(Chart.Id, stored.ChartsPassedOutsidePlays);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-001")]
    [InlineData(ScoreJournalEntry.ManualSource)]
    [InlineData(ScoreJournalEntry.CsvSource)]
    [InlineData(ScoreJournalEntry.BackfillSource)]
    public void ATypedOrUploadedScoreIsNoPlay(string source)
    {
        var stored = Classify(Kept(source, BeforeTheImport, sessionStartedAt: ImportStarted));

        Assert.Empty(stored.Plays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    [Trait("Verifies", "GHOST-002")]
    public void APlayOnAChartThatIsntOneOfTheMixsOrdinaryOnesIsNoPlay()
    {
        var ghost = Guid.NewGuid();
        var record = new RecordedPhoenixScore(ghost, 1_000_000, PhoenixPlate.PerfectGame, false, BeforeTheImport);

        var stored = PlayPolicy.Classify(new[] { record },
            new[] { Kept(Tool, BeforeTheImport, Judged, chartId: ghost) },
            new Dictionary<Guid, Chart> { [Chart.Id] = Chart });

        Assert.Empty(stored.Plays);
        Assert.Empty(stored.Records);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void BeforeEveryPlayWasKeptOnlyTheJudgedOnesAreCountedAndOnlyForTheirJudgments()
    {
        var lastBefore = new DateTimeOffset(2026, 7, 29, 23, 59, 59, TimeSpan.Zero);

        var stored = Classify(
            Kept(ScoreJournalEntry.OfficialImportSource, lastBefore, Judged),
            Kept(ScoreJournalEntry.OfficialImportSource, lastBefore.AddMinutes(-4), sessionStartedAt: ImportStarted),
            Kept(ScoreJournalEntry.OfficialImportSource, lastBefore.AddSeconds(1), Judged));

        Assert.Equal(lastBefore.AddSeconds(1), Assert.Single(stored.Plays).OccurredAt);
        Assert.Equal(lastBefore, Assert.Single(stored.EarlierJudgedPlays).OccurredAt);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void JudgmentsCountFromTheSeventeenthOfJulyOn()
    {
        var stored = Classify(
            Kept(ScoreJournalEntry.OfficialImportSource, PlayPolicy.JudgmentsKeptSince.AddSeconds(-1), Judged),
            Kept(ScoreJournalEntry.OfficialImportSource, PlayPolicy.JudgmentsKeptSince, Judged));

        Assert.Equal(PlayPolicy.JudgmentsKeptSince, Assert.Single(stored.EarlierJudgedPlays).OccurredAt);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-004")]
    [InlineData(ScoreJournalEntry.ManualSource, "2026-12-01", false, true)]
    [InlineData(ScoreJournalEntry.OfficialImportSource, "2026-12-01", false, true)]
    [InlineData(ScoreJournalEntry.OfficialImportSource, "2026-07-20", true, true)]
    [InlineData(SongList, "2026-12-01", false, true)]
    [InlineData(ScoreJournalEntry.OfficialImportSource, "2026-12-01", true, false)]
    [InlineData(Tool, "2026-12-01", false, false)]
    public void APassThatIsntAPlayIsRememberedForItsChart(string source, string day, bool judged, bool remembered)
    {
        var stored = Classify(Kept(source, DateTimeOffset.Parse($"{day}T12:00:00Z"), judged ? Judged : null));

        Assert.Equal(remembered, stored.ChartsPassedOutsidePlays.Contains(Chart.Id));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-004")]
    public void APassFromBeforeJudgmentsWereKeptIsRememberedAndATypedBreakIsnt()
    {
        Assert.Contains(Chart.Id, Classify(Kept(Tool, BeforeTheImport, hasOlderPass: true)).ChartsPassedOutsidePlays);
        Assert.Empty(Classify(Kept(ScoreJournalEntry.ManualSource, BeforeTheImport, isBroken: true))
            .ChartsPassedOutsidePlays);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-003")]
    [InlineData("2026-08-16T23:59:59Z", 999, 1000, true)]
    [InlineData("2026-08-16T23:59:59Z", 1000, 1000, false)]
    [InlineData("2026-08-16T23:59:59Z", 999, null, false)]
    [InlineData("2026-08-17T00:00:00Z", 999, 1000, false)]
    public void ABrokenPlayFromBeforeTheMarkThatStoppedShortIsAStageBreak(string at, int judged, int? noteCount,
        bool isStageBreak)
    {
        var chart = Chart with { NoteCount = noteCount };

        var stored = PlayPolicy.Classify(Array.Empty<RecordedPhoenixScore>(),
            new[]
            {
                Kept(ScoreJournalEntry.OfficialImportSource, DateTimeOffset.Parse(at),
                    new JudgementCounts(judged, 0, 0, 0, 0), isBroken: true)
            }, new Dictionary<Guid, Chart> { [chart.Id] = chart });

        Assert.Equal(isStageBreak, Assert.Single(stored.Plays).IsStageBroken);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-005")]
    public void PlaysComeInTheOrderTheyWerePlayed()
    {
        var stored = Classify(
            Kept(Tool, BeforeTheImport.AddMinutes(8), Judged),
            Kept(Tool, BeforeTheImport.ToOffset(TimeSpan.FromHours(9)), Judged),
            Kept(ScoreJournalEntry.OfficialImportSource, BeforeTheImport.AddMinutes(4), Judged));

        Assert.Equal(new[] { 0.0, 4, 8 }, stored.Plays.Select(p => (p.OccurredAt - BeforeTheImport).TotalMinutes));
    }
}
