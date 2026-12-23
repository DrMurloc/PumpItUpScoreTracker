using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFFeatureToggleRepositoryTests : IAsyncLifetime
{
    private static readonly User Owner = new(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"), Name.From("Owner"),
        true, null, new Uri("https://example.com/o.png"), null);

    private static readonly User Player = new(Guid.NewGuid(), Name.From("PlayerOne"), true, null,
        new Uri("https://example.com/p.png"), null);

    private static readonly DateTimeOffset Now = new(2026, 12, 20, 18, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;

    public EFFeatureToggleRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFFeatureToggleRepository AfterAStart() => new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

    private static async Task<FeatureToggleRecord> Seasons(EFFeatureToggleRepository toggles) =>
        (await toggles.GetAll(CancellationToken.None)).Single(t => t.Toggle == FeatureToggle.Seasons);

    [Fact]
    [Trait("Verifies", "TOGGLE-001")]
    public async Task AToggleNobodyFlippedIsSemiDark()
    {
        var toggles = AfterAStart();

        Assert.True(toggles.IsOnFor(FeatureToggle.Seasons, Owner));
        Assert.False(toggles.IsOnFor(FeatureToggle.Seasons, Player));
        var record = await Seasons(toggles);
        Assert.Equal(FeatureState.SemiDark, record.State);
        Assert.Null(record.ChangedAt);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-005")]
    public async Task AFlipHoldsOnTheNextReadAndOutlastsARestart()
    {
        var toggles = AfterAStart();
        Assert.False(toggles.IsOnFor(FeatureToggle.Seasons, Player));

        await toggles.SetState(FeatureToggle.Seasons, FeatureState.Live, Now, CancellationToken.None);

        Assert.True(toggles.IsOnFor(FeatureToggle.Seasons, Player));
        var restarted = AfterAStart();
        Assert.True(restarted.IsOnFor(FeatureToggle.Seasons, null));
        Assert.Equal(Now, (await Seasons(restarted)).ChangedAt);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-001")]
    public async Task DarkIsOffForTheOwnerToo()
    {
        var toggles = AfterAStart();

        await toggles.SetState(FeatureToggle.Seasons, FeatureState.Dark, Now, CancellationToken.None);

        Assert.False(AfterAStart().IsOnFor(FeatureToggle.Seasons, Owner));
    }

    [Fact]
    public async Task ARowLeftByAToggleTakenOutIsIgnored()
    {
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            database.FeatureToggle.Add(new FeatureToggleEntity { Name = "RetiredFeature", State = "Live", ChangedAt = Now });
            await database.SaveChangesAsync();
        }

        var all = await AfterAStart().GetAll(CancellationToken.None);

        Assert.Equal(Enum.GetValues<FeatureToggle>(), all.Select(t => t.Toggle));
    }
}
