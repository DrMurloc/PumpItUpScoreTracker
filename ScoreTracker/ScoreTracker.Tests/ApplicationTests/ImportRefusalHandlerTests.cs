using System;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ImportRefusalHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    private readonly ImportConcurrencyGuard _guard = new();
    private readonly Guid _user = Guid.NewGuid();

    private Task<ImportStartResult?> WouldBeRefusedAsync(MixEnum mix = MixEnum.Phoenix2, int minutesLater = 0) =>
        new ImportRefusalHandler(_guard, FakeDateTime.At(Now.AddMinutes(minutesLater)).Object).Handle(new GetImportRefusalQuery(_user, mix), CancellationToken.None);

    [Fact]
    [Trait("Verifies", "IMPORT-010")]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task AskingWhetherAnImportMayStartStartsNone()
    {
        Assert.Null(await WouldBeRefusedAsync());
        Assert.Null(await WouldBeRefusedAsync());
        Assert.False(_guard.IsRunning(_user, MixEnum.Phoenix2));
    }

    [Fact]
    [Trait("Verifies", "IMPORT-010")]
    [Trait("Verifies", "SESSIMP-003")]
    public async Task OneThatRunsStandsInTheWayOnEveryMixAndOneThatJustBeganOnItsOwn()
    {
        _guard.TryBegin(_user, MixEnum.Phoenix2, Now, true);
        _guard.Started(_user, MixEnum.Phoenix2, Now);
        Assert.Equal(new ImportStartResult(ImportStartOutcome.AlreadyRunning), await WouldBeRefusedAsync(MixEnum.Phoenix));

        _guard.End(_user);
        Assert.Equal(new ImportStartResult(ImportStartOutcome.CoolingDown, TimeSpan.FromMinutes(3)), await WouldBeRefusedAsync(minutesLater: 2));
        Assert.Null(await WouldBeRefusedAsync(MixEnum.Phoenix, minutesLater: 2));
        Assert.Null(await WouldBeRefusedAsync(minutesLater: 5));
    }
}
