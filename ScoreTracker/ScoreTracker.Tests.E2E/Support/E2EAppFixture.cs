using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Playwright;
using Respawn;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Wiring;
using Testcontainers.MsSql;
using WireMock.Server;

namespace ScoreTracker.Tests.E2E.Support;

public sealed class E2EAppFixture : IAsyncLifetime
{
    public static readonly IReadOnlyList<string> StubbedPiuGameUrls = new[]
    {
        nameof(PiuGameConfiguration.BaseUrl),
        nameof(PiuGameConfiguration.Phoenix2BaseUrl),
        nameof(PiuGameConfiguration.UcsBaseUrl),
        nameof(PiuGameConfiguration.AmPassUrl)
    };

    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2025-latest")
        .Build();

    private WebApplicationFactory<Program>? _factory;
    private IPlaywright? _playwright;
    private Respawner? _respawner;

    public WireMockServer PiuGame { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;
    public string BaseUrl { get; private set; } = string.Empty;
    public IDbContextFactory<ChartAttemptDbContext> DbContextFactory { get; private set; } = null!;
    public E2ESeedData Seed { get; private set; } = null!;
    public string ConnectionString => _sqlContainer.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();

        PiuGame = WireMockServer.Start();
        PiuGame.MapPiuGameSite();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("SQL:ConnectionString", _sqlContainer.GetConnectionString());
            builder.UseSetting("AutoMigrate", "true");
            builder.UseSetting("PreventRecurringJobs", "true");
            builder.UseSetting("DevAuth:Enabled", "true");
            foreach (var setting in StubbedPiuGameUrls)
                builder.UseSetting($"PiuGame:{setting}", PiuGame.Urls[0]);
            builder.UseSetting("Discord:ClientId", "e2e-dummy");
            builder.UseSetting("Discord:ClientSecret", "e2e-dummy");
            builder.UseSetting("Google:ClientId", "e2e-dummy");
            builder.UseSetting("Google:ClientSecret", "e2e-dummy");
            builder.UseSetting("Facebook:AppId", "e2e-dummy");
            builder.UseSetting("Facebook:AppSecret", "e2e-dummy");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IFileUploadClient>();
                services.AddSingleton<IFileUploadClient, FakeFileUploadClient>();
            });
        });
        _factory.UseKestrel();
        _factory.StartServer();
        var addresses = _factory.Services.GetRequiredService<IServer>().Features
                            .Get<IServerAddressesFeature>()?.Addresses
                        ?? throw new InvalidOperationException("Kestrel exposed no server addresses.");
        BaseUrl = addresses.First().Replace("[::]", "127.0.0.1").Replace("0.0.0.0", "127.0.0.1").TrimEnd('/');

        var contextOptions = new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(_sqlContainer.GetConnectionString())
            .AddInterceptors(new WritesEvictTheAppCache(ClearCaches))
            .Options;
        DbContextFactory = new TestDbContextFactory(contextOptions);
        Seed = new E2ESeedData(DbContextFactory);

        await using (var connection = new SqlConnection(_sqlContainer.GetConnectionString()))
        {
            await connection.OpenAsync();
            _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
            {
                DbAdapter = DbAdapter.SqlServer,
                SchemasToInclude = new[] { "scores" }
            });
        }

        var exitCode = Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
        if (exitCode != 0)
            throw new InvalidOperationException($"`playwright install chromium` failed with exit code {exitCode}.");

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    public async Task ResetDatabaseAsync()
    {
        await using (var connection = new SqlConnection(_sqlContainer.GetConnectionString()))
        {
            await connection.OpenAsync();
            await _respawner!.ResetAsync(connection);
        }

        ClearCaches();

        PiuGame.Reset();
        PiuGame.MapPiuGameSite();
    }

    public void ClearCaches()
    {
        if (_factory!.Services.GetRequiredService<IMemoryCache>() is MemoryCache concrete) concrete.Clear();
    }

    public Task<IBrowserContext> NewBrowserContextAsync()
    {
        return Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = BaseUrl });
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null) await Browser.DisposeAsync();
        _playwright?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        PiuGame?.Stop();
        await _sqlContainer.DisposeAsync();
    }

    private sealed class TestDbContextFactory(DbContextOptions<ChartAttemptDbContext> options)
        : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext()
        {
            return new ChartAttemptDbContext(options, VerticalModelContributions.All());
        }
    }

    private sealed class WritesEvictTheAppCache(Action clearCaches) : ISaveChangesInterceptor, IDbCommandInterceptor
    {
        public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            clearCaches();
            return result;
        }

        public ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default)
        {
            clearCaches();
            return ValueTask.FromResult(result);
        }

        public int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
        {
            clearCaches();
            return result;
        }

        public ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            int result, CancellationToken cancellationToken = default)
        {
            clearCaches();
            return ValueTask.FromResult(result);
        }
    }
}
