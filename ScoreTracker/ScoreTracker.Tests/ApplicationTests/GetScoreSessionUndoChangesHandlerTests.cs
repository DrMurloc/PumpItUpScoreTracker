using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetScoreSessionUndoChangesHandlerTests
{
    private static readonly DateTimeOffset Began = ScoreSessionRecord.UndoFloor.AddDays(20);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly Guid Chart = Guid.NewGuid();

    private readonly Mock<IScoreJournalRepository> _journal = new();
    private readonly Mock<IPhoenixRecordRepository> _records = new();
    private readonly Mock<IScoreSessionRepository> _sessions = new();

    public GetScoreSessionUndoChangesHandlerTests()
    {
        GivenSession(UserId, Began);
    }

    private void GivenSession(Guid owner, DateTimeOffset began)
    {
        _sessions.Setup(s => s.Get(SessionId, It.IsAny<CancellationToken>())).ReturnsAsync(new ScoreSessionRecord(SessionId, owner,
            MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource, "NIGHTJAR", null, began, began, 1, 1, 0));
    }

    private static ScoreJournalEntry Play(int score, int day, bool inSession = false, bool isBest = true, MixEnum mix = MixEnum.Phoenix2,
        PhoenixPlate? plate = null, bool isBroken = false, string source = ScoreJournalEntry.OfficialImportSource)
    {
        return new ScoreJournalEntry(Began.AddDays(day), source, UserId, Chart, (PhoenixScore)score, plate, isBroken, mix,
            inSession ? SessionId : Guid.NewGuid(), IsBest: isBest);
    }

    private static ScoreJournalEntry StageBreak(int day)
    {
        return new ScoreJournalEntry(Began.AddDays(day), ScoreJournalEntry.OfficialImportSource, UserId, Chart, null, null, true,
            MixEnum.Phoenix2, SessionId, IsBest: false, IsStageBroken: true);
    }

    private async Task<IReadOnlyList<ScoreSessionUndoChange>?> Ask(ScoreJournalEntry? today, params ScoreJournalEntry[] plays)
    {
        _journal.Setup(j => j.GetSessionEntries(UserId, SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plays.Where(p => p.SessionId == SessionId).ToArray());
        _journal.Setup(j => j.GetChartHistories(UserId, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(plays);
        _records.Setup(r => r.GetRecordedScores(MixEnum.Phoenix2, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(today == null
            ? Array.Empty<RecordedPhoenixScore>()
            : new[] { new RecordedPhoenixScore(Chart, today.Score, today.Plate, today.IsBroken, today.OccurredAt, today.Source) });
        return await new GetScoreSessionUndoChangesHandler(_sessions.Object, _journal.Object, _records.Object)
            .Handle(new GetScoreSessionUndoChangesQuery(UserId, SessionId), CancellationToken.None);
    }

    private static string InWords(IReadOnlyList<ScoreSessionUndoChange>? changes)
    {
        return string.Join("; ", changes!.Select(c => $"{c.After}: {Said(c.Now)} > {Said(c.Then)}"));

        string Said(RecordedPhoenixScore? record) => record == null ? "none" : $"{(int?)record.Score}{(record.IsBroken ? " broken" : "")}{(record.Plate == null ? "" : $" {record.Plate}")}";
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task AScoreGoesBackToTheBestPlayOfThatMixOutsideTheSession()
    {
        var mine = Play(970_000, 0, true);

        Assert.Equal("GoesBack: 970000 > 940000", InWords(await Ask(mine, Play(910_000, -9), Play(940_000, -5), mine, Play(990_000, -7, mix: MixEnum.Phoenix))));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task AFirstRecordGoesAwayWhateverThePlayerHasOnAnotherMix()
    {
        var mine = Play(970_000, 0, true);

        Assert.Equal("GoesAway: 970000 > none", InWords(await Ask(mine, mine, Play(990_000, -7, mix: MixEnum.Phoenix))));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task AScoreBeatenSinceStays()
    {
        var since = Play(985_000, 6);

        Assert.Equal("Stays: 985000 > 985000", InWords(await Ask(since, Play(910_000, -9), Play(950_000, 0, true), since)));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task AChartNothingHappensToIsNotListed()
    {
        var before = Play(985_000, -6);
        Assert.Empty((await Ask(before, before, Play(950_000, 0, true, isBest: false)))!);

        var correctedSince = Play(880_000, 6, source: ScoreJournalEntry.ManualSource);
        Assert.Empty((await Ask(correctedSince, Play(950_000, 0, true), correctedSince))!);

        Assert.Empty((await Ask(null, StageBreak(0)))!);
        Assert.Empty((await Ask(null))!);
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task AChartPlayedOnlyWithStageBreaksIsListedWhereTheUndoChangesItsRecord()
    {
        Assert.Equal("GoesAway: 930000 > none", InWords(await Ask(Play(930_000, -300), StageBreak(0))));
        Assert.Equal("GoesBack: none > 700000 broken", InWords(await Ask(null, Play(700_000, -8, isBroken: true), StageBreak(0))));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task APlateOrABreakAloneIsAChangeToo()
    {
        var mine = Play(990_000, 0, true, plate: PhoenixPlate.SuperbGame);
        Assert.Equal("GoesBack: 990000 SuperbGame > 990000 MarvelousGame", InWords(await Ask(mine, Play(990_000, -3, plate: PhoenixPlate.MarvelousGame), mine)));

        var passed = Play(820_000, 0, true);
        Assert.Equal("GoesBack: 820000 > 900000 broken", InWords(await Ask(passed, Play(900_000, -3, isBroken: true), passed)));
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task SomebodyElsesSessionOneThatIsTooOldAndOneThatIsGoneAnswerNothing()
    {
        var mine = Play(970_000, 0, true);
        GivenSession(Guid.NewGuid(), Began);
        Assert.Null(await Ask(mine, mine));

        GivenSession(UserId, ScoreSessionRecord.UndoFloor.AddSeconds(-1));
        Assert.Null(await Ask(mine, mine));

        _sessions.Setup(s => s.Get(SessionId, It.IsAny<CancellationToken>())).ReturnsAsync((ScoreSessionRecord?)null);
        Assert.Null(await Ask(mine, mine));

        Assert.Empty(_journal.Invocations);
        Assert.Empty(_records.Invocations);
    }
}
