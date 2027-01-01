using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFPutAwayRepositoryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly EFPutAwayRepository _issues = new(fixture.DbContextFactory);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<IReadOnlyList<PutAwayRecord>> PutAwayAsync() => (await _issues.GetWithStarts(Noon, CancellationToken.None)).PutAway;

    [Fact]
    [Trait("Verifies", "HEALTH-011")]
    public async Task WhatIsPutAwayIsThereForEveryDeviceUntilItIsShownAgain()
    {
        var (tool, issue) = (new PutAwayRecord($"tool:{Guid.NewGuid()}", Noon.AddDays(-3), .4), new PutAwayRecord("issue:example", Noon.AddDays(-1), 7));
        await _issues.PutAway(tool, CancellationToken.None);
        await _issues.PutAway(issue, CancellationToken.None);
        Assert.Equal([tool, issue], await PutAwayAsync());

        var later = tool with { At = Noon, Amount = .52 };
        await _issues.PutAway(later, CancellationToken.None);
        Assert.Equal([issue, later], await PutAwayAsync());

        await _issues.ShowAgain([tool.Key, "tool:nobody"], CancellationToken.None);
        Assert.Equal([issue], await PutAwayAsync());
    }

    [Fact]
    [Trait("Verifies", "HEALTH-011")]
    public async Task OneThingPutAwayOnSeveralDevicesAtTheSameMomentIsPutAwayOnce()
    {
        var issues = Enumerable.Range(1, 10).Select(i => new PutAwayRecord($"tool:{i}", Noon.AddHours(i), .4)).ToArray();

        foreach (var issue in issues) await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => _issues.PutAway(issue, CancellationToken.None))));

        Assert.Equal(issues, await PutAwayAsync());
    }
}
