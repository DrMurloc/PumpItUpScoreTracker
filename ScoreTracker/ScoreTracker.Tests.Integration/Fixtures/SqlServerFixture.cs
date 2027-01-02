using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Respawn;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using Testcontainers.MsSql;

namespace ScoreTracker.Tests.Integration.Fixtures;

[ExcludeFromCodeCoverage]
public sealed class SqlServerFixture : IAsyncLifetime
{
    private MsSqlContainer? _container;
    private IDbContextFactory<ChartAttemptDbContext>? _factory;
    private Respawner? _respawner;

    public string ConnectionString => _container?.GetConnectionString() ??
        throw new InvalidOperationException("Fixture not initialized. Call InitializeAsync first.");

    public IDbContextFactory<ChartAttemptDbContext> DbContextFactory =>
        _factory ?? throw new InvalidOperationException("Fixture not initialized. Call InitializeAsync first.");

    public IReadOnlyList<MixEntity> MigratedMixes { get; private set; } = Array.Empty<MixEntity>();

    public async Task InitializeAsync()
    {
        _container = await SqlServerContainer.StartAsync();

        var options = new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        _factory = new TestDbContextFactory(options);

        await using var context = await _factory.CreateDbContextAsync();
        await context.Database.MigrateAsync();
        MigratedMixes = await context.Mix.AsNoTracking().ToListAsync();

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            SchemasToInclude = new[] { "scores" }
        });
    }

    public async Task ResetAsync()
    {
        if (_respawner is null) return;
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    public async Task<IDbContextFactory<ChartAttemptDbContext>> CreateMigratedDatabaseAsync(string? upTo = null)
    {
        var connectionString = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = $"Migrated_{Guid.NewGuid():N}"
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        IDbContextFactory<ChartAttemptDbContext> factory = new TestDbContextFactory(options);

        await using var context = await factory.CreateDbContextAsync();
        await context.Database.MigrateAsync(upTo);
        return factory;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null) await _container.DisposeAsync();
    }

    private sealed class TestDbContextFactory(DbContextOptions<ChartAttemptDbContext> options)
        : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext() => new(options, VerticalModelContributions.All());
    }
}
