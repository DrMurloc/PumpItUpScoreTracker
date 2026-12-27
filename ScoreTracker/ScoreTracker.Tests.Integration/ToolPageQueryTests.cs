using System.Collections.Concurrent;
using System.Data.Common;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Clients;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ToolPageQueryTests : IAsyncLifetime
{
    private const int StatementsForAPage = 11;
    private const int StatementsWithoutDiscord = 13;

    private static readonly DateTimeOffset Now = new(2026, 12, 27, 15, 30, 0, TimeSpan.Zero);

    private readonly CountedFactory _database;
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private Guid _maker;
    private Tool _tool = null!;

    public ToolPageQueryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _database = new CountedFactory(fixture.ConnectionString);
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    private EFToolRepository Tools => new(_fixture.DbContextFactory);

    private EFToolKeyRepository Keys => new(_fixture.DbContextFactory);

    private EFToolActivityRepository Activity => new(_fixture.DbContextFactory);

    private EFWebhookDeliveryRepository Deliveries => new(_fixture.DbContextFactory);

    private EFToolPageRepository Pages => new(_fixture.DbContextFactory);

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _maker = await _seed.SeedUserAsync("NIGHTJAR");
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        context.ExternalLogin.Add(new ExternalLoginEntity { LoginProvider = ToolReach.DiscordProvider, ExternalId = "made-up", UserId = _maker });
        await context.SaveChangesAsync();
        _tool = Tool.Create(Guid.NewGuid(), _maker, Name.From("Arrow Almanac"), Now.AddMonths(-4));
        await Tools.Save(_tool);
        await Tools.GrantShare(_tool.Id, _maker, ShareSource.Direct, Now.AddMonths(-4));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private Task<ToolPageRecord?> PageFor(Guid player)
    {
        var tools = new EFToolRepository(_database);
        var users = new EFUserRepository(_database, new MemoryCache(new MemoryCacheOptions()));
        var me = new User(player, Name.From("PIU69"), true, null, new Uri("https://example.invalid/a.png"), null);
        return new ToolPageSaga(new EFToolPageRepository(_database), tools, new EFToolKeyRepository(_database), new EFToolActivityRepository(_database), users,
            Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn && c.User == me), Mock.Of<IDateTimeOffsetAccessor>(c => c.Now == Now), new ToolReach(tools, users),
            new DiscordNames(Mock.Of<IBotClient>(), new MemoryCache(new MemoryCacheOptions()), NullLogger<DiscordNames>.Instance)).Handle(new GetToolPageQuery(_tool.Id), CancellationToken.None);
    }

    private Task<Guid> Queued(TimeSpan ago) => Deliveries.Enqueue(_tool.Id, _maker, MixEnum.Phoenix2, WebhookMode.ScorePush, $"dlv_{Guid.NewGuid():N}", "{}", Now - ago, false);

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    [Trait("Verifies", "CONSOLE-023")]
    public async Task APageTakesTheSameFewStatementsHoweverMuchThereIsOnIt()
    {
        await PageFor(_maker);
        var nearlyEmpty = _database.Statements.Count;
        for (var i = 0; i < 6; i++) await Tools.SetShareWithAllTools(await _seed.SeedUserAsync(), true, Now);
        for (var i = 0; i < 3; i++)
        {
            await Keys.AddKey(_tool.Id, Guid.NewGuid(), $"key {i}", $"hash {i}", $"000{i}", Now, null);
            await Keys.AddInviteCode(_tool.Id, Guid.NewGuid(), Now);
            await Activity.Increment(_tool.Id, ToolActivityKind.KeyUsed, Now.AddHours(-i), $"key {i}");
            await Queued(TimeSpan.FromHours(i));
            await Tools.Save(Tool.Create(Guid.NewGuid(), _maker, Name.From($"Another {i}"), Now));
        }

        _database.Statements.Clear();
        var page = await PageFor(_maker);

        Assert.Equal((6, 3, 3, 6, 3), (page!.Tool.ConnectedPlayers, page.Keys.Count, page.InviteLinks.Count, page.Activity.Count, page.MyOtherTools.Count));
        Assert.Equal((StatementsForAPage, StatementsForAPage), (nearlyEmpty, _database.Statements.Count));

        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.ExternalLogin.ExecuteDeleteAsync();
        _database.Statements.Clear();
        Assert.Equal(0, (await PageFor(_maker))!.Tool.ConnectedPlayers);
        Assert.Equal(StatementsWithoutDiscord, _database.Statements.Count);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    public async Task SomebodyElsesToolIsNotReadPastItsMaker()
    {
        Assert.Null(await PageFor(await _seed.SeedUserAsync()));

        Assert.DoesNotContain(_database.Statements, sql => new[] { "ToolApiKey", "ToolInviteCode", "ToolActivity", "WebhookDelivery", "ToolShare" }.Any(table => sql.Contains($"[{table}]")));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    public async Task ClicksAreCountedForAllTimeAndNothingElseIsAmongThem()
    {
        await Activity.Increment(_tool.Id, ToolActivityKind.DirectoryClicked, Now.AddDays(-200));
        await Activity.Increment(_tool.Id, ToolActivityKind.DirectoryClicked, Now);
        await Activity.Increment(_tool.Id, ToolActivityKind.DirectoryClicked, Now);
        await Activity.Increment(_tool.Id, ToolActivityKind.KeyUsed, Now, "production");
        await Activity.Increment(Guid.NewGuid(), ToolActivityKind.DirectoryClicked, Now);

        Assert.Equal(3, (await Pages.GetFacts(_tool.Id))!.Clicks);
    }

    [Fact]
    public async Task ThePageKnowsOfAHeaderASecretAndABanWithoutReadingWhatTheyAre()
    {
        Assert.Equal(new ToolPageFacts(false, null, false, false, 0), await Pages.GetFacts(_tool.Id));

        var secrets = new EFToolSecretReader(_fixture.DbContextFactory,
            new ToolSecretProtector(new KeyEnvelope(Options.Create(new KeyVaultConfiguration { LocalKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) }))));
        await secrets.SetOutboundHeader(_tool.Id, WebhookHeaders.Outbound, "made-up");
        await secrets.SetVerificationSecretHash(_tool.Id, WebhookSecrets.HashOf("vfy_made-up"));
        await new EFToolMakerBanRepository(_fixture.DbContextFactory).Ban(new ToolMakerBan(_maker, Now, Guid.NewGuid(), null));

        Assert.Equal(new ToolPageFacts(true, WebhookHeaders.Outbound, true, true, 0), await Pages.GetFacts(_tool.Id));
        Assert.Null(await Pages.GetFacts(Guid.NewGuid()));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-007")]
    public async Task OnlyADeliveryNobodyAnsweredYetIsWaitingAndItsKindStaysWhatItWas()
    {
        await Queued(TimeSpan.Zero);
        await Deliveries.RecordFailure(await Queued(TimeSpan.FromMinutes(1)), 1, WebhookFailureReason.Timeout, null, null, null, Now.AddMinutes(1));
        await Deliveries.RecordFailure(await Queued(TimeSpan.FromMinutes(2)), 5, WebhookFailureReason.ServerError, 500, null, 12, null);
        await Deliveries.RecordSuccess(await Queued(TimeSpan.FromMinutes(3)), 1, 200, 12, false);

        var lines = await Activity.GetRecent(_tool.Id, 10);

        Assert.Equal(new[] { true, false, false, false }, lines.Select(line => line.IsWaiting));
        Assert.Equal(new[] { ToolActivityKind.DeliveryRejected, ToolActivityKind.DeliveryTimedOut, ToolActivityKind.DeliveryRejected, ToolActivityKind.DeliverySucceeded }, lines.Select(line => line.Kind));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-003")]
    public async Task SomebodysToolsComeOldestFirst()
    {
        await Tools.Save(Tool.Create(Guid.NewGuid(), _maker, Name.From("Newer"), Now));
        await Tools.Save(Tool.Create(Guid.NewGuid(), _maker, Name.From("Oldest"), Now.AddYears(-1)));
        await Tools.Save(Tool.Create(Guid.NewGuid(), await _seed.SeedUserAsync(), Name.From("Not mine"), Now));

        Assert.Equal(new[] { "Oldest", "Arrow Almanac", "Newer" }, (await Pages.GetNamesOwnedBy(_maker)).Select(tool => tool.Name));
    }

    private sealed class CountedFactory(string connectionString) : DbCommandInterceptor, IDbContextFactory<ChartAttemptDbContext>
    {
        public ConcurrentQueue<string> Statements { get; } = new();

        public ChartAttemptDbContext CreateDbContext() => new(new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(connectionString).AddInterceptors(this).Options, VerticalModelContributions.All());

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Statements.Enqueue(command.CommandText);
            return ValueTask.FromResult(result);
        }
    }
}
