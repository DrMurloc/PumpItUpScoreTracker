using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Web.HostedServices;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapsUpToDatePublisherTests
{
    private static readonly DateTimeOffset TheStart = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset TheEnd = RecapEditions.Year2026.FinalFrom;

    private readonly Mock<IBus> _bus = new();
    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly List<DateTimeOffset> _askedAt = new();
    private DateTimeOffset _now;

    public RecapsUpToDatePublisherTests()
    {
        _clock.SetupGet(c => c.Now).Returns(() => _now);
        _bus.Setup(b => b.Publish(It.IsAny<BringRecapsUpToDateCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => _askedAt.Add(_now)).Returns(Task.CompletedTask);
    }

    private async Task StartTheSite(bool areJobsParked, params DateTimeOffset[] whatTheClockSays)
    {
        var next = 0;
        _clock.SetupGet(c => c.Now).Returns(() => _now = whatTheClockSays[Math.Min(next++, whatTheClockSays.Length - 1)]);
        var publisher = new RecapsUpToDatePublisher(_bus.Object, _clock.Object, new ConfigurationBuilder()
                .AddInMemoryCollection([new("PreventRecurringJobs", areJobsParked ? "true" : null)]).Build(),
            NullLogger<RecapsUpToDatePublisher>.Instance);
        await publisher.StartAsync(CancellationToken.None);
        await publisher.ExecuteTask!;
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    [Trait("Verifies", "DECK-027")]
    public async Task EveryStartAsksWhoIsBehindAndSoDoesTheMomentARecapIsFinal()
    {
        await StartTheSite(false, TheStart, TheStart.AddMinutes(3), TheStart.AddMinutes(4), TheEnd);

        Assert.Equal([TheStart.AddMinutes(3), TheEnd], _askedAt);
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task AfterTheLastDayOnlyTheStartAsks()
    {
        await StartTheSite(false, TheEnd.AddDays(3), TheEnd.AddDays(4));

        Assert.Equal(TheEnd.AddDays(4), Assert.Single(_askedAt));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task WhereJobsAreParkedNobodyAsks()
    {
        await StartTheSite(true, TheStart, TheEnd);

        Assert.Empty(_askedAt);
    }
}
