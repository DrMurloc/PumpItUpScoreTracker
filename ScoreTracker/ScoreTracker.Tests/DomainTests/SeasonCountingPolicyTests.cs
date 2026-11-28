using System;
using System.Collections.Generic;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SeasonCountingPolicyTests
{
    private static readonly SeasonId Summer = SeasonId.From(2026, 3);
    private static readonly SeasonId Fall = SeasonId.From(2026, 4);

    private static readonly DateTimeOffset InSummer = new(2026, 8, 15, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset InFall = new(2026, 11, 15, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset BeforeSeasons = new(2026, 3, 1, 20, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset JustIntoFall = new(2026, 10, 3, 20, 0, 0, TimeSpan.Zero);

    private static SeasonRecord Season(SeasonId id, DateTimeOffset? sealedAt = null)
    {
        var offset = TimeSpan.FromHours(-5);
        var month = id.Quarter * 3;
        return new SeasonRecord(id, $"Q{id.Quarter} {id.Year}",
            new DateTimeOffset(new DateTime(id.Year, month - 2, 1, 0, 0, 0), offset),
            new DateTimeOffset(new DateTime(id.Year, month, DateTime.DaysInMonth(id.Year, month), 23, 59, 59), offset),
            sealedAt, false);
    }

    private static readonly IReadOnlyList<SeasonRecord> Both = new[] { Season(Fall), Season(Summer) };

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public void AnInWindowPlayCountsForTheSeasonRunningNow()
    {
        Assert.Equal(Fall, SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InFall,
            raisedExistingRecord: false, Both, InFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public void AnUpscoreWearingAPreSeasonDateCountsForTheSeasonRunningWhenWeSawIt()
    {
        Assert.Equal(Fall, SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, BeforeSeasons,
            raisedExistingRecord: true, Both, InFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public void AFirstEverImportersOldCardsCountForNothing()
    {
        Assert.Null(SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, BeforeSeasons,
            raisedExistingRecord: false, Both, InFall));
    }

    [Theory]
    [InlineData(ScoreJournalEntry.ManualSource)]
    [InlineData(ScoreJournalEntry.CsvSource)]
    [InlineData(ScoreJournalEntry.BackfillSource)]
    [Trait("Verifies", "SEASON-007")]
    public void OnlyAnOfficialImportSeedsASeasonsPool(string source)
    {
        Assert.Null(SeasonCountingPolicy.SeasonFor(source, InFall, raisedExistingRecord: false, Both, InFall));
        Assert.Null(SeasonCountingPolicy.SeasonFor(source, InFall, raisedExistingRecord: true, Both, InFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-005")]
    public void APlayDatedInAnEndedSeasonIsLostRatherThanLanding()
    {
        Assert.Null(SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InSummer,
            raisedExistingRecord: false, Both, JustIntoFall));
        Assert.Equal(Fall, SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, JustIntoFall,
            raisedExistingRecord: false, Both, JustIntoFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public void AnUpscoreImportedAfterTheBoundaryBelongsToTheSeasonRunningNow()
    {
        Assert.Equal(Fall, SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InSummer,
            raisedExistingRecord: true, Both, JustIntoFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-005")]
    public void ASealedSeasonIsNeverWritten()
    {
        var sealedFall = new[] { Season(Fall, sealedAt: JustIntoFall), Season(Summer) };

        Assert.Null(SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InFall,
            raisedExistingRecord: false, sealedFall, InFall));
        Assert.Null(SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InSummer,
            raisedExistingRecord: true, sealedFall, InFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-002")]
    [Trait("Verifies", "SEASON-005")]
    public void BeforeTheFirstRollNothingCounts()
    {
        Assert.Null(SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InFall,
            raisedExistingRecord: true, Array.Empty<SeasonRecord>(), InFall));
    }

    [Fact]
    [Trait("Verifies", "SEASON-002")]
    [Trait("Verifies", "SEASON-005")]
    public void AnUpscoreWithNoRunningSeasonCountsForNothing()
    {
        var onlySummer = new[] { Season(Summer, sealedAt: JustIntoFall) };

        Assert.Null(SeasonCountingPolicy.SeasonFor(ScoreJournalEntry.OfficialImportSource, InSummer,
            raisedExistingRecord: true, onlySummer, InFall));
    }
}
