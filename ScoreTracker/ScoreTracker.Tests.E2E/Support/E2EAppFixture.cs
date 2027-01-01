using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using System.Data.Common;
using System.Security.Cryptography;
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
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Web.Services;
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

    private const int OutlastsABusyMachine = 30_000;
    private const int MoreThanTheTestsLeaveBehind = 10_000;

    private static readonly TimeSpan LongerThanATestStaysAway = TimeSpan.FromMinutes(5);

    private readonly SeedGuardedCache _cache = new();

    private MsSqlContainer? _sqlContainer;
    private WebApplicationFactory<Program>? _factory;
    private IPlaywright? _playwright;
    private IBrowser? _chromium;
    private Respawner? _respawner;

    public WireMockServer PiuGame { get; private set; } = null!;
    public string BaseUrl { get; private set; } = string.Empty;
    public IDbContextFactory<ChartAttemptDbContext> DbContextFactory { get; private set; } = null!;
    public E2ESeedData Seed { get; private set; } = null!;
    public StatementLog Statements { get; } = new();
    public IServiceProvider Site => _factory!.Services;
    public string ConnectionString => _sqlContainer?.GetConnectionString() ??
        throw new InvalidOperationException("Fixture not initialized. Call InitializeAsync first.");

    public async Task InitializeAsync()
    {
        _sqlContainer = await SqlServerContainer.StartAsync();

        PiuGame = WireMockServer.Start();
        PiuGame.MapPiuGameSite();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseUrls("http://127.0.0.1:0");
            builder.UseSetting("SQL:ConnectionString", ConnectionString);
            builder.UseSetting("AutoMigrate", "true");
            builder.UseSetting("PreventRecurringJobs", "true");
            builder.UseSetting("DevAuth:Enabled", "true");
            foreach (var setting in StubbedPiuGameUrls)
                builder.UseSetting($"PiuGame:{setting}", PiuGame.Urls[0]);
            builder.UseSetting("KeyVault:LocalKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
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
                services.Configure<CircuitOptions>(kept => (kept.DisconnectedCircuitMaxRetained, kept.DisconnectedCircuitRetentionPeriod) = (MoreThanTheTestsLeaveBehind, LongerThanATestStaysAway));
                services.Configure<ConnectionOptions>(line => line.DisconnectTimeout = LongerThanATestStaysAway);
                services.RemoveAll<IMemoryCache>();
                services.AddSingleton<IMemoryCache>(_cache);
                KeepWithTheCache(services, "PeerScoreStore");
            });
        });
        _factory.UseKestrel();
        _factory.StartServer();
        var addresses = _factory.Services.GetRequiredService<IServer>().Features
                            .Get<IServerAddressesFeature>()?.Addresses
                        ?? throw new InvalidOperationException("Kestrel exposed no server addresses.");
        BaseUrl = addresses.First().Replace("[::]", "127.0.0.1").Replace("0.0.0.0", "127.0.0.1").TrimEnd('/');

        var contextOptions = new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(ConnectionString)
            .AddInterceptors(new WritesEvictTheAppCache(ForgetWhatTheSiteKeeps))
            .Options;
        DbContextFactory = new TestDbContextFactory(contextOptions);
        Seed = new E2ESeedData(DbContextFactory);

        await using (var connection = new SqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
            {
                DbAdapter = DbAdapter.SqlServer,
                SchemasToInclude = new[] { "scores" }
            });
        }
    }

    private async Task<IBrowser> StartChromiumAsync()
    {
        var exitCode = Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
        if (exitCode != 0)
            throw new InvalidOperationException($"`playwright install chromium` failed with exit code {exitCode}.");

        Assertions.SetDefaultExpectTimeout(OutlastsABusyMachine);
        _playwright = await Playwright.CreateAsync();
        return await _playwright.Chromium.LaunchAsync();
    }

    private void KeepWithTheCache(IServiceCollection services, string store)
    {
        var kept = services.Single(service => service.ServiceType.Name == store);
        services.Remove(kept);
        services.AddTransient(kept.ServiceType, site =>
            _cache.GetOrCreate(kept.ServiceType, _ => ActivatorUtilities.CreateInstance(site, kept.ServiceType))!);
    }

    public async Task ResetDatabaseAsync()
    {
        await using (var connection = new SqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            await _respawner!.ResetAsync(connection);
        }

        ForgetWhatTheSiteKeeps();

        PiuGame.Reset();
        PiuGame.MapPiuGameSite();
    }

    private void ForgetWhatTheSiteKeeps()
    {
        Site.GetRequiredService<IChartRepository>().ClearCache();
        _cache.Forget();
    }

    public async Task<IBrowserContext> NewBrowserContextAsync(MixEnum? pickedMix = null)
    {
        var context = await NewBrowserContextAsync(new BrowserNewContextOptions());
        if (pickedMix is { } mix)
            await context.AddCookiesAsync(new[]
            {
                new Cookie { Name = ShellModelFactory.MixCookieName, Value = mix.ToString(), Url = BaseUrl }
            });
        return context;
    }

    public async Task<IBrowserContext> NewBrowserContextAsync(BrowserNewContextOptions options)
    {
        _chromium ??= await StartChromiumAsync();
        options.BaseURL ??= BaseUrl;
        return await _chromium.NewContextAsync(options);
    }

    public async Task SignInAsync(IPage page, Guid player)
    {
        await page.GotoAsync("/About");
        await page.EvaluateAsync("id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", player.ToString());
    }

    public async Task DisposeAsync()
    {
        if (_chromium is not null) await _chromium.DisposeAsync();
        _playwright?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        _cache.Dispose();
        PiuGame?.Stop();
        if (_sqlContainer is not null) await _sqlContainer.DisposeAsync();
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
