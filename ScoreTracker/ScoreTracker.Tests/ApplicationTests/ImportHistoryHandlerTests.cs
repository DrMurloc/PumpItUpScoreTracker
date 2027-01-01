using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ImportHistoryHandlerTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTimeOffset Started = new(2026, 8, 8, 2, 39, 0, TimeSpan.Zero);

    private static ImportAttemptRecord Attempt(ImportOutcome? outcome = ImportOutcome.Completed,
        DateTimeOffset? finishedAt = null, int? scoreCount = null, Guid? sessionId = null)
    {
        return new ImportAttemptRecord(Guid.NewGuid(), MixEnum.Phoenix2, ImportKind.Standard, Started,
            finishedAt, outcome, sessionId, scoreCount);
    }

    private static ImportHistoryHandler Build(params ImportAttemptRecord[] attempts)
    {
        var results = new Mock<IImportResultRepository>();
        results.Setup(r => r.GetRecent(UserId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<ImportAttemptRecord>)attempts);
        return new ImportHistoryHandler(results.Object, FakeDateTime.At(Started).Object);
    }

    [Fact]
    public async Task ReportsTheCountTheRunRecordedForItself()
    {
        var handler = Build(Attempt(finishedAt: Started.AddMinutes(2), scoreCount: 6));

        var history = await handler.Handle(new GetImportHistoryQuery(UserId), CancellationToken.None);

        Assert.Equal(6, history.Single().ScoreCount);
    }

    [Fact]
    public async Task AnImportThatSavedNothingSaysZeroRatherThanUnknown()
    {
        var handler = Build(Attempt(finishedAt: Started.AddMinutes(2), scoreCount: 0));

        var history = await handler.Handle(new GetImportHistoryQuery(UserId), CancellationToken.None);

        Assert.Equal(0, history.Single().ScoreCount);
    }

    [Fact]
    public async Task ARunThatNeverReportedBackHasNoCountAtAll()
    {
        var handler = Build(Attempt(null));

        var attempt = (await handler.Handle(new GetImportHistoryQuery(UserId), CancellationToken.None)).Single();

        Assert.Null(attempt.ScoreCount);
        Assert.True(attempt.NeverFinished);
        Assert.Null(attempt.Duration);
    }

    [Fact]
    public async Task AFailedRunCarriesNoCount()
    {
        var handler = Build(Attempt(ImportOutcome.PiuGameError, Started.AddMinutes(2)));

        Assert.Null((await handler.Handle(new GetImportHistoryQuery(UserId), CancellationToken.None))
            .Single().ScoreCount);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-002")]
    public async Task TheLastRunIsAskedForOnItsMix()
    {
        var last = Attempt();
        var results = new Mock<IImportResultRepository>();
        results.Setup(r => r.GetLast(UserId, MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(last);
        var handler = new ImportHistoryHandler(results.Object, FakeDateTime.At(Started).Object);

        Assert.Same(last, await handler.Handle(new GetLastImportQuery(UserId, MixEnum.Phoenix2), CancellationToken.None));
        Assert.Null(await handler.Handle(new GetLastImportQuery(UserId, MixEnum.Phoenix), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-003")]
    public async Task PassesTheRequestedTakeThrough()
    {
        var results = new Mock<IImportResultRepository>();
        results.Setup(r => r.GetRecent(UserId, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<ImportAttemptRecord>)new[] { Attempt() });

        await new ImportHistoryHandler(results.Object, FakeDateTime.At(Started).Object)
            .Handle(new GetImportHistoryQuery(UserId, 3), CancellationToken.None);

        results.Verify(r => r.GetRecent(UserId, 3, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-023")]
    public async Task TheDaysEndTodayAndCountWhatFinishedAndWhatEachOfTheOthersFailedOn()
    {
        var (today, results) = (new DateOnly(2026, 8, 8), new Mock<IImportResultRepository>());
        results.Setup(r => r.CountByDay(today.AddDays(-2), It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            (today, ImportOutcome.Completed, 31), (today, ImportOutcome.PiuGameError, 6), (today, ImportOutcome.CredentialRejected, 1),
            (today.AddDays(-2), ImportOutcome.PiuScoresError, 2), (today.AddDays(-2), ImportOutcome.Interrupted, 1)
        ]);

        var days = await new ImportHistoryHandler(results.Object, FakeDateTime.At(Started).Object).Handle(new GetImportDaysQuery(3), CancellationToken.None);

        Assert.Equal([new ImportDayRecord(today.AddDays(-2), 0, 0, 0, 3), new ImportDayRecord(today.AddDays(-1), 0, 0, 0, 0), new ImportDayRecord(today, 31, 6, 1, 0)], days);
    }
}
