using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFHardmodeRatingRepositoryTests : IAsyncLifetime
{
    private const MixEnum Mix = MixEnum.Phoenix2;

    private readonly SqlServerFixture _fixture;

    public EFHardmodeRatingRepositoryTests(SqlServerFixture fixture) => _fixture = fixture;

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFHardmodeRatingRepository BuildRepository() =>
        new(_fixture.DbContextFactory, NullLogger<EFHardmodeRatingRepository>.Instance);

    private async Task<Guid> SeedRated(bool isPublic, double combined, double singles = 0, double doubles = 0)
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var userId = await seeder.SeedUserAsync(isPublic: isPublic);
        var stats = new EFPlayerStatsRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        await stats.SaveStats(Mix, userId,
            new PlayerStatsRecord(userId, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0),
            CancellationToken.None);
        await BuildRepository().Save(Mix,
            new[] { new HardmodeRatingRow(userId, combined, singles, doubles, 10, 5, 5) },
            CancellationToken.None);
        return userId;
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-005")]
    public async Task APrivateAccountIsOffAStrangersBoardAndIsCountedInstead()
    {
        var top = await SeedRated(true, 17_000);
        var hidden = await SeedRated(false, 16_000);
        var alsoHidden = await SeedRated(false, 15_500);
        var viewer = await SeedRated(true, 15_000);

        var board = await BuildRepository().GetBoard(Mix, null, viewer, CancellationToken.None);

        Assert.Equal(new[] { top, viewer }, board.Rows.Select(r => r.UserId));
        Assert.DoesNotContain(board.Rows, r => r.UserId == hidden || r.UserId == alsoHidden);

        Assert.Equal(new[] { 1, 2 }, board.Rows.Select(r => r.Place));
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-005")]
    public async Task APrivateAccountIsOnItsOwnBoardAndNobodyElseIsHiddenFromIt()
    {
        var top = await SeedRated(true, 17_000);
        var me = await SeedRated(false, 16_000);
        var stranger = await SeedRated(false, 15_500);
        var below = await SeedRated(true, 15_000);

        var board = await BuildRepository().GetBoard(Mix, null, me, CancellationToken.None);

        Assert.Equal(new[] { top, me, below }, board.Rows.Select(r => r.UserId));
        Assert.Equal(2, board.Rows.Single(r => r.UserId == me).Place);
        Assert.DoesNotContain(board.Rows, r => r.UserId == stranger);
    }

    [Fact]
    public async Task AnAnonymousReadGetsThePublicBoardAndTheFullHiddenCount()
    {
        var top = await SeedRated(true, 17_000);
        await SeedRated(false, 16_000);
        await SeedRated(false, 15_500);

        var board = await BuildRepository().GetBoard(Mix, null, null, CancellationToken.None);

        Assert.Equal(new[] { top }, board.Rows.Select(r => r.UserId));
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-006")]
    public async Task TheStandingIsCountedOverTheSameFieldTheBoardShows()
    {
        await SeedRated(true, 17_000);
        await SeedRated(false, 16_500);
        await SeedRated(false, 16_200);
        var viewer = await SeedRated(true, 16_000);
        await SeedRated(true, 15_000);

        var repository = BuildRepository();
        var board = await repository.GetBoard(Mix, null, viewer, CancellationToken.None);
        var standing = await repository.GetStanding(Mix, null, viewer, CancellationToken.None);

        Assert.NotNull(standing);
        Assert.Equal(2, standing!.Value.Place);
        Assert.Equal(3, standing.Value.Field);
        Assert.Equal(board.Rows.Count, standing.Value.Field);
        Assert.Equal(board.Rows.Single(r => r.UserId == viewer).Place, standing.Value.Place);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-006")]
    public async Task APrivateViewerKeepsTheirOwnStandingInTheFieldTheySee()
    {
        await SeedRated(true, 17_000);
        await SeedRated(false, 16_500);
        var me = await SeedRated(false, 16_000);
        await SeedRated(true, 15_000);

        var repository = BuildRepository();
        var standing = await repository.GetStanding(Mix, null, me, CancellationToken.None);
        var board = await repository.GetBoard(Mix, null, me, CancellationToken.None);

        Assert.NotNull(standing);
        Assert.Equal(2, standing!.Value.Place);
        Assert.Equal(3, standing.Value.Field);
        Assert.Equal(board.Rows.Count, standing.Value.Field);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-005")]
    public async Task EachPoolFiltersOnItsOwnTotal()
    {
        var doublesOnly = await SeedRated(true, 9_000, 0, 9_000);
        await SeedRated(false, 12_000, 12_000);
        var viewer = await SeedRated(true, 8_000, 8_000);

        var repository = BuildRepository();
        var singles = await repository.GetBoard(Mix, ChartType.Single, viewer, CancellationToken.None);
        var doubles = await repository.GetBoard(Mix, ChartType.Double, viewer, CancellationToken.None);

        Assert.Equal(new[] { viewer }, singles.Rows.Select(r => r.UserId));
        Assert.Equal(new[] { doublesOnly }, doubles.Rows.Select(r => r.UserId));
    }
}
