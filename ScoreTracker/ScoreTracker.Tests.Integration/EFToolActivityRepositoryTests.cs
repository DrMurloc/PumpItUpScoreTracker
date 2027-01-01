using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFToolActivityRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 9, 6, 12, 15, 0, TimeSpan.Zero);
    private static readonly Guid AToolId = Guid.Parse("eeeeeeee-0000-0000-0000-00000000000e");

    private readonly SqlServerFixture _fixture;

    public EFToolActivityRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return _fixture.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    private EFToolActivityRepository Repository => new(_fixture.DbContextFactory);

    private Task<IReadOnlyList<ToolActivityRecord>> Rows => Repository.GetRecent(AToolId, 10);

    [Fact]
    [Trait("Verifies", "INSIGHT-004")]
    public async Task TwoKeysInOneHourAreTwoRows()
    {
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now, "production");
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now.AddMinutes(10), "staging");

        var rows = await Rows;

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(1, r.Count));
        Assert.Equal(new[] { "production", "staging" }, rows.Select(r => r.Detail).OrderBy(d => d));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-004")]
    public async Task OneKeyTwiceInOneHourIsOneRowCountingTwo()
    {
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now, "production");
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now.AddMinutes(10), "production");

        var row = Assert.Single(await Rows);

        Assert.Equal(2, row.Count);
        Assert.Equal("production", row.Detail);
        Assert.Equal(new DateTimeOffset(2026, 9, 6, 12, 0, 0, TimeSpan.Zero), row.WindowStart);
        Assert.Equal(Now.AddMinutes(10), row.OccurredAt);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-004")]
    public async Task ANullDetailStillFoldsIntoTheHour()
    {
        await Repository.Increment(AToolId, ToolActivityKind.DirectoryClicked, Now);
        await Repository.Increment(AToolId, ToolActivityKind.DirectoryClicked, Now.AddMinutes(1));

        var row = Assert.Single(await Rows);

        Assert.Equal(2, row.Count);
        Assert.Null(row.Detail);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-004")]
    public async Task TheNextHourStartsANewRow()
    {
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now, "production");
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now.AddHours(1), "production");

        Assert.Equal(2, (await Rows).Count);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-004")]
    public async Task KindsDoNotShareARow()
    {
        await Repository.Increment(AToolId, ToolActivityKind.KeyUsed, Now, "production");
        await Repository.Increment(AToolId, ToolActivityKind.RateLimited, Now, "production");

        var rows = await Rows;

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, r => r.Kind == ToolActivityKind.KeyUsed);
        Assert.Contains(rows, r => r.Kind == ToolActivityKind.RateLimited);
    }

    private static readonly Guid Another = Guid.Parse("eeeeeeee-0000-0000-0000-00000000000f");

    private async Task SeedToolsAsync(params (Guid Id, string Name, ToolVisibility Visibility, WebhookMode Mode)[] tools)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.Set<ToolEntity>().AddRange(tools.Select(tool => new ToolEntity { Id = tool.Id, OwnerUserId = Guid.NewGuid(), Name = tool.Name, Visibility = tool.Visibility.ToString(), Kind = nameof(ToolKind.Integrated), WebhookMode = tool.Mode.ToString() }));
        await database.SaveChangesAsync();
    }

    private async Task SeedDeliveryAsync(DateTimeOffset at, DeliveryStatus status, WebhookFailureReason reason = WebhookFailureReason.None, int? latency = null, DateTimeOffset? next = null, bool isTest = false)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.Set<WebhookDeliveryEntity>().Add(new WebhookDeliveryEntity
        {
            Id = Guid.NewGuid(), ToolId = Another, UserId = Guid.NewGuid(), Mode = nameof(WebhookMode.ScorePush), DeliveryId = "d", QueuedAt = at, Status = status.ToString(), FailureReason = reason.ToString(), LatencyMs = latency, NextAttemptAt = next, IsTest = isTest
        });
        await database.SaveChangesAsync();
    }

    [Fact]
    [Trait("Verifies", "HEALTH-009")]
    public async Task EveryToolHasItsDaysOfWhatItWasSentLostAndAskedFor()
    {
        var (today, yesterday) = (new DateOnly(2026, 9, 6), new DateOnly(2026, 9, 5));
        await SeedToolsAsync((AToolId, "Example Tracker", ToolVisibility.Public, WebhookMode.PiuGameSession), (Another, "Quick Notes", ToolVisibility.Private, WebhookMode.ScorePush), (Guid.NewGuid(), "Waiting Room", ToolVisibility.PendingApproval, WebhookMode.None));
        await Repository.Record(AToolId, ToolActivityKind.DeliverySucceeded, Now);
        await Repository.Record(AToolId, ToolActivityKind.DeliveryRejected, Now, nameof(WebhookFailureReason.Timeout));
        await Repository.Record(AToolId, ToolActivityKind.DeliveryRejected, Now, nameof(WebhookFailureReason.ServerError));
        await Repository.Record(AToolId, ToolActivityKind.DeliveryRejected, Now.AddDays(-2));
        await Repository.Record(AToolId, ToolActivityKind.DirectoryClicked, Now);
        await Repository.Increment(Another, ToolActivityKind.KeyUsed, Now, "production");
        await Repository.Increment(Another, ToolActivityKind.KeyUsed, Now, "production");
        await SeedDeliveryAsync(Now, DeliveryStatus.Succeeded, latency: 344);
        await SeedDeliveryAsync(Now, DeliveryStatus.Failed, WebhookFailureReason.Timeout, 10_001, Now.AddMinutes(1));
        await SeedDeliveryAsync(Now, DeliveryStatus.Pending);
        await SeedDeliveryAsync(Now, DeliveryStatus.Abandoned, WebhookFailureReason.ServerError, isTest: true);
        await SeedDeliveryAsync(Now.AddHours(-13), DeliveryStatus.Abandoned, WebhookFailureReason.Timeout, 10_002);
        await SeedDeliveryAsync(Now.AddHours(-25), DeliveryStatus.Pending);
        await SeedDeliveryAsync(Now.AddHours(-25), DeliveryStatus.Pending, next: Now);

        var tools = await Repository.GetDaysOfAllTools(yesterday, Now.AddDays(-1));

        Assert.Equal([("Example Tracker", ToolVisibility.Public, WebhookMode.PiuGameSession), ("Quick Notes", ToolVisibility.Private, WebhookMode.ScorePush), ("Waiting Room", ToolVisibility.PendingApproval, WebhookMode.None)],
            tools.Select(tool => (tool.Name, tool.Visibility, tool.Mode)));
        Assert.Equal([new ToolDayRecord(today, 3, 2, 1, 0, TimeSpan.FromSeconds(10))], tools[0].Days);
        Assert.Equal([new ToolDayRecord(yesterday, 3, 2, 1, 0, TimeSpan.FromMilliseconds(10_002)), new ToolDayRecord(today, 3, 0, 0, 2, TimeSpan.FromMilliseconds(10_001))], tools[1].Days.OrderBy(day => day.Day));
        Assert.Empty(tools[2].Days);
    }
}
