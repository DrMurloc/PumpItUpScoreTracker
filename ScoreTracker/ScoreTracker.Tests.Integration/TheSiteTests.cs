using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class TheSiteTests(SqlServerFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task TheStatementsOfWhatFollowsOnTheBusAreHeardToo()
    {
        var seed = new TestDataSeeder(fixture.DbContextFactory);
        var player = await seed.SeedUserAsync();
        await using var site = await TheSite.WithItsBus(fixture);
        await site.Get<IPhoenixRecordRepository>().UpdateBestAttempt(MixEnum.Phoenix, player,
            new RecordedPhoenixScore(await seed.SeedPhoenixChartAsync(20), 950_000, PhoenixPlate.FairGame, false, site.Now));

        var statements = await site.Statements(async () =>
        {
            await site.Get<IBus>().Publish(new AccountPurgeStartedEvent(player));
            for (var i = 0; i < 300 && await HasARecord(player); i++) await Task.Delay(100);
        });

        Assert.False(await HasARecord(player));
        Assert.Contains(statements, sql => sql.Contains("DELETE") && sql.Contains("[scores].[PhoenixRecord]"));
    }

    [Fact]
    public async Task EveryClientOfARemoteSystemIsAStandIn()
    {
        string[] workOnStandIns = ["IOfficialSiteClient", "ISessionDeliveryClient"];
        await using var site = new TheSite(fixture);
        var services = site.Get<IServiceProvider>();

        var clients = VerticalAssemblies.All().Append(typeof(IBotClient).Assembly).SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsInterface && (type.Name.EndsWith("Client", StringComparison.Ordinal) || type.Name.EndsWith("Api", StringComparison.Ordinal)))
            .Select(type => (type.Name, Service: services.GetService(type))).Where(client => client.Service != null).ToArray();

        Assert.Equal(workOnStandIns, clients.Where(client => client.Service is not IMocked).Select(client => client.Name).Order());
        Assert.Contains(clients, client => client.Name == "IPiuGameApi");
    }

    private async Task<bool> HasARecord(Guid player)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<PhoenixRecordEntity>().AnyAsync(record => record.UserId == player);
    }
}
