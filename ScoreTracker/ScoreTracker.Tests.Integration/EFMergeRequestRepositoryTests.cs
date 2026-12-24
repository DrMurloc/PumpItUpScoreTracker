using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Domain;
using ScoreTracker.Identity.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFMergeRequestRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 11, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset AnEarlierPass = Now.AddDays(-1);

    private readonly SqlServerFixture _fixture;
    private readonly EFMergeRequestRepository _merges;

    public EFMergeRequestRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _merges = new EFMergeRequestRepository(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "PURGE-009")]
    public async Task AMergeThatIsDueIsMarkedAsPurgingAndKeepsTheDayItsFirstPassBegan()
    {
        var first = await Merge(MergeState.Active, Now);
        var again = await Merge(MergeState.Purging, Now.AddDays(-2), AnEarlierPass);
        var other = await Merge(MergeState.Active, Now);

        Assert.True(await _merges.TryStartPurge(first.Id, Now));
        Assert.True(await _merges.TryStartPurge(again.Id, Now));

        Assert.Equal((MergeState.Purging, Now), await StateOf(first));
        Assert.Equal((MergeState.Purging, AnEarlierPass), await StateOf(again));
        Assert.Equal((MergeState.Active, null), await StateOf(other));
    }

    [Theory]
    [InlineData(nameof(MergeState.Undone), 0)]
    [InlineData(nameof(MergeState.Purged), 0)]
    [InlineData(nameof(MergeState.Active), 1)]
    [Trait("Verifies", "PURGE-001")]
    public async Task AMergeThatIsUndoneFinishedOrNotYetDueIsNeverMarked(string state, int dueInMinutes)
    {
        var merge = await Merge(Enum.Parse<MergeState>(state), Now.AddMinutes(dueInMinutes));

        Assert.False(await _merges.TryStartPurge(merge.Id, Now));

        Assert.Equal((merge.State, null), await StateOf(merge));
    }

    private async Task<MergeRequest> Merge(MergeState state, DateTimeOffset purgeAfter, DateTimeOffset? purgedAt = null)
    {
        var merge = new MergeRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Array.Empty<ExternalLoginRecord>(),
            new RetiredUserSnapshot(true, null), state, purgeAfter.AddDays(-30), purgeAfter, purgedAt);
        await _merges.Save(merge);
        return merge;
    }

    private async Task<(MergeState State, DateTimeOffset? PurgedAt)> StateOf(MergeRequest merge)
    {
        var stored = (await _merges.Get(merge.Id))!;
        return (stored.State, stored.PurgedAt);
    }
}
