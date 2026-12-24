using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Wiring;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ScoreLedgerAccountPurgeTests
{
    [Fact]
    [Trait("Verifies", "PURGE-007")]
    public async Task TheScoresOfOneAccountAreDeletedAtATimeHoweverManyAreAnnouncedAtOnce()
    {
        var accounts = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        var busy = 0;
        var mostAtOnce = 0;
        using var finished = new CountdownEvent(accounts.Length);
        var purge = new Mock<IAccountPurgeRepository>();
        purge.Setup(p => p.DeleteAllForUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            var now = Interlocked.Increment(ref busy);
            mostAtOnce = Math.Max(mostAtOnce, now);
            await Task.Delay(TimeSpan.FromMilliseconds(100));
            Interlocked.Decrement(ref busy);
            finished.Signal();
        });
        await using var provider = new ServiceCollection()
            .AddTransient(_ => purge.Object)
            .AddMassTransit(x =>
            {
                x.AddScoreLedgerConsumers();
                x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
            })
            .BuildServiceProvider();
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        await Task.WhenAll(accounts.Select(userId => bus.Publish(new AccountPurgeStartedEvent(userId))));

        Assert.True(await Task.Run(() => finished.Wait(TimeSpan.FromSeconds(30))), "Not every account was purged.");
        await bus.StopAsync();
        Assert.Equal(1, mostAtOnce);
        Assert.All(accounts, userId =>
            purge.Verify(p => p.DeleteAllForUser(userId, It.IsAny<CancellationToken>()), Times.Once));
    }
}
